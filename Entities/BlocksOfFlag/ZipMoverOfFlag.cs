using System.Collections;
using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;

namespace CorreWithCare.Entities.BlocksOfFlag;

/// <summary>
/// 需要指定 flag 为 true 才能通过触摸或踩踏激活的拉链移动方块。
/// </summary>
[CustomEntity("CorreWithCare/ZipMoverOfFlag")]
public class ZipMoverOfFlag : ZipMover
{
    private readonly string flag;

    public ZipMoverOfFlag(EntityData data, Vector2 offset)
        : base(data, offset)
    {
        flag = data.Attr("flag", "flag");
        Depth = data.Int("depth", -9999);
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

    private IEnumerator FlagSequence()
    {
        Vector2 startPosition = Position;
        while (true)
        {
            if (!IsActive || !HasPlayerRider())
            {
                yield return null;
                continue;
            }

            sfx.Play((theme == Themes.Normal) ? "event:/game/01_forsaken_city/zip_mover" : "event:/new_content/game/10_farewell/zip_mover");
            Input.Rumble(RumbleStrength.Medium, RumbleLength.Short);
            StartShaking(0.1f);
            yield return 0.1f;
            streetlight.SetAnimationFrame(3);
            StopPlayerRunIntoAnimation = false;
            float at = 0f;
            while (at < 1f)
            {
                yield return null;
                at = Calc.Approach(at, 1f, 2f * Engine.DeltaTime);
                percent = Ease.SineIn(at);
                Vector2 position = Vector2.Lerp(startPosition, target, percent);
                ScrapeParticlesCheck(position);
                if (Scene.OnInterval(0.1f))
                {
                    pathRenderer.CreateSparks();
                }

                MoveTo(position);
            }

            StartShaking(0.2f);
            Input.Rumble(RumbleStrength.Strong, RumbleLength.Medium);
            SceneAs<Level>().Shake();
            StopPlayerRunIntoAnimation = true;
            yield return 0.5f;
            StopPlayerRunIntoAnimation = false;
            streetlight.SetAnimationFrame(2);
            at = 0f;
            while (at < 1f)
            {
                yield return null;
                at = Calc.Approach(at, 1f, 0.5f * Engine.DeltaTime);
                percent = 1f - Ease.SineIn(at);
                Vector2 position = Vector2.Lerp(target, startPosition, Ease.SineIn(at));
                MoveTo(position);
            }

            StopPlayerRunIntoAnimation = true;
            StartShaking(0.2f);
            streetlight.SetAnimationFrame(1);
            yield return 0.5f;
        }
    }
}
