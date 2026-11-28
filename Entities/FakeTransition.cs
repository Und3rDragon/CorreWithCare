using System;
using System.Collections.Generic;
using System.Reflection;
using Celeste;
using Celeste.Mod.Entities;
using CorreWithCare.Core;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod.RuntimeDetour;
using static CorreWithCare.Core.ExtendedAttributes;

namespace CorreWithCare.Entities;

/// <summary>
/// 房间切换器：以实体位置为起点朝四个方向拉出射线，射线充当镜头边界，
/// 玩家越过射线时播放一次切房间转场，镜头随之换到射线的另一侧。
/// </summary>
[Tracked]
[CustomEntity("CorreWithCare/FakeTransition")]
public class FakeTransition : BaseEntity
{
    private const float Padding = 4f;

    /// <summary>
    /// 射线屏障方向
    /// </summary>
    private struct Barrier
    {
        public bool Vertical;
        public float At;
        public float Min;
        public float Max;
        public int Side;
    }

    private readonly bool up;
    private readonly bool down;
    private readonly bool left;
    private readonly bool right;

    private Barrier[] barriers;

    public FakeTransition(EntityData data, vec2 offset) : base(data, offset)
    {
        up = data.Bool("up");
        down = data.Bool("down");
        left = data.Bool("left");
        right = data.Bool("right");

        ldm.LoadHook(typeof(FakeTransition));
    }

    public override void Update()
    {
        base.Update();

        if (Scene is not Level level || level.transition != null)
        {
            return;
        }

        Player player = level.Tracker.GetEntity<Player>();

        if (player == null)
        {
            return;
        }

        Initialize(player, level);

        for (int i = 0; i < barriers.Length; i++)
        {
            Barrier barrier = barriers[i];

            if (!Overlaps(barrier, player))
            {
                // 射线覆盖不到时侧向状态跟随玩家
                barrier.Side = (barrier.Vertical ? player.CenterX : player.CenterY) < barrier.At ? -1 : 1;
                barriers[i] = barrier;
                continue;
            }

            if (!Crossed(barrier, player))
            {
                continue;
            }

            StartTransition(level, player, i);
            return;
        }
    }

    // 按房间边缘和实体位置把四个方向的射线换算成屏障范围
    private void Initialize(Player player, Level level)
    {
        if (barriers != null)
        {
            return;
        }

        Rectangle bounds = level.Bounds;
        List<Barrier> list = new();

        if (up)
        {
            list.Add(new Barrier { Vertical = true, At = Position.X, Min = bounds.Top, Max = Math.Max(bounds.Top, Position.Y) });
        }

        if (down)
        {
            list.Add(new Barrier { Vertical = true, At = Position.X, Min = Math.Min(bounds.Bottom, Position.Y), Max = bounds.Bottom });
        }

        if (left)
        {
            list.Add(new Barrier { Vertical = false, At = Position.Y, Min = bounds.Left, Max = Math.Max(bounds.Left, Position.X) });
        }

        if (right)
        {
            list.Add(new Barrier { Vertical = false, At = Position.Y, Min = Math.Min(bounds.Right, Position.X), Max = bounds.Right });
        }

        for (int i = 0; i < list.Count; i++)
        {
            Barrier barrier = list[i];
            float value = barrier.Vertical ? player.CenterX : player.CenterY;

            barrier.Side = value < barrier.At ? -1 : 1;
            list[i] = barrier;
        }

        barriers = list.ToArray();
    }

    private static bool Overlaps(Barrier barrier, Player player)
    {
        return barrier.Vertical
            ? player.Bottom > barrier.Min && player.Top < barrier.Max
            : player.Right > barrier.Min && player.Left < barrier.Max;
    }

    // 玩家在射线左侧/上方时看他的右边缘/下边缘，在右侧/下方时看他的左边缘/上边缘
    private static bool Crossed(Barrier barrier, Player player)
    {
        if (barrier.Vertical)
        {
            return barrier.Side < 0 ? player.Right > barrier.At : player.Left < barrier.At;
        }

        return barrier.Side < 0 ? player.Bottom > barrier.At : player.Top < barrier.At;
    }

    private void StartTransition(Level level, Player player, int index)
    {
        int side = -barriers[index].Side;

        // 同一条线上的射线一起翻面
        for (int i = 0; i < barriers.Length; i++)
        {
            if (barriers[i].Vertical == barriers[index].Vertical && barriers[i].At == barriers[index].At)
            {
                barriers[i].Side = side;
            }
        }

        Barrier barrier = barriers[index];

        // 玩家落到射线另一侧，留出余量
        vec2 playerFrom = player.Position;
        vec2 playerTo = player.Position;

        if (barrier.Vertical)
        {
            playerTo.X = side > 0
                ? barrier.At + Padding - (player.Left - playerFrom.X)
                : barrier.At - Padding - (player.Right - playerFrom.X);
        }
        else
        {
            playerTo.Y = side > 0
                ? barrier.At + Padding - (player.Top - playerFrom.Y)
                : barrier.At - Padding - (player.Bottom - playerFrom.Y);
        }

        vec2 cameraFrom = level.Camera.Position;
        vec2 cameraTo = level.GetFullCameraTargetAt(player, playerTo);

        level.transition = new Coroutine(TransitionRoutine(level, player, playerFrom, playerTo, cameraFrom, cameraTo));
    }

    private static ien TransitionRoutine(Level level, Player player, vec2 playerFrom, vec2 playerTo, vec2 from, vec2 to)
    {
        float at = 0f;

        while (at < 1f && level != null)
        {
            yield return null;

            at = Calc.Approach(at, 1f, Engine.DeltaTime / level.NextTransitionDuration);

            float ease = Ease.CubeOut(at);

            player.Position = vec2.Lerp(playerFrom, playerTo, ease);
            level.Camera.Position = at > 0.9f ? to : vec2.Lerp(from, to, ease);
        }

        if (level != null)
        {
            player.Position = playerTo;
            level.Camera.Position = to;
            level.transition = null;
        }
    }

    // 把镜头目标夹在玩家所在的一侧，只对与镜头视野重叠的射线生效
    private void ClampCamera(Player player, Level level, ref vec2 target)
    {
        Initialize(player, level);

        vec2 camera = level.Camera.Position;

        for (int i = 0; i < barriers.Length; i++)
        {
            Barrier barrier = barriers[i];

            if (barrier.Vertical)
            {
                if (camera.Y + cons.GameHeight <= barrier.Min || camera.Y >= barrier.Max)
                {
                    continue;
                }

                target.X = player.CenterX < barrier.At
                    ? Math.Min(target.X, barrier.At - cons.GameWidth)
                    : Math.Max(target.X, barrier.At);
            }
            else
            {
                if (camera.X + cons.GameWidth <= barrier.Min || camera.X >= barrier.Max)
                {
                    continue;
                }

                target.Y = player.CenterY < barrier.At
                    ? Math.Min(target.Y, barrier.At - cons.GameHeight)
                    : Math.Max(target.Y, barrier.At);
            }
        }
    }

    private delegate vec2 orig_get_CameraTarget(Player self);

    private static Hook cameraTargetHook;

    [SelectLoad]
    private static void Load()
    {
        cameraTargetHook = new Hook(
            typeof(Player).GetMethod("get_CameraTarget"),
            typeof(FakeTransition).GetMethod(nameof(PlayerCameraTarget), BindingFlags.NonPublic | BindingFlags.Static)
        );
    }

    [SelectUnload]
    private static void Unload()
    {
        cameraTargetHook?.Dispose();
        cameraTargetHook = null;
    }

    private static vec2 PlayerCameraTarget(orig_get_CameraTarget orig, Player self)
    {
        vec2 target = orig(self);

        if (self.Scene is not Level level)
        {
            return target;
        }

        List<Entity> entities = level.Tracker.GetEntities<FakeTransition>();

        for (int i = 0; i < entities.Count; i++)
        {
            (entities[i] as FakeTransition)?.ClampCamera(self, level, ref target);
        }

        Rectangle bounds = level.Bounds;

        if (bounds.Width >= cons.GameWidth)
        {
            target.X = Calc.Clamp(target.X, bounds.Left, bounds.Right - cons.GameWidth);
        }

        if (bounds.Height >= cons.GameHeight)
        {
            target.Y = Calc.Clamp(target.Y, bounds.Top, bounds.Bottom - cons.GameHeight);
        }

        return target;
    }
}
