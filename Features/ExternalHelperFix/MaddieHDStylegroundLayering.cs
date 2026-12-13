using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CorreWithCare.Utils;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Monocle;
using MonoMod.RuntimeDetour;

namespace CorreWithCare.Features.ExternalHelperFix;

public class MaddieHDStylegroundLayering
{
    public static readonly MaddieHDStylegroundLayering Instance = new();

    private const int GameWidth = 320;
    private const int GameHeight = 180;
    private const float HdScale = 6f;
    private const string HelperNamespace = "Celeste.Mod.MaxHelpingHand.Effects.";

    private readonly List<VirtualRenderTarget> buffers = new();
    private readonly List<StylegroundPass> backgroundPasses = new();
    private readonly List<StylegroundPass> foregroundPasses = new();
    private readonly List<Backdrop> ordinaryRun = new();
    private Hook? backgroundOutputHook;
    private Hook? foregroundOutputHook;
    private static BlendState? premultiplied;
    private Type? hdType;
    private Type? animatedHdType;
    private Action<Parallax, Scene>? drawHd;
    private Level? renderingLevel;
    private int nextBuffer;

    private readonly record struct StylegroundPass(Parallax? Hd, VirtualRenderTarget? Buffer);

    public void Load()
    {
        Assembly? helper = Everest.Modules.FirstOrDefault(module =>
            module.Metadata.Name == "MaxHelpingHand")?.GetType().Assembly;
        if (helper == null)
            return;

        hdType = helper.GetType(HelperNamespace + "HdParallax");
        animatedHdType = helper?.GetType(HelperNamespace + "AnimatedHdParallax");

        const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Static;
        MethodInfo? backgroundOutput = hdType?.GetMethod("renderHdParallaxesBg", Flags, null, Type.EmptyTypes, null);
        MethodInfo? foregroundOutput = hdType?.GetMethod("renderHdParallaxesFg", Flags, null, Type.EmptyTypes, null);
        MethodInfo? draw = hdType?.GetMethod("renderForReal", Flags, null,
            new[] { typeof(Parallax), typeof(Scene) }, null);

        if (backgroundOutput?.ReturnType != typeof(void) || foregroundOutput?.ReturnType != typeof(void) ||
            draw == null || animatedHdType == null ||
            draw.CreateDelegate(typeof(Action<Parallax, Scene>)) is not Action<Parallax, Scene> render)
        {
            Log.Info("The installed MaxHelpingHand does not expose the expected HD styleground methods.");
            return;
        }

        drawHd = render;

        premultiplied = new BlendState
        {
            ColorSourceBlend = Blend.One,
            ColorDestinationBlend = Blend.InverseSourceAlpha,
            AlphaSourceBlend = Blend.One,
            AlphaDestinationBlend = Blend.InverseSourceAlpha
        };
        backgroundOutputHook = new Hook(backgroundOutput, (Action<Action>)DrawOrderedBackground);
        try
        {
            foregroundOutputHook = new Hook(foregroundOutput, (Action<Action>)DrawOrderedForeground);
        }
        catch
        {
            backgroundOutputHook.Dispose();
            backgroundOutputHook = null;
            premultiplied.Dispose();
            premultiplied = null;
            throw;
        }
        On.Celeste.Level.Render += TrackLevelRender;
        On.Celeste.Level.End += ReleaseLevelBuffers;
        On.Celeste.BackdropRenderer.Render += CaptureStylegrounds;
    }

    public void Unload()
    {
        if (backgroundOutputHook == null)
            return;

        On.Celeste.BackdropRenderer.Render -= CaptureStylegrounds;
        On.Celeste.Level.End -= ReleaseLevelBuffers;
        On.Celeste.Level.Render -= TrackLevelRender;
        foregroundOutputHook?.Dispose();
        foregroundOutputHook = null;
        backgroundOutputHook.Dispose();
        backgroundOutputHook = null;
        premultiplied?.Dispose();
        premultiplied = null;
        DisposeBuffers();
    }

    private void TrackLevelRender(On.Celeste.Level.orig_Render orig, Level level)
    {
        renderingLevel = level;
        nextBuffer = 0;
        try
        {
            orig(level);
        }
        finally
        {
            renderingLevel = null;
            backgroundPasses.Clear();
            foregroundPasses.Clear();
            ordinaryRun.Clear();
        }
    }

    private void ReleaseLevelBuffers(On.Celeste.Level.orig_End orig, Level level)
    {
        orig(level);
        DisposeBuffers();
    }

    private void DisposeBuffers()
    {
        foreach (VirtualRenderTarget buffer in buffers)
            buffer.Dispose();
        buffers.Clear();
    }

    private bool IsHd(Backdrop layer) =>
        hdType!.IsInstanceOfType(layer) || animatedHdType!.IsInstanceOfType(layer);

    private bool RequiresReordering(List<Backdrop> layers, bool foreground)
    {
        bool seenOutOfOrderCandidate = false;
        foreach (Backdrop layer in layers)
        {
            bool hd = IsHd(layer);
            if (hd == foreground)
                seenOutOfOrderCandidate = true;
            else if (seenOutOfOrderCandidate)
                return true;
        }

        return false;
    }

    private void CaptureStylegrounds(On.Celeste.BackdropRenderer.orig_Render orig,
        BackdropRenderer renderer, Scene scene)
    {
        if (!CWCModule.Settings.Fixes.MaddieHDBGFix || renderingLevel is not { } level || scene != level ||
            (renderer != level.Background && renderer != level.Foreground))
        {
            orig(renderer, scene);
            return;
        }

        bool foreground = renderer == level.Foreground;
        List<StylegroundPass> passes = foreground ? foregroundPasses : backgroundPasses;
        if (passes.Count != 0 || !RequiresReordering(renderer.Backdrops, foreground))
        {
            orig(renderer, scene);
            return;
        }

        GraphicsDevice device = Engine.Graphics.GraphicsDevice;
        RenderTargetBinding[] originalTargets = device.GetRenderTargets();
        RenderTarget2D levelTarget = GameplayBuffers.Level.Target;
        if (originalTargets.Length != 1 || originalTargets[0].RenderTarget != levelTarget ||
            levelTarget.Width != GameWidth || levelTarget.Height != GameHeight ||
            (foreground && levelTarget.RenderTargetUsage != RenderTargetUsage.PreserveContents))
        {
            orig(renderer, scene);
            return;
        }

        List<Backdrop> layers = renderer.Backdrops;
        float fade = renderer.Fade;
        Viewport viewport = device.Viewport;

        try
        {
            renderer.Backdrops = ordinaryRun;
            renderer.Fade = 0f;

            foreach (Backdrop layer in layers)
            {
                if (IsHd(layer))
                {
                    CaptureOrdinaryRun(orig, renderer, scene, device, passes);
                    passes.Add(new StylegroundPass((Parallax)layer, null));
                }
                else
                {
                    ordinaryRun.Add(layer);
                }
            }
            CaptureOrdinaryRun(orig, renderer, scene, device, passes, foreground ? fade : 0f);
        }
        finally
        {
            renderer.Backdrops = layers;
            renderer.Fade = fade;
            device.SetRenderTargets(originalTargets);
            device.Viewport = viewport;
        }

        if (!foreground)
        {
            level.BackgroundColor = Color.Transparent;
            device.Clear(Color.Transparent);
            DrawStylegroundFade(renderer, fade);
        }
    }

    private void CaptureOrdinaryRun(On.Celeste.BackdropRenderer.orig_Render orig,
        BackdropRenderer renderer, Scene scene, GraphicsDevice device,
        List<StylegroundPass> passes, float fade = 0f)
    {
        if (ordinaryRun.Count == 0 && fade <= 0f)
            return;

        if (nextBuffer == buffers.Count)
        {
            buffers.Add(VirtualContent.CreateRenderTarget(
                "ordered-hd-parallax-" + nextBuffer, GameWidth, GameHeight,
                false, true, 0));
        }

        VirtualRenderTarget buffer = buffers[nextBuffer++];
        device.SetRenderTarget(buffer.Target);
        device.Clear(Color.Transparent);
        if (ordinaryRun.Count != 0)
            orig(renderer, scene);
        DrawStylegroundFade(renderer, fade);
        ordinaryRun.Clear();
        passes.Add(new StylegroundPass(null, buffer));
    }

    private static void DrawStylegroundFade(BackdropRenderer renderer, float fade)
    {
        if (fade <= 0f)
            return;

        renderer.StartSpritebatch(BlendState.AlphaBlend);
        try
        {
            Draw.Rect(-10f, -10f, 340f, 200f, renderer.FadeColor * fade);
        }
        finally
        {
            renderer.EndSpritebatch();
        }
    }

    private void DrawOrderedBackground(Action orig) => DrawOrderedStylegrounds(orig, backgroundPasses);

    private void DrawOrderedForeground(Action orig) => DrawOrderedStylegrounds(orig, foregroundPasses);

    private void DrawOrderedStylegrounds(Action orig, List<StylegroundPass> passes)
    {
        if (passes.Count == 0 || renderingLevel is not { } level)
        {
            orig();
            return;
        }

        level.BackgroundColor = Color.Transparent;
        foreach (StylegroundPass pass in passes)
        {
            if (pass.Hd is { } hd)
                drawHd!(hd, level);
            else if (pass.Buffer is { } buffer)
                DrawOrdinaryStylegrounds(level, buffer.Target);
        }
    }

    private static void DrawOrdinaryStylegrounds(Level level, RenderTarget2D texture)
    {
        Vector2 size = new(GameWidth, GameHeight);
        Vector2 scaledSize = size / level.ZoomTarget;
        Vector2 origin = level.ZoomTarget == 1f
            ? Vector2.Zero
            : (level.ZoomFocusPoint - scaledSize / 2f) / (size - scaledSize) * size;
        Vector2 padding = new(level.ScreenPadding, level.ScreenPadding * 9f / 16f);
        float scale = level.Zoom * ((GameWidth - 2f * level.ScreenPadding) / GameWidth);
        SpriteEffects effects = SpriteEffects.None;
        if (SaveData.Instance.Assists.MirrorMode)
        {
            padding.X = -padding.X;
            origin.X = GameWidth - origin.X;
            effects = SpriteEffects.FlipHorizontally;
        }

        Draw.SpriteBatch.Begin(SpriteSortMode.Deferred, premultiplied,
            SamplerState.PointClamp, DepthStencilState.Default, RasterizerState.CullNone,
            ColorGrade.Effect, Matrix.CreateScale(HdScale) * Engine.ScreenMatrix);
        try
        {
            Draw.SpriteBatch.Draw(texture, origin + padding, texture.Bounds, Color.White,
                0f, origin, scale, effects, 0f);
        }
        finally
        {
            Draw.SpriteBatch.End();
        }
    }
}
