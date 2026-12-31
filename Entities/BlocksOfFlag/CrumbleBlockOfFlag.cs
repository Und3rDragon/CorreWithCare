using System.Collections;
using System.Collections.Generic;
using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;

namespace CorreWithCare.Entities.BlocksOfFlag;

/// <summary>
/// 需要指定 flag 为 true 才能被踩踏或攀爬触发崩碎的崩碎平台。
/// </summary>
[CustomEntity("CorreWithCare/CrumbleBlockOfFlag")]
public class CrumbleBlockOfFlag : CrumblePlatform
{
    private readonly string flag;

    public CrumbleBlockOfFlag(EntityData data, Vector2 offset)
        : base(data, offset)
    {
        flag = data.Attr("flag", "flag");
        Depth = data.Int("depth", 0);
        OverrideTexture = data.Attr("texture", null);
    }

    private bool IsActive => SceneAs<Level>().Session.GetFlag(flag);

    public override void Added(Scene scene)
    {
        base.Added(scene);

        foreach (Component component in this)
        {
            if (component is Coroutine coroutine && coroutine != outlineFader && !falls.Contains(coroutine))
            {
                coroutine.RemoveSelf();
                Add(new Coroutine(FlagSequence()));
                break;
            }
        }
    }

    private IEnumerator FlagSequence()
    {
        while (true)
        {
            if (!IsActive)
            {
                yield return null;
                continue;
            }

            bool onTop = GetPlayerOnTop() != null;
            if (!onTop && GetPlayerClimbing() == null)
            {
                yield return null;
                continue;
            }

            Input.Rumble(RumbleStrength.Medium, RumbleLength.Medium);
            Audio.Play("event:/game/general/platform_disintegrate", Center);

            shaker.ShakeFor(onTop ? 0.6f : 1f, false);
            EmitCrumbleParticles();

            for (int i = 0; i < (onTop ? 1 : 3); i++)
            {
                yield return 0.2f;
                EmitCrumbleParticles();
            }

            float timer = 0.4f;
            if (onTop)
            {
                while (timer > 0f)
                {
                    if (GetPlayerOnTop() == null)
                    {
                        break;
                    }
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

            outlineFader.Replace(OutlineFade(1f));
            occluder.Visible = false;
            Collidable = false;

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

            yield return 2f;

            while (CollideCheck<Actor>() || CollideCheck<Solid>())
            {
                yield return null;
            }

            outlineFader.Replace(OutlineFade(0f));
            occluder.Visible = true;
            Collidable = true;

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

    private void EmitCrumbleParticles()
    {
        foreach (Image image in images)
        {
            SceneAs<Level>().Particles.Emit(P_Crumble, 2, Position + image.Position + new Vector2(0f, 2f), Vector2.One * 3f);
        }
    }
}
