using System.Collections;
using Celeste.Mod.Entities;
using CorreWithCare.Core;
using Microsoft.Xna.Framework;
using Monocle;

namespace CorreWithCare.Entities.BlocksOfFlag;

/// <summary>
/// 需要指定 flag 为 true 才能触发下落的落石方块；flag 为 false 时等同于普通固体方块。
/// </summary>
[TrackedAs(typeof(FallingBlock))]
[Tracked]
[CustomEntity("CorreWithCare/FallingBlockOfFlag")]
public class FallingBlockOfFlag : FallingBlock
{
    private readonly string flag;

    public FallingBlockOfFlag(EntityData data, Vector2 offset)
        : base(data, offset)
    {
        flag = data.Attr("flag", "flag");
        Depth = data.Int("depth", 0);
    }

    private bool IsActive => SceneAs<Level>().Session.GetFlag(flag);

    public override void Added(Scene scene)
    {
        base.Added(scene);

        foreach (Component component in this)
        {
            if (component is Coroutine)
            {
                component.RemoveSelf();
                Add(new Coroutine(FlagSequence()));
                break;
            }
        }
    }

    public override void OnStaticMoverTrigger(StaticMover sm)
    {
        if (IsActive)
        {
            base.OnStaticMoverTrigger(sm);
        }
    }

    private IEnumerator FlagSequence()
    {
        while (true)
        {
            if (!IsActive)
            {
                Triggered = false;
                yield return null;
                continue;
            }

            if (!Triggered && !finalBoss && !PlayerFallCheck())
            {
                yield return null;
                continue;
            }

            yield return base.Sequence();
            yield break;
        }
    }
}
