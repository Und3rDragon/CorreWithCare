using Celeste.Mod.Entities;
using CorreWithCare.Core;
using Microsoft.Xna.Framework;
using Monocle;
using static CorreWithCare.Core.ExtendedAttributes;

namespace CorreWithCare.Entities.BlocksOfFlag;

/// <summary>
/// 用指定 flag 替代梦境冲刺状态来激活的梦块：flag 为 true 时外观和功能与已激活的梦块一致，可以冲刺进入。
/// </summary>
[TrackedAs(typeof(DreamBlock))]
[Tracked]
[CustomEntity("CorreWithCare/DreamBlockOfFlag")]
public class DreamBlockOfFlag : DreamBlock
{
    [SelectLoad]
    public static void Load()
    {
        On.Celeste.Player.DreamDashCheck += PlayerDreamDashCheck;
    }

    [SelectUnload]
    public static void Unload()
    {
        On.Celeste.Player.DreamDashCheck -= PlayerDreamDashCheck;
    }

    private static bool PlayerDreamDashCheck(On.Celeste.Player.orig_DreamDashCheck orig, Player self, Vector2 dir)
    {
        if (self.Inventory.DreamDash)
        {
            if (self.CollideFirst<DreamBlock>(self.Position + dir) is DreamBlockOfFlag block && !block.IsActive)
            {
                return false;
            }

            return orig(self, dir);
        }

        if (self.CollideFirst<DreamBlock>(self.Position + dir) is not DreamBlockOfFlag target || !target.IsActive)
        {
            return false;
        }

        Level level = self.SceneAs<Level>();
        level.Session.Inventory.DreamDash = true;
        try
        {
            return orig(self, dir);
        }
        finally
        {
            level.Session.Inventory.DreamDash = false;
        }
    }

    private readonly string flag;
    private Tween nodeTween;

    public DreamBlockOfFlag(EntityData data, Vector2 offset)
        : base(data, offset)
    {
        flag = data.Attr("flag", "flag");
        Depth = data.Int("depth", -11000);
        LoadingManager.LoadHook(typeof(DreamBlockOfFlag));
    }

    private bool IsActive => SceneAs<Level>().Session.GetFlag(flag);

    public override void Added(Scene scene)
    {
        base.Added(scene);

        if (node.HasValue)
        {
            Tween vanillaTween = Get<Tween>();
            if (vanillaTween != null)
            {
                Remove(vanillaTween);
            }
        }

        if (IsActive)
        {
            if (!playerHasDreamDash)
            {
                ActivateNoRoutine();
            }
            AddNodeTween();
        }
        else if (playerHasDreamDash)
        {
            DeactivateNoRoutine();
        }
    }

    public override void Update()
    {
        bool active = IsActive;
        if (active != playerHasDreamDash)
        {
            if (active)
            {
                ActivateNoRoutine();
                AddNodeTween();
            }
            else
            {
                DeactivateNoRoutine();
                RemoveNodeTween();
            }
        }

        base.Update();
    }

    private void AddNodeTween()
    {
        if (!node.HasValue || nodeTween != null)
        {
            return;
        }

        Vector2 start = Position;
        Vector2 end = node.Value;
        float duration = Vector2.Distance(start, end) / 12f;
        if (fastMoving)
        {
            duration /= 3f;
        }

        Tween tween = Tween.Create(Tween.TweenMode.YoyoLooping, Ease.SineInOut, duration, start: true);
        tween.OnUpdate = t =>
        {
            Vector2 target = Vector2.Lerp(start, end, t.Eased);
            float moveH = target.X - X - movementCounter.X;
            float moveV = target.Y - Y - movementCounter.Y;
            if (Collidable)
            {
                MoveH(moveH);
                MoveV(moveV);
            }
            else
            {
                MoveHNaive(moveH);
                MoveVNaive(moveV);
            }
        };

        nodeTween = tween;
        Add(tween);
    }

    private void RemoveNodeTween()
    {
        if (nodeTween != null)
        {
            Remove(nodeTween);
            nodeTween = null;
        }
    }
}
