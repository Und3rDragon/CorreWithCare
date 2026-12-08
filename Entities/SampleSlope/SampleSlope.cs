using System;
using System.Collections.Generic;
using Celeste.Mod.Entities;
using CorreWithCare.Core;
using CorreWithCare.Utils;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil.Cil;
using Monocle;
using MonoMod.Cil;
using static CorreWithCare.Core.ExtendedAttributes;

namespace CorreWithCare.Entities;

[Tracked(true)]
[CustomEntity("CorreWithCare/SampleSlope = Create")]
[exa.Credits("XaphanHelper for Slope reference source code", "ChroniaHelper GroupedBaseSolid for tile grid rendering reference")]
public class SampleSlope : Solid
{
    #region 钩子

    [SelectLoad]
    public static void Load()
    {
        On.Celeste.TheoCrystal.Update += TheoCrystalOnUpdate;
        On.Celeste.TheoCrystal.OnCollideH += TheoCrystalOnCollideH;
        On.Celeste.Glider.Update += GliderOnUpdate;
        On.Celeste.Glider.OnCollideH += GliderOnCollideH;
        On.Celeste.Puffer.Update += PufferOnUpdate;
        On.Celeste.Seeker.Update += SeekerOnUpdate;
        On.Celeste.Debris.Update += DebrisOnUpdate;
        On.Celeste.MoveBlock.Update += MoveBlockOnUpdate;
        On.Celeste.Actor.MoveH += OnActorMoveH;
        On.Celeste.Player.Update += ModPlayerUpdate;
        IL.Celeste.Player.NormalUpdate += ILPlayerNormalUpdate;
    }

    [SelectUnload]
    public static void Unload()
    {
        On.Celeste.TheoCrystal.Update -= TheoCrystalOnUpdate;
        On.Celeste.TheoCrystal.OnCollideH -= TheoCrystalOnCollideH;
        On.Celeste.Glider.Update -= GliderOnUpdate;
        On.Celeste.Glider.OnCollideH -= GliderOnCollideH;
        On.Celeste.Puffer.Update -= PufferOnUpdate;
        On.Celeste.Seeker.Update -= SeekerOnUpdate;
        On.Celeste.Debris.Update -= DebrisOnUpdate;
        On.Celeste.MoveBlock.Update -= MoveBlockOnUpdate;
        On.Celeste.Actor.MoveH -= OnActorMoveH;
        On.Celeste.Player.Update -= ModPlayerUpdate;
        IL.Celeste.Player.NormalUpdate -= ILPlayerNormalUpdate;
    }

    public static void SetCollisionBeforeUpdate(Entity entity)
    {
        foreach (SampleSlope slope in entity.Scene.Tracker.GetEntities<SampleSlope>())
        {
            if (slope.VisualOnly)
            {
                continue;
            }

            slope.Collidable = !slope.canJumpThrough || slope.CollideCheck(entity);
        }
    }

    public static void SetCollisionAfterUpdate(Entity entity)
    {
        foreach (SampleSlope slope in entity.Scene.Tracker.GetEntities<SampleSlope>())
        {
            if (slope.VisualOnly)
            {
                continue;
            }

            slope.Collidable = false;
        }
    }

    private static void TheoCrystalOnUpdate(On.Celeste.TheoCrystal.orig_Update orig, TheoCrystal self)
    {
        if (self.GetType() != typeof(TheoCrystal))
        {
            orig(self);
            return;
        }

        SetCollisionBeforeUpdate(self);
        orig(self);
        SetCollisionAfterUpdate(self);
    }

    private static void TheoCrystalOnCollideH(On.Celeste.TheoCrystal.orig_OnCollideH orig, TheoCrystal self, CollisionData data)
    {
        if (data.Hit is SampleSlope)
        {
            self.Speed.X *= -0.4f;
        }
        else
        {
            orig(self, data);
        }
    }

    private static void GliderOnUpdate(On.Celeste.Glider.orig_Update orig, Glider self)
    {
        if (self.GetType() != typeof(Glider))
        {
            orig(self);
            return;
        }

        SetCollisionBeforeUpdate(self);
        orig(self);
        SetCollisionAfterUpdate(self);
    }

    private static void GliderOnCollideH(On.Celeste.Glider.orig_OnCollideH orig, Glider self, CollisionData data)
    {
        if (data.Hit is SampleSlope)
        {
            if (self.Speed.X < -50f)
            {
                Audio.Play("event:/new_content/game/10_farewell/glider_wallbounce_left", self.Position);
            }
            else if (self.Speed.X > 50f)
            {
                Audio.Play("event:/new_content/game/10_farewell/glider_wallbounce_right", self.Position);
            }

            self.Speed.X *= -1f;
        }
        else
        {
            orig(self, data);
        }
    }

    private static void PufferOnUpdate(On.Celeste.Puffer.orig_Update orig, Puffer self)
    {
        if (self.GetType() != typeof(Puffer))
        {
            orig(self);
            return;
        }

        SetCollisionBeforeUpdate(self);
        orig(self);
        SetCollisionAfterUpdate(self);
    }

    private static void SeekerOnUpdate(On.Celeste.Seeker.orig_Update orig, Seeker self)
    {
        if (self.GetType() != typeof(Seeker))
        {
            orig(self);
            return;
        }

        SetCollisionBeforeUpdate(self);
        orig(self);
        SetCollisionAfterUpdate(self);
    }

    private static void DebrisOnUpdate(On.Celeste.Debris.orig_Update orig, Debris self)
    {
        if (self.GetType() != typeof(Debris))
        {
            orig(self);
            return;
        }

        SetCollisionBeforeUpdate(self);
        orig(self);
        SetCollisionAfterUpdate(self);
    }

    private static void MoveBlockOnUpdate(On.Celeste.MoveBlock.orig_Update orig, MoveBlock self)
    {
        if (self.GetType() != typeof(MoveBlock))
        {
            orig(self);
            return;
        }

        SetCollisionBeforeUpdate(self);
        orig(self);
        SetCollisionAfterUpdate(self);
    }

    private static float addedRunSpeed;

    private const float RunSpeedStep = 0.025f;

    private const float RunSpeedMax = 0.4f;

    private static SampleSlopePlatform ActivePlatform(Player player)
    {
        if (player?.Scene == null)
        {
            return null;
        }

        foreach (SampleSlopePlatform platform in player.Scene.Tracker.GetEntities<SampleSlopePlatform>())
        {
            if (platform.IsRiddenBy(player) && platform.Slope.AffectPlayerSpeed)
            {
                return platform;
            }
        }

        return null;
    }

    private static void ModPlayerUpdate(On.Celeste.Player.orig_Update orig, Player self)
    {
        SampleSlopePlatform platform = ActivePlatform(self);

        if (platform != null && self.Speed.X != 0f)
        {
            addedRunSpeed = Math.Min(RunSpeedMax, addedRunSpeed + RunSpeedStep);
        }
        else if (self.Speed.X == 0f)
        {
            addedRunSpeed = 0f;
        }
        else
        {
            addedRunSpeed = Math.Max(0f, addedRunSpeed - RunSpeedStep);
        }

        orig(self);
    }

    private static float DetermineSpeedXFactor()
    {
        if (Engine.Scene is not Level level)
        {
            return 1f;
        }

        Player player = level.Tracker.GetEntity<Player>();

        if (player == null || addedRunSpeed <= 0f)
        {
            return 1f;
        }

        SampleSlopePlatform platform = ActivePlatform(player);

        if (platform == null)
        {
            return 1f;
        }

        float magnitude = Math.Min(1f, Math.Abs(platform.Slope.SlopeFactor));
        int slideDir = platform.Slope.SlopeFactor >= 0f ? 1 : -1;

        bool goingDownhill = (slideDir > 0 && player.Speed.X > 0f) || (slideDir < 0 && player.Speed.X < 0f);

        float factor = goingDownhill ? addedRunSpeed : -addedRunSpeed;

        return 1f + factor * magnitude;
    }

    private static void ILPlayerNormalUpdate(ILContext il)
    {
        ILCursor cursor = new(il);

        if (cursor.TryGotoNext(MoveType.After, instr => instr.MatchLdcR4(90f))
            && cursor.TryGotoNext(MoveType.Before, instr => instr.OpCode == OpCodes.Stloc_S
                && (((VariableDefinition)instr.Operand).Index == 6 || ((VariableDefinition)instr.Operand).Index == 31)))
        {
            VariableDefinition variable = (VariableDefinition)cursor.Next.Operand;

            if (cursor.TryGotoNext(MoveType.Before, instr => instr.OpCode == OpCodes.Ldflda))
            {
                cursor.Emit(OpCodes.Pop);
                cursor.Emit(OpCodes.Ldloc_S, variable);
                cursor.EmitDelegate<Func<float>>(DetermineSpeedXFactor);
                cursor.Emit(OpCodes.Mul);
                cursor.Emit(OpCodes.Stloc_S, variable);
                cursor.Emit(OpCodes.Ldarg_0);
            }
        }
    }

    private static bool OnActorMoveH(On.Celeste.Actor.orig_MoveH orig, Actor self, float moveH, Collision onCollide, Solid pusher)
    {
        if (self.CollideCheck<SampleSlope>(self.Position + Vector2.UnitY) && self.GetType() != typeof(Player))
        {
            moveH = 0f;
        }

        return orig(self, moveH, onCollide, pusher);
    }

    #endregion

    private const int TileSize = 8;

    private const int MaxSlopeRows = 480;

    // 配置

    private readonly char tileType;

    private readonly bool bgTexture;

    private readonly int slideMode;

    private readonly bool refillOnSlide;

    private readonly bool stickyDash;

    private readonly bool canJumpThrough;

    private readonly bool affectPlayerSpeed;

    private readonly bool rainbow;

    private readonly int renderMode;

    private readonly bool upsideDown;

    public bool CanSlide => slideMode >= 1;

    public bool ForceSlide => slideMode >= 2;

    public bool RefillOnSlide => refillOnSlide;

    public bool StickyDash => stickyDash;

    public bool CanJumpThrough => canJumpThrough;

    public bool AffectPlayerSpeed => affectPlayerSpeed;

    public bool VisualOnly => renderMode == 1;

    public bool NoRender => renderMode == 2;

    public bool UpsideDownMode => upsideDown;

    // 几何

    public float SlopeLeft { get; private set; }

    public float SlopeRight { get; private set; }

    public float SlopeTop { get; private set; }

    public float SlopeBottom { get; private set; }

    public float SlopeWidth => SlopeRight - SlopeLeft;

    public float SlopeHeight => SlopeBottom - SlopeTop;

    private float yLeft;

    private float yRight;

    public float SlopeFactor { get; private set; }

    public bool Flat { get; private set; }

    public float SlopeYAt(float x)
    {
        if (Flat)
        {
            return yLeft;
        }

        return yLeft + (x - SlopeLeft) * SlopeFactor;
    }

    private float SolidStartXAt(float y)
    {
        if (Flat)
        {
            return SlopeLeft;
        }

        return MathHelper.Clamp(SlopeLeft + (y - yLeft) / SlopeFactor, SlopeLeft, SlopeRight);
    }

    // 渲染数据

    private VirtualRenderTarget bakedTarget;

    private int bakedCols;

    private int bakedRows;

    private bool bakeTried;

    public static Entity Create(Level level, LevelData levelData, vec2 offset, EntityData entityData)
    {
        try
        {
            return new SampleSlope(entityData, offset);
        }
        catch (Exception e)
        {
            Log.Info($"[SampleSlope] factory failed: {e}");
            return null;
        }
    }

    public SampleSlope(EntityData data, Vector2 offset)
        : base(data.Position + offset, 1, 1, true)
    {
        string tileAttr = data.Attr("tiletype", "1");
        tileType = tileAttr.Length > 0 ? tileAttr[0] : '1';

        bgTexture = data.Bool("bgTexture", false);
        slideMode = Math.Clamp(data.Int("slideMode", 0), 0, 2);
        refillOnSlide = data.Bool("refillOnSlide", true);
        stickyDash = data.Bool("stickyDash", false);
        canJumpThrough = data.Bool("canJumpThrough", false);
        affectPlayerSpeed = data.Bool("affectPlayerSpeed", false);
        rainbow = data.Bool("rainbow", false);
        renderMode = Math.Clamp(data.Int("renderMode", 0), 0, 2);
        upsideDown = data.Bool("upsideDown", false);

        Tag = Tags.TransitionUpdate;
        AllowStaticMovers = false;
        Collidable = false;
        SurfaceSoundIndex = data.Int("surfaceSoundIndex", 8);
        Depth = -10003;

        vec2[] nodes = data.NodesWithPosition(offset);
        Vector2 start = Position;

        Vector2 end = start;

        foreach (vec2 node in nodes)
        {
            if (node != start)
            {
                end = node;
                break;
            }
        }

        BuildGeometry(start, end);

        if (!VisualOnly)
        {
            BuildCollider();
        }

        ldm.LoadHook(typeof(SampleSlope));
        ldm.LoadHook(typeof(SampleSlopePlatform));

    }

    private void BuildGeometry(Vector2 start, Vector2 end)
    {
        SlopeLeft = Math.Min(start.X, end.X);
        SlopeRight = Math.Max(start.X, end.X);
        SlopeTop = Math.Min(start.Y, end.Y);
        SlopeBottom = Math.Max(start.Y, end.Y);

        if (SlopeRight - SlopeLeft < TileSize)
        {
            SlopeRight = SlopeLeft + TileSize;
        }

        if (start.X <= end.X)
        {
            yLeft = start.Y;
            yRight = end.Y;
        }
        else
        {
            yLeft = end.Y;
            yRight = start.Y;
        }

        yLeft = SnapToTileGrid(yLeft);
        yRight = SnapToTileGrid(yRight);

        SlopeFactor = (yRight - yLeft) / (SlopeRight - SlopeLeft);

        if (Math.Abs(SlopeBottom - SlopeTop) < 1f)
        {
            Flat = true;
            SlopeFactor = 0f;
            yLeft = yRight = SlopeTop;
            SlopeBottom = SlopeTop + TileSize;
        }
    }

    private static float SnapToRoomGrid(float value, float gridOffset)
    {
        float grid = MathF.Round((value - gridOffset) / TileSize) * TileSize + gridOffset;

        return MathF.Abs(value - grid) <= 1f ? grid : value;
    }

    private void RecomputeBounds()
    {
        SlopeTop = Math.Min(yLeft, yRight);
        SlopeBottom = Math.Max(yLeft, yRight);
        SlopeFactor = (yRight - yLeft) / (SlopeRight - SlopeLeft);
        Flat = MathF.Abs(yRight - yLeft) < 0.5f;

        if (Flat)
        {
            SlopeFactor = 0f;
            SlopeBottom = SlopeTop + TileSize;
        }

        if (!VisualOnly)
        {
            BuildCollider();
        }
    }

    private static float SnapToTileGrid(float value)
    {
        float grid = MathF.Round(value / TileSize) * TileSize;

        return MathF.Abs(value - grid) <= 1f ? grid : value;
    }

    private void BuildCollider()
    {
        ColliderList list = new();
        int added = 0;

        int rows = Math.Min((int)Math.Round(SlopeBottom - SlopeTop), MaxSlopeRows);
        for (int i = 0; i < rows; i++)
        {
            float y = SlopeTop + i;
            float xHit = SolidStartXAt(y);

            float xStart = upsideDown ? xHit : SlopeLeft;
            float xEnd = upsideDown ? SlopeRight : xHit;

            float w = xEnd - xStart;

            if (w <= 0f)
            {
                continue;
            }

            list.Add(new Hitbox(w, 1f, xStart - Position.X, y - Position.Y));
            added++;
        }

        if (added > 0)
        {
            Collider = list;
        }
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);

        Level level = SceneAs<Level>();

        float gridOffsetY = ((level.Bounds.Y % TileSize) + TileSize) % TileSize;
        float snappedLeft = SnapToRoomGrid(yLeft, gridOffsetY);
        float snappedRight = SnapToRoomGrid(yRight, gridOffsetY);

        if (snappedLeft != yLeft || snappedRight != yRight)
        {
            yLeft = snappedLeft;
            yRight = snappedRight;
            RecomputeBounds();
        }

        if (!VisualOnly)
        {
            scene.Add(new SampleSlopePlatform(this));
        }
    }

    public override void Removed(Scene scene)
    {
        base.Removed(scene);

        if (bakedTarget != null)
        {
            try
            {
                bakedTarget.Dispose();
            }
            catch
            {

            }

            bakedTarget = null;
        }
    }

    public override void Update()
    {
        base.Update();

        if (!bakeTried)
        {
            bakeTried = true;

            try
            {
                BuildGrids();
            }
            catch (Exception e)
            {
                Log.Info($"[SampleSlope] bake failed: {e}");
            }
        }
    }

    private const int BlendCells = 2;

    private const int AutotileMargin = 2;

    private void BuildGrids()
    {
        int slopeCols = Math.Max(1, (int)Math.Ceiling(SlopeWidth / TileSize));

        bakedCols = slopeCols + BlendCells * 2;

        bakedRows = Math.Max(1, (int)Math.Ceiling(SlopeHeight / TileSize)) + BlendCells;

        VirtualMap<char> map = new(bakedCols + AutotileMargin * 2, bakedRows + AutotileMargin, '0');

        for (int x = 0; x < map.Columns; x++)
        {
            for (int y = 0; y < map.Rows; y++)
            {
                map[x, y] = tileType;
            }
        }

        Autotiler.Behaviour behaviour = new()
        {
            EdgesExtend = false,
            EdgesIgnoreOutOfLevel = false,
            PaddingIgnoreOutOfLevel = false,
        };

        Autotiler autotiler = bgTexture ? GFX.BGAutotiler : GFX.FGAutotiler;

        if (autotiler == null)
        {
            return;
        }

        TileGrid grid = autotiler.GenerateMap(map, behaviour).TileGrid;

        if (grid == null)
        {
            return;
        }

        BakeGrid(grid);
    }

    private void BakeGrid(TileGrid grid)
    {
        int texW = Math.Max(1, bakedCols * TileSize);
        int texH = Math.Max(1, bakedRows * TileSize);

        bakedTarget = VirtualContent.CreateRenderTarget($"CorreWithCare/SampleSlope/{GetHashCode()}", texW, texH, depth: false, preserve: true);

        GraphicsDevice device = Engine.Instance.GraphicsDevice;
        RenderTargetBinding[] previous = device.GetRenderTargets();

        device.SetRenderTarget(bakedTarget);

        try
        {
            device.Clear(Color.Transparent);

            Draw.SpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);

            for (int x = 0; x < bakedCols; x++)
            {
                for (int y = 0; y < bakedRows; y++)
                {
                    int gx = x + AutotileMargin;

                    if (gx >= grid.Tiles.Columns || y >= grid.Tiles.Rows)
                    {
                        continue;
                    }

                    grid.Tiles[gx, y]?.Draw(new Vector2(x * TileSize, y * TileSize));
                }
            }

            Draw.SpriteBatch.End();
        }
        finally
        {
            if (previous.Length > 0 && previous[0].RenderTarget is RenderTarget2D target)
            {
                device.SetRenderTarget(target);
            }
            else
            {
                device.SetRenderTarget(null);
            }
        }
    }

    public override void Render()
    {
        base.Render();

        if (NoRender || bakedTarget == null || bakedTarget.Target == null)
        {
            return;
        }

        Texture2D texture = bakedTarget.Target;

        int width = texture.Width;
        int height = texture.Height;

        float originX = SlopeLeft - BlendCells * TileSize;
        int originY = (int)Math.Round(SlopeTop);

        for (int c = 0; c < width; c++)
        {
            float worldX = originX + c;
            int offset = (int)Math.Round(SurfaceFor(worldX) - SlopeTop);

            if (offset >= height)
            {
                continue;
            }

            int columnX = (int)Math.Round(worldX);
            Color tint = TintAt(worldX, originY + offset);

            int innerStart = ((offset + TileSize) / TileSize) * TileSize;

            for (int y = innerStart; y < height; y += TileSize)
            {
                int stripHeight = Math.Min(TileSize, height - y);

                Draw.SpriteBatch.Draw(texture, new Rectangle(columnX, originY + y, 1, stripHeight),
                    new Rectangle(c, y, 1, stripHeight), tint);
            }

            int surfaceHeight = Math.Min(TileSize, height - offset);

            Draw.SpriteBatch.Draw(texture, new Rectangle(columnX, originY + offset, 1, surfaceHeight),
                new Rectangle(c, 0, 1, surfaceHeight), tint);
        }
    }

    private float SurfaceFor(float worldX)
    {
        if (worldX <= SlopeLeft)
        {
            return SlopeYAt(SlopeLeft);
        }

        if (worldX >= SlopeRight)
        {
            return SlopeYAt(SlopeRight);
        }

        return SlopeYAt(worldX);
    }

    private Color TintAt(float x, float y)
    {
        if (!rainbow)
        {
            return Color.White;
        }

        float value = ((new Vector2(x, y).Length() + Scene.TimeActive * 50f) % 280f) / 280f;

        return Calc.HsvToColor(0.4f + Calc.YoYo(value) * 0.4f, 0.4f, 0.9f);
    }

}
