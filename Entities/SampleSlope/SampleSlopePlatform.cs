using System;
using System.Collections;
using Celeste.Mod.Entities;
using CorreWithCare.Core;
using CorreWithCare.Imports;
using Microsoft.Xna.Framework;
using Monocle;
using static CorreWithCare.Core.ExtendedAttributes;

namespace CorreWithCare.Entities;

[Tracked(true)]
public class SampleSlopePlatform : Solid
{
    private readonly SampleSlope slope;

    private Vector2 startPosition;

    private Vector2 endPosition;

    public string Side => slope.SlopeFactor >= 0f ? "Left" : "Right";

    private float Ratio => Math.Abs(slope.SlopeFactor);

    private float LookAhead => Side == "Left" ? -4f : 4f;

    private float SlopeHeight => slope.SlopeBottom - slope.SlopeTop;

    private float SlopeWidth => slope.SlopeWidth;

    public SampleSlope Slope => slope;

    public bool IsRiddenBy(Player player) => player != null && GetPlayerRider() == player;

    public bool Sliding;

    public string PlayerPose = "";

    public bool CollidableForPlayer;

    public bool PreventCollision;

    private bool startPositioned;

    public SampleSlopePlatform(SampleSlope slope)
        : base(
            new Vector2(
                slope.SlopeLeft,
                slope.UpsideDownMode ? slope.SlopeTop : slope.SlopeTop + slope.SlopeHeight - 4f),
            Math.Max(8f, slope.SlopeWidth + 8f),
            4f,
            true)
    {
        this.slope = slope;

        float colliderOffsetY = slope.UpsideDownMode ? -4f : 8f;

        Collider = new Hitbox(Math.Max(8f, slope.SlopeWidth + 8f), 4f, 0f, colliderOffsetY);
        SurfaceSoundIndex = slope.SurfaceSoundIndex;
        Depth = slope.Depth;
    }

    #region 钩子

    [SelectLoad]
    public static void Load()
    {
        On.Celeste.Solid.MoveVExact += OnSolidMoveVExact;
        On.Celeste.Solid.Update += OnSolidUpdate;
        On.Celeste.Player.RefillDash += OnPlayerRefillDash;
        On.Monocle.Sprite.Play += PlayerSpritePlayHook;
    }

    [SelectUnload]
    public static void Unload()
    {
        On.Celeste.Solid.MoveVExact -= OnSolidMoveVExact;
        On.Celeste.Solid.Update -= OnSolidUpdate;
        On.Celeste.Player.RefillDash -= OnPlayerRefillDash;
        On.Monocle.Sprite.Play -= PlayerSpritePlayHook;
    }

    private static void OnSolidMoveVExact(On.Celeste.Solid.orig_MoveVExact orig, Solid self, int move)
    {
        if (self is not SampleSlopePlatform platform)
        {
            orig(self, move);
            return;
        }

        Player player = self.Scene?.Tracker.GetEntity<Player>();

        if (player != null)
        {
            if (move < 0)
            {
                if (player.IsRiding(self))
                {
                    self.Collidable = false;
                    player.MoveVExact(move);
                    self.Collidable = true;
                }
                else if (!player.TreatNaive
                         && self.CollideCheck(player, self.Position + Vector2.UnitY * move)
                         && !self.CollideCheck(player))
                {
                    self.Collidable = false;
                    player.MoveVExact((int)(self.Top + move - player.Bottom));
                    self.Collidable = true;
                }
            }
            else
            {
                if (player.IsRiding(self) && (platform.slope.StickyDash || player.StateMachine.State != Player.StDash))
                {
                    self.Collidable = false;
                    player.MoveVExact(move);
                    self.Collidable = true;
                }
            }
        }

        self.Y += move;
        self.MoveStaticMovers(Vector2.UnitY * move);
    }

    private static void OnSolidUpdate(On.Celeste.Solid.orig_Update orig, Solid self)
    {
        foreach (SampleSlopePlatform platform in self.Scene.Tracker.GetEntities<SampleSlopePlatform>())
        {
            if (platform.InView())
            {
                if ((!platform.HasPlayerRider() && !platform.CollideCheck<Player>(platform.Position + Vector2.UnitY)) || platform.PreventCollision)
                {
                    platform.Collidable = false;
                }
            }
        }

        orig(self);
    }

    private static bool OnPlayerRefillDash(On.Celeste.Player.orig_RefillDash orig, Player self)
    {
        if (self.Scene != null)
        {
            foreach (SampleSlopePlatform platform in self.Scene.Tracker.GetEntities<SampleSlopePlatform>())
            {
                if (platform.InView()
                    && platform.GetPlayerRider() == self
                    && platform.slope.ForceSlide
                    && platform.Sliding
                    && !platform.slope.RefillOnSlide)
                {
                    return false;
                }
            }
        }

        return orig(self);
    }

    private static void PlayerSpritePlayHook(On.Monocle.Sprite.orig_Play orig, Sprite self, string id, bool restart = false, bool randomizeFrame = false)
    {
        if (self.Entity is Player player && player.Sprite == self && self.Scene is Level level
            && player.StateMachine.State != Player.StDash)
        {
            foreach (SampleSlopePlatform platform in level.Tracker.GetEntities<SampleSlopePlatform>())
            {
                if (platform.PlayerPose != "" && platform.Active)
                {
                    if (player.Sprite.Animations.ContainsKey(platform.PlayerPose))
                    {
                        id = platform.PlayerPose;
                    }

                    break;
                }
            }
        }

        orig(self, id, restart, randomizeFrame);
    }

    #endregion

    public override void Added(Scene scene)
    {
        base.Added(scene);
        startPosition = Position;
        startPositioned = true;
    }

    public override void Update()
    {
        base.Update();

        Player player = SceneAs<Level>()?.Tracker.GetEntity<Player>();

        PlayerPose = "";

        if (player == null)
        {
            Collidable = false;
            return;
        }

        if (slope.UpsideDownMode)
        {
            UpdateCeiling(player);
            return;
        }

        if (Sliding && (player.Sprite.CurrentAnimationID != "duck" || player.Speed.X == 0 || Input.Jump.Pressed))
        {
            Sliding = false;
        }

        if (player.BottomCenter.X < slope.SlopeLeft - 1f || player.BottomCenter.X > slope.SlopeRight + 1f)
        {
            Position = startPosition;
            Collidable = false;
            Sliding = false;
            return;
        }

        if (player.Right <= Left - 16 || player.Left >= Right + 16)
        {
            Position = startPosition;
        }
        else
        {
            if (player.Right <= Left || player.Left >= Right)
            {
                Position = startPosition;
            }

            if (player.Bottom > startPosition.Y + 4)
            {
                Collidable = false;
            }
            else
            {
                SetCollision(player);
            }

            if (Side == "Left")
            {
                if (slope.CanSlide && player.IsRiding(this)
                    && (slope.ForceSlide || (Input.MoveY == 1 && Input.MoveX != -1))
                    && player.Left >= Left)
                {
                    Sliding = true;
                    PlayerPose = "XaphanHelper_slopeSlide";
                    player.Sprite.Scale = new Vector2(1f, 1f);
                    player.Ducking = false;

                    if (player.Facing != Facings.Right)
                    {
                        player.Facing = Facings.Right;
                    }

                    if (player.Hair != null && player.Hair.Facing != Facings.Right)
                    {
                        player.Hair.Facing = Facings.Right;
                    }

                    float accel = slope.ForceSlide ? 28f : 18f;

                    if (player.Speed.X <= 250f - accel)
                    {
                        player.Speed.X += accel;
                    }
                    else
                    {
                        player.Speed.X = 250f;
                    }
                }

                if (player.BottomCenter.X < Right + 16 && Position.Y >= startPosition.Y - SlopeHeight - 4)
                {
                    endPosition = new Vector2(startPosition.X, SurfaceYAt(player.BottomCenter.X + LookAhead));
                    Add(new Coroutine(MoveSlope()));
                }
            }
            else if (Side == "Right")
            {
                if (slope.CanSlide && player.IsRiding(this)
                    && (slope.ForceSlide || (Input.MoveY == 1 && Input.MoveX != 1))
                    && player.Right <= Right)
                {
                    Sliding = true;
                    PlayerPose = "XaphanHelper_slopeSlide";
                    player.Sprite.Scale = new Vector2(1f, 1f);
                    player.Ducking = false;

                    if (player.Facing != Facings.Left)
                    {
                        player.Facing = Facings.Left;
                    }

                    if (player.Hair != null && player.Hair.Facing != Facings.Left)
                    {
                        player.Hair.Facing = Facings.Left;
                    }

                    float accel = slope.ForceSlide ? 28f : 18f;

                    if (player.Speed.X >= -250f + accel)
                    {
                        player.Speed.X -= accel;
                    }
                    else
                    {
                        player.Speed.X = -250f;
                    }
                }

                if (player.BottomCenter.X > Left - 16 && Position.Y >= startPosition.Y - SlopeHeight - 4)
                {
                    endPosition = new Vector2(startPosition.X, SurfaceYAt(player.BottomCenter.X + LookAhead));
                    Add(new Coroutine(MoveSlope()));
                }
            }

            if (Collidable && CollideCheck<Player>())
            {
                player.Position -= Vector2.UnitY;
            }
        }

        CollidableForPlayer = Collidable;
    }

    private float SurfaceYAt(float x)
    {
        float clamped = Math.Clamp(x, slope.SlopeLeft, slope.SlopeRight);

        return MathF.Floor(slope.SlopeYAt(clamped)) - 8f;
    }

    public IEnumerator MoveSlope()
    {
        MoveToY(Math.Max(endPosition.Y, startPosition.Y - SlopeHeight - 4), 0);

        yield return null;
    }

    private void UpdateCeiling(Player player)
    {
        if (!APIGravityHelper.PlayerInverted)
        {
            Collidable = false;
            return;
        }

        float px = player.Center.X;

        if (px < slope.SlopeLeft - 8f || px > slope.SlopeRight + 8f)
        {
            Position = startPosition;
            Collidable = false;
            return;
        }

        float clampedX = Math.Clamp(px, slope.SlopeLeft, slope.SlopeRight);
        float surfaceY = MathF.Floor(slope.SlopeYAt(clampedX));

        int move = (int)Math.Round(surfaceY - Position.Y);

        if (move != 0)
        {

            if (player.Top >= Bottom - 2f && player.Top <= Bottom + 2f)
            {
                player.MoveVExact(move);
            }

            Position.Y += move;
        }

        Collidable = !PreventCollision && player.Top <= Bottom + 8f && player.Top >= Bottom - 8f;

        UpdateCeilingSliding(player);
    }

    private void UpdateCeilingSliding(Player player)
    {
        if (!slope.CanSlide)
        {
            Sliding = false;
            return;
        }

        int slideDir = slope.SlopeFactor >= 0f ? -1 : 1;

        bool downHeld = slope.ForceSlide
            || (Input.MoveY == -1 && (slideDir > 0 ? Input.MoveX != -1 : Input.MoveX != 1));

        if (!IsRiddenBy(player) || !downHeld)
        {
            Sliding = false;
            return;
        }

        Sliding = true;

        float accel = slope.ForceSlide ? 28f : 18f;
        float steepness = Math.Min(Math.Abs(slope.SlopeFactor), 1f);
        accel *= Math.Max(0.5f, steepness);

        player.Speed.X = slideDir > 0
            ? Math.Min(250f, player.Speed.X + accel)
            : Math.Max(-250f, player.Speed.X - accel);
    }

    public void SetCollision(Player player)
    {
        if (PreventCollision)
        {
            Collidable = false;
            return;
        }

        if (player == null)
        {
            Collidable = false;
            return;
        }

        if (slope.CanJumpThrough)
        {
            Collidable = player.Bottom <= Top + 2;
        }
        else
        {
            Collidable = true;
        }
    }

    public bool InView()
    {
        Camera camera = SceneAs<Level>().Camera;

        return X > camera.X - 16f && Y > camera.Y - 16f && X < camera.X + 320f + 16f && Y < camera.Y + 180f + 16f;
    }

    public void RestoreCollisionForPlayer()
    {
        Collidable = CollidableForPlayer;
    }
}
