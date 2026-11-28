using System;
using System.Collections;
using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;

namespace CorreWithCare.Entities;

/// <summary>
/// 节点碎裂平台：玩家踩上后倒计时碎裂，消失期间沿节点移到下一处并重新出现，附着的物件随平台一起消失与出现。
/// 节点为空时行为等同于原版碎裂平台。
/// </summary>
[exa.Credits("JungleHelper for reference source codes")]
[CustomEntity("CorreWithCare/SampleCrumbleBlock")]
public class SampleCrumbleBlock : CrumblePlatform
{
    // 配置
    private readonly vec2[] nodePositions;
    private readonly float betweenWaitTime;
    private readonly float betweenMoveTime;
    private readonly float respawnDelay;
    private readonly float minCrumbleDurationOnTop;
    private readonly float maxCrumbleDurationOnTop;
    private readonly float crumbleDurationOnSide;
    private readonly bool oneUse;
    private readonly float lightBlockingOpacity;

    // 运行时状态
    private int nodeIndex;

    public SampleCrumbleBlock(EntityData data, Vector2 offset)
        : base(data, offset)
    {
        OverrideTexture = data.Attr("texture", null);

        nodePositions = data.NodesWithPosition(offset);
        betweenWaitTime = data.Float("betweenWaitTime", 1f);
        betweenMoveTime = data.Float("betweenMoveTime", 1f);
        respawnDelay = data.Float("respawnDelay", 2f);
        minCrumbleDurationOnTop = data.Float("minCrumbleDurationOnTop", 0.2f);
        maxCrumbleDurationOnTop = data.Float("maxCrumbleDurationOnTop", 0.6f);
        crumbleDurationOnSide = data.Float("crumbleDurationOnSide", 1f);
        oneUse = data.Bool("oneUse");
        lightBlockingOpacity = data.Float("lightBlockingOpacity", 0.2f);
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);

        // 用带节点移动的流程替换原版流程
        foreach (Component component in this)
        {
            if (component is Coroutine coroutine && coroutine != outlineFader && !falls.Contains(coroutine))
            {
                coroutine.RemoveSelf();
                Add(new Coroutine(CrumbleSequence()));
                break;
            }
        }

        if (oneUse)
        {
            outlineFader.RemoveSelf();
        }

        occluder.Alpha = lightBlockingOpacity;
    }

    private IEnumerator CrumbleSequence()
    {
        while (true)
        {
            bool onTop = GetPlayerOnTop() != null;

            if (!onTop && GetPlayerClimbing() == null)
            {
                yield return null;
                continue;
            }

            Input.Rumble(RumbleStrength.Medium, RumbleLength.Medium);
            Audio.Play("event:/game/general/platform_disintegrate", Center);

            shaker.ShakeFor(onTop ? maxCrumbleDurationOnTop : crumbleDurationOnSide, false);
            EmitCrumbleParticles();

            float targetTime = onTop ? minCrumbleDurationOnTop : maxCrumbleDurationOnTop;
            for (float time = 0f; time < targetTime; time += 0.2f)
            {
                yield return Math.Min(0.2f, targetTime - time);
                EmitCrumbleParticles();
            }

            float timer = onTop
                ? maxCrumbleDurationOnTop - minCrumbleDurationOnTop
                : crumbleDurationOnSide - maxCrumbleDurationOnTop;

            if (onTop)
            {
                while (timer > 0f && GetPlayerOnTop() != null)
                {
                    yield return null;
                    timer -= Engine.DeltaTime;
                }
            }
            else
            {
                while (timer > 0f)
                {
                    yield return null;
                    timer -= Engine.DeltaTime;
                }
            }

            // 碎裂
            outlineFader.Replace(OutlineFade(1f));
            occluder.Visible = false;
            Collidable = false;
            DisableStaticMovers();

            float delay = 0.05f;
            for (int m = 0; m < 4; m++)
            {
                for (int i = 0; i < images.Count; i++)
                {
                    if (i % 4 - m == 0)
                    {
                        falls[i].Replace(TileOut(images[fallOrder[i]], delay * m));
                    }
                }
            }

            if (oneUse)
            {
                yield return 1f;
                RemoveSelf();
                yield break;
            }

            // 消失期间：边框闪烁 → 等待 → 移到下一个节点 → 补足剩余时间
            outlineFader.Replace(BlinkOutline());

            for (float time = 0f; time < betweenWaitTime; time += Engine.DeltaTime)
            {
                yield return null;
            }

            yield return MoveToNextNode();

            float remaining = respawnDelay - betweenWaitTime - betweenMoveTime;
            for (float time = 0f; time < remaining; time += Engine.DeltaTime)
            {
                yield return null;
            }

            while (CollideCheck<Actor>() || CollideCheck<Solid>())
            {
                yield return null;
            }

            // 重生
            outlineFader.Replace(OutlineFade(0f));
            occluder.Visible = true;
            Collidable = true;
            EnableStaticMovers();

            for (int m = 0; m < 4; m++)
            {
                for (int i = 0; i < images.Count; i++)
                {
                    if (i % 4 - m == 0)
                    {
                        falls[i].Replace(TileIn(i, images[fallOrder[i]], 0.05f * m));
                    }
                }
            }
        }
    }

    private IEnumerator MoveToNextNode()
    {
        if (nodePositions.Length <= 1)
        {
            yield break;
        }

        nodeIndex = (nodeIndex + 1) % nodePositions.Length;

        vec2 start = Position;
        vec2 target = nodePositions[nodeIndex];

        if (betweenMoveTime <= 0f)
        {
            MoveWithStaticMovers(target - Position);
            yield break;
        }

        for (float time = 0f; time < betweenMoveTime; time += Engine.DeltaTime)
        {
            vec2 next = vec2.Lerp(start, target, Ease.CubeOut(time / betweenMoveTime));
            MoveWithStaticMovers(next - Position);
            yield return null;
        }

        MoveWithStaticMovers(target - Position);
    }

    private void MoveWithStaticMovers(vec2 amount)
    {
        Position += amount;
        MoveStaticMovers(amount);
    }

    private IEnumerator BlinkOutline()
    {
        float time = 0f;
        while (true)
        {
            time += Engine.DeltaTime;
            float alpha = 0.2f + Ease.SineInOut(Calc.YoYo(time % 1f)) * 0.8f;
            Color color = Color.Lerp(Color.Black, Color.White, alpha);

            foreach (Image image in outline)
            {
                image.Color = color;
            }

            yield return null;
        }
    }

    private void EmitCrumbleParticles()
    {
        foreach (Image image in images)
        {
            SceneAs<Level>().Particles.Emit(P_Crumble, 2, Position + image.Position + new vec2(0f, 2f), vec2.One * 3f);
        }
    }
}
