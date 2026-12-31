using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;

namespace CorreWithCare.Entities.BlocksOfFlag;

/// <summary>
/// 需要指定 flag 为 true 才能被冲刺撞碎的冲刺方块；flag 为 false 时等同于普通固体方块。
/// </summary>
[TrackedAs(typeof(DashBlock))]
[Tracked]
[CustomEntity("CorreWithCare/DashBlockOfFlag")]
public class DashBlockOfFlag : DashBlock
{
    private readonly string flag;
    private readonly int depthValue;

    public DashBlockOfFlag(EntityData data, Vector2 offset, EntityID id)
        : base(data, offset, id)
    {
        flag = data.Attr("flag", "flag");
        depthValue = data.Int("depth", blendIn ? -10501 : -12999);
        OnDashCollide = OnDashCollideWithFlag;
    }

    private bool IsActive => SceneAs<Level>().Session.GetFlag(flag);

    public override void Awake(Scene scene)
    {
        base.Awake(scene);
        Depth = depthValue;
    }

    private DashCollisionResults OnDashCollideWithFlag(Player player, Vector2 direction)
    {
        if (!IsActive)
        {
            return DashCollisionResults.NormalCollision;
        }

        return OnDashed(player, direction);
    }
}
