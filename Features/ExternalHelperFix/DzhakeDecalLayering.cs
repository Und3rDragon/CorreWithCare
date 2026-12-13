using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Celeste.Mod.UI;
using CorreWithCare.Utils;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Monocle;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;

namespace CorreWithCare.Features.ExternalHelperFix;

public class DzhakeDecalLayering
{
    public static readonly DzhakeDecalLayering Instance = new();

    private const int Width = 320;
    private const int Height = 180;
    private const int Scale = 6;

    private readonly List<Entity> orderedDecals = new();
    private readonly List<VirtualRenderTarget> foregroundBuffers = new();
    private readonly HashSet<Entity> activeDecals = new();
    private VirtualRenderTarget? mask;
    private VirtualRenderTarget? decalScratch;
    private VirtualRenderTarget? decalOutput;
    private BlendState? eraseAlpha;
    private BlendState? drawBehind;
    private Hook? decalHook;
    private Hook? legacyDecalHook;
    private Hook? outputHook;
    private FieldInfo? hdField;
    private FieldInfo? legacyHdField;
    private Level? renderingLevel;
    private bool patchedEntityLoop;
    private bool capturing;
    private bool drawDecal;

    private delegate void DecalRenderOrig(Entity entity);
    private delegate void SubHudRenderOrig(SubHudRenderer renderer, Scene scene);

    public void Load()
    {
        Assembly? helper = Everest.Modules.FirstOrDefault(module =>
            module.Metadata.Name == "DzhakeHelper")?.GetType().Assembly;
        if (helper == null)
            return;

        Type? decal = helper.GetType("Celeste.Mod.DzhakeHelper.Entities.CustomDecal");
        Type? legacyDecal = helper.GetType("Celeste.Mod.DzhakeHelper.Entities.ObsoleteCustomDecal");
        hdField = decal?.GetField("HD");
        legacyHdField = legacyDecal?.GetField("HD");

        IL.Monocle.EntityList.RenderExcept += PatchEntityLoop;
        if (!patchedEntityLoop || hdField?.FieldType != typeof(bool) ||
            decal?.GetMethod(nameof(Entity.Render)) is not { } decalRender)
        {
            IL.Monocle.EntityList.RenderExcept -= PatchEntityLoop;
            Log.Info("Couldn't find the expected gameplay entity loop or DzhakeHelper Custom Decal.");
            return;
        }

        decalHook = new Hook(decalRender, (Action<DecalRenderOrig, Entity>)SuppressSubHudDecal);
        if (legacyHdField?.FieldType == typeof(bool) &&
            legacyDecal?.GetMethod(nameof(Entity.Render)) is { } legacyRender)
        {
            legacyDecalHook = new Hook(legacyRender, (Action<DecalRenderOrig, Entity>)SuppressSubHudDecal);
        }

        outputHook = new Hook(typeof(SubHudRenderer).GetMethod(nameof(SubHudRenderer.Render))!,
            (Action<SubHudRenderOrig, SubHudRenderer, Scene>)DrawBeforeSubHud);
        eraseAlpha = new BlendState
        {
            ColorSourceBlend = Blend.Zero,
            ColorDestinationBlend = Blend.InverseSourceAlpha,
            AlphaSourceBlend = Blend.Zero,
            AlphaDestinationBlend = Blend.InverseSourceAlpha
        };
        drawBehind = new BlendState
        {
            ColorSourceBlend = Blend.InverseDestinationAlpha,
            ColorDestinationBlend = Blend.One,
            AlphaSourceBlend = Blend.InverseDestinationAlpha,
            AlphaDestinationBlend = Blend.One
        };
        On.Celeste.Level.Render += TrackLevelRender;
        On.Celeste.Level.End += ReleaseLevelBuffers;
        On.Celeste.GameplayRenderer.Render += CaptureGameplay;
    }

    public void Unload()
    {
        if (decalHook == null)
            return;

        On.Celeste.GameplayRenderer.Render -= CaptureGameplay;
        On.Celeste.Level.End -= ReleaseLevelBuffers;
        On.Celeste.Level.Render -= TrackLevelRender;
        IL.Monocle.EntityList.RenderExcept -= PatchEntityLoop;
        outputHook?.Dispose();
        legacyDecalHook?.Dispose();
        decalHook.Dispose();
        decalHook = null;
        eraseAlpha?.Dispose();
        drawBehind?.Dispose();
        DisposeBuffers();
    }

    private void PatchEntityLoop(ILContext il)
    {
        var cursor = new ILCursor(il);
        if (!cursor.TryGotoNext(instruction => instruction.MatchCallvirt<Entity>(nameof(Entity.Render))))
            return;

        cursor.Remove();
        cursor.EmitDelegate<Action<Entity>>(RenderEntity);
        patchedEntityLoop = true;
    }

    private bool IsHiResDecal(Entity entity)
    {
        Type type = entity.GetType();
        FieldInfo? field = type == hdField?.DeclaringType ? hdField
            : type == legacyHdField?.DeclaringType && legacyDecalHook != null ? legacyHdField : null;
        return field?.GetValue(entity) is true;
    }

    private static bool CanCapture(Level level)
    {
        return GameplayBuffers.Gameplay?.Target is { } gameplay &&
            gameplay.Width == Width && gameplay.Height == Height &&
            gameplay.RenderTargetUsage == RenderTargetUsage.PreserveContents &&
            (level.SubHudRenderer != null);
    }

    private void SuppressSubHudDecal(DecalRenderOrig orig, Entity entity)
    {
        if (drawDecal || !CWCModule.Settings.Fixes.DzhakeDecalFix ||
            entity.Scene is not Level level || !CanCapture(level) || !IsHiResDecal(entity))
            orig(entity);
    }

    private void TrackLevelRender(On.Celeste.Level.orig_Render orig, Level level)
    {
        renderingLevel = level;
        orderedDecals.Clear();
        try
        {
            orig(level);
        }
        finally
        {
            renderingLevel = null;
            orderedDecals.Clear();
        }
    }

    private void CaptureGameplay(On.Celeste.GameplayRenderer.orig_Render orig,
        GameplayRenderer renderer, Scene scene)
    {
        if (!CWCModule.Settings.Fixes.DzhakeDecalFix || scene is not Level level ||
            level != renderingLevel || !CanCapture(level))
        {
            orig(renderer, scene);
            return;
        }

        foreach (Entity entity in scene.Entities)
        {
            if (entity.Visible && (entity.Tag & TagsExt.SubHUD) != 0 && IsHiResDecal(entity))
                activeDecals.Add(entity);
        }

        if (activeDecals.Count == 0 ||
            Engine.Graphics.GraphicsDevice.GetRenderTargets() is not [{ RenderTarget: var target }] ||
            target != GameplayBuffers.Gameplay.Target)
        {
            activeDecals.Clear();
            orig(renderer, scene);
            return;
        }

        foreach (Entity decal in activeDecals)
            decal.Tag &= ~TagsExt.SubHUD;

        capturing = true;
        try
        {
            orig(renderer, scene);
        }
        finally
        {
            capturing = false;
            foreach (Entity decal in activeDecals)
                decal.Tag |= TagsExt.SubHUD;
            activeDecals.Clear();
            Engine.Graphics.GraphicsDevice.SetRenderTarget(GameplayBuffers.Gameplay.Target);
        }

        if (orderedDecals.Count != 0)
            BuildOcclusionAndRestoreGameplay();
    }

    private void RenderEntity(Entity entity)
    {
        if (!capturing || !activeDecals.Contains(entity))
        {
            entity.Render();
            return;
        }

        GraphicsDevice device = Engine.Graphics.GraphicsDevice;
        GameplayRenderer.End();

        int index = orderedDecals.Count;
        orderedDecals.Add(entity);
        VirtualRenderTarget foreground = GetBuffer(foregroundBuffers, index, Width, Height);
        device.SetRenderTarget(foreground.Target);
        device.Clear(Color.Transparent);
        GameplayRenderer.Begin();
    }

    private void DrawDecalIntoScratch(Entity entity)
    {
        Draw.SpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
            SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, null,
            Matrix.CreateTranslation(-12 * Scale, -12 * Scale, 0));
        drawDecal = true;
        try
        {
            entity.Render();
        }
        finally
        {
            drawDecal = false;
            Draw.SpriteBatch.End();
        }
    }

    private void BuildOcclusionAndRestoreGameplay()
    {
        GraphicsDevice device = Engine.Graphics.GraphicsDevice;
        mask ??= CreateBuffer("mask", Width, Height);
        decalScratch ??= CreateBuffer("decal", Width * Scale, Height * Scale);
        decalOutput ??= CreateBuffer("output", Width * Scale, Height * Scale);

        device.SetRenderTarget(mask.Target);
        device.Clear(Color.Transparent);
        device.SetRenderTarget(decalOutput.Target);
        device.Clear(Color.Transparent);

        for (int index = orderedDecals.Count - 1; index >= 0; index--)
        {
            device.SetRenderTarget(mask.Target);
            Blit(foregroundBuffers[index].Target, mask.Target.Bounds, BlendState.AlphaBlend);
            device.SetRenderTarget(decalScratch.Target);
            device.Clear(Color.Transparent);
            DrawDecalIntoScratch(orderedDecals[index]);
            Blit(mask.Target, decalScratch.Target.Bounds, eraseAlpha!);
            device.SetRenderTarget(decalOutput.Target);
            Blit(decalScratch.Target, decalOutput.Target.Bounds, drawBehind!);
        }

        RenderTarget2D gameplay = GameplayBuffers.Gameplay.Target;
        device.SetRenderTarget(gameplay);
        for (int index = 0; index < orderedDecals.Count; index++)
            Blit(foregroundBuffers[index].Target, gameplay.Bounds, BlendState.AlphaBlend);
    }

    private void DrawBeforeSubHud(SubHudRenderOrig orig, SubHudRenderer renderer, Scene scene)
    {
        if (scene == renderingLevel && scene is Level level && orderedDecals.Count != 0)
        {
            Vector2 size = new(Width, Height);
            Vector2 scaledSize = size / level.ZoomTarget;
            Vector2 origin = level.ZoomTarget == 1f
                ? Vector2.Zero
                : (level.ZoomFocusPoint - scaledSize / 2f) / (size - scaledSize) * size;
            Vector2 padding = new(level.ScreenPadding, level.ScreenPadding * 9f / 16f);
            float zoom = level.Zoom * ((Width - 2f * level.ScreenPadding) / Width);
            SpriteEffects effects = SpriteEffects.None;
            if (SaveData.Instance.Assists.MirrorMode)
            {
                padding.X = -padding.X;
                origin.X = Width - origin.X;
                effects = SpriteEffects.FlipHorizontally;
            }

            Draw.SpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone,
                ColorGrade.Effect, Engine.ScreenMatrix);
            Draw.SpriteBatch.Draw(decalOutput!.Target, (origin + padding) * Scale, null,
                Color.White, 0f, origin * Scale, zoom, effects, 0f);
            Draw.SpriteBatch.End();
        }

        orig(renderer, scene);
    }

    private static void Blit(Texture2D source, Rectangle bounds, BlendState blend)
    {
        Draw.SpriteBatch.Begin(SpriteSortMode.Deferred, blend, SamplerState.PointClamp,
            DepthStencilState.None, RasterizerState.CullNone);
        Draw.SpriteBatch.Draw(source, bounds, Color.White);
        Draw.SpriteBatch.End();
    }

    private static VirtualRenderTarget GetBuffer(List<VirtualRenderTarget> buffers, int index,
        int width, int height)
    {
        if (index == buffers.Count)
            buffers.Add(CreateBuffer(width + "-" + index, width, height));
        return buffers[index];
    }

    private static VirtualRenderTarget CreateBuffer(string suffix, int width, int height) =>
        VirtualContent.CreateRenderTarget("ordered-hires-decals-" + suffix, width, height, false, true, 0);

    private void ReleaseLevelBuffers(On.Celeste.Level.orig_End orig, Level level)
    {
        orig(level);
        DisposeBuffers();
    }

    private void DisposeBuffers()
    {
        foreach (VirtualRenderTarget buffer in foregroundBuffers)
            buffer.Dispose();
        foregroundBuffers.Clear();
        mask?.Dispose();
        mask = null;
        decalScratch?.Dispose();
        decalScratch = null;
        decalOutput?.Dispose();
        decalOutput = null;
    }
}
