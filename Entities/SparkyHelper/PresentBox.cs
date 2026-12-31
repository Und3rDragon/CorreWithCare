using Celeste.Mod.Entities;
using CorreWithCare.Core.SparkyHelper;

namespace CorreWithCare.Entities.SparkyHelper;

/// <summary>
/// 可被灯泡爆炸炸开的礼物盒：按类型给予补给或为灯泡充能。
/// </summary>
[Tracked(true)]
[CustomEntity("SparkyHelper/PresentBox")]
[exa.Credits("ricky06 for original codes")]
public class PresentBox : Solid
{
    public enum PresentTypes
    {
        SingleRefill,
        DoubleRefill,
        WattsonCharge
    }

    private const string DefaultTextureDirectory = "SparkyHelper/PresentBox/";

    private const string DefaultFlashSpriteTag = "SparkyHelper_PresentFlash";

    private readonly string textureDirectory;

    private readonly string flashSpriteTag;

    public int presentType;

    private PresentBow bow;

    private Sprite flash;

    private float flashTimer;

    private bool removeDebris;

    public PresentBox(EntityData data, Vector2 offset)
        : base(data.Position + offset, 32f, 32f, false)
    {
        Depth = data.Int("depth", -10000);
        presentType = data.Int("presentType", 0);
        removeDebris = data.Bool("removeDebris", false);
        textureDirectory = data.Attr("textureDirectory", DefaultTextureDirectory).Trim('/') + '/';
        flashSpriteTag = data.Attr("flashSpriteTag", DefaultFlashSpriteTag);

        Image box = new Image(GFX.Game[textureDirectory + GetBoxTextureName(presentType)]);
        box.CenterOrigin();
        box.Position += new Vector2(16f, 16f);
        Add(box);

        Add(flash = GFX.SpriteBank.Create(flashSpriteTag));
        flash.Position = new Vector2(16f, 16f);
        flash.Visible = false;
        flash.OnFinish = _ => flash.Visible = false;
        flashTimer = Calc.NextFloat(Calc.Random, 5f);
    }

    public override void Update()
    {
        base.Update();

        flashTimer -= Engine.DeltaTime;
        if (flashTimer <= 0f)
        {
            flashTimer += 10f + Calc.NextFloat(Calc.Random, 2f);
            flash.Visible = true;
            flash.Play("flash", true, false);
        }
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);
        scene.Add(bow = new PresentBow(Position + new Vector2(0f, -16f), textureDirectory));
    }

    public override void Removed(Scene scene)
    {
        bow?.RemoveSelf();
        bow = null;
        base.Removed(scene);
    }

    private static string GetBoxTextureName(int type)
    {
        return type switch
        {
            1 => "double_refill_present",
            2 => "wattson_refill_present",
            _ => "single_refill_present"
        };
    }

    private static Color[] GetConfettiColors(int type)
    {
        switch (type)
        {
            case 0:
                return new[]
                {
                    Calc.HexToColor("93bd40"),
                    Calc.HexToColor("208020"),
                    Calc.HexToColor("3aaa48")
                };
            case 1:
                return new[]
                {
                    Calc.HexToColor("ffb6f5"),
                    Calc.HexToColor("bd4094"),
                    Calc.HexToColor("821d61")
                };
            case 2:
                return new[]
                {
                    Calc.HexToColor("f0ee5c"),
                    Calc.HexToColor("ffffff"),
                    Calc.HexToColor("dabc5a")
                };
            default:
                return new[]
                {
                    Calc.HexToColor("f0ee5c"),
                    Calc.HexToColor("ffffff"),
                    Calc.HexToColor("dabc5a")
                };
        }
    }

    private MTexture GetDebrisTexture(int type)
    {
        string texture = textureDirectory;
        switch (type)
        {
            case 0:
                texture += "single_refill_debris";
                break;
            case 1:
                texture += "double_refill_debris";
                break;
            case 2:
                texture += "wattson_charge_debris";
                break;
        }
        return GFX.Game[texture];
    }

    public void Explode()
    {
        HandleExplodeAction();
        RenderExplosion();
        DestroyAllStaticMovers();
        RemoveSelf();
    }

    private void RenderExplosion()
    {
        Level level = SceneAs<Level>();
        if (level != null)
        {
            level.Add(new ConfettiRenderer(Center, GetConfettiColors(presentType)));
        }

        bow?.Explode();
        bow = null;

        if (!removeDebris)
        {
            for (int x = 0; (float)x < Width / 4f; x++)
            {
                for (int y = 0; (float)y < Height / 4f; y++)
                {
                    Scene.Add(Engine.Pooler.Create<PresentDebris>()
                        .Init(Position + new Vector2(x * 4 - 12f, y * 4 - 12f), GetDebrisTexture(presentType))
                        .BlastFrom(Center));
                }
            }
        }
    }

    private void DestroyAllStaticMovers()
    {
        foreach (StaticMover staticMover in staticMovers)
        {
            if (staticMover.Entity is Solid solid)
            {
                solid.DisableStaticMovers();
            }
        }
        DestroyStaticMovers();
    }

    private void HandleExplodeAction()
    {
        switch (presentType)
        {
            case 0:
            {
                Refill refill;
                Scene.Add(refill = new Refill(Center, false, true));
                refill.Collider = new Hitbox(24f, 24f, -12f, -12f);
                break;
            }
            case 1:
            {
                Refill refill;
                Scene.Add(refill = new Refill(Center, true, true));
                refill.Collider = new Hitbox(24f, 24f, -12f, -12f);
                break;
            }
            case 2:
            {
                Session session = SceneAs<Level>()?.Session;
                if (session != null && session.GetCounter(BulbExplosion.CounterName) <= 0)
                {
                    session.SetCounter(BulbExplosion.CounterName, 1);
                }
                break;
            }
        }
    }

    private class PresentBow : Entity
    {
        private const float WaveSpeed = 4f;

        private const float WaveAmplitude = 2f;

        private const int SliceSize = 1;

        private const float SliceSinIncrement = 0.2f;

        private readonly List<MTexture> slices = new List<MTexture>();

        private float sineTimer = Calc.NextFloat(Calc.Random);

        private bool flying;

        private Vector2 speed;

        private float rotationSpeed;

        private float rotation;

        private float alpha = 1f;

        private static readonly Vector2 Pivot = new Vector2(16f, 12f);

        public PresentBow(Vector2 position, string textureDirectory) : base(position)
        {
            Depth = 100;
            MTexture texture = GFX.Game[textureDirectory + "present_bow"];
            for (int i = 0; i < texture.Height; i++)
            {
                slices.Add(texture.GetSubtexture(0, i * SliceSize, texture.Width, SliceSize, null));
            }
        }

        public void Explode()
        {
            flying = true;
            speed = new Vector2(Calc.Range(Calc.Random, -30f, 30f), -140f);
            rotationSpeed = -1f + Calc.NextFloat(Calc.Random, 2f);
            rotationSpeed *= 3f;
        }

        public override void Update()
        {
            base.Update();
            sineTimer += Engine.DeltaTime;

            if (!flying)
            {
                return;
            }

            Position += speed * Engine.DeltaTime;
            Position.X += (float)Math.Sin(sineTimer * 3f) * 12f * Engine.DeltaTime;
            speed.X = Calc.Approach(speed.X, 0f, 40f * Engine.DeltaTime);
            speed.Y = Calc.Approach(speed.Y, 20f, 260f * Engine.DeltaTime);
            rotation += rotationSpeed * Engine.DeltaTime;

            if (speed.Y > 0f)
            {
                alpha = Calc.Approach(alpha, 0f, Engine.DeltaTime * 2f);
                if (alpha <= 0f)
                {
                    RemoveSelf();
                }
            }
        }

        public override void Render()
        {
            for (int i = 0; i < slices.Count; i++)
            {
                float num = 1f - (float)i / (float)slices.Count;
                float num2 = (float)Math.Sin(sineTimer * WaveSpeed + (float)i * SliceSinIncrement) * num * WaveAmplitude;
                slices[i].Draw(Position + Pivot + Calc.Rotate(new Vector2(num2, 0f), rotation),
                    Pivot - new Vector2(0f, (float)i), Color.White * alpha, 1f, rotation);
            }
        }
    }

    private class ConfettiRenderer : Entity
    {
        private struct Particle
        {
            public Vector2 Position;

            public Color Color;

            public Vector2 Speed;

            public float Timer;

            public float Percent;

            public float Duration;

            public float Alpha;

            public float Approach;
        }

        private readonly Color[] confettiColors;

        private readonly Particle[] particles = new Particle[30];

        public ConfettiRenderer(Vector2 position, Color[] colors) : base(position)
        {
            Depth = -10010;
            confettiColors = colors;

            for (int i = 0; i < particles.Length; i++)
            {
                particles[i].Position = Position + new Vector2(Calc.Range(Calc.Random, -3, 3), Calc.Range(Calc.Random, -3, 3));
                particles[i].Color = Calc.Choose(Calc.Random, confettiColors);
                particles[i].Timer = Calc.NextFloat(Calc.Random);
                particles[i].Duration = Calc.Range(Calc.Random, 2, 4);
                particles[i].Alpha = 1f;
                float angle = Calc.Range(Calc.Random, 0f, 6.2831855f);
                int speed = Calc.Range(Calc.Random, 80, 120);
                particles[i].Speed = Calc.AngleToVector(angle, speed);
            }
        }

        public override void Update()
        {
            for (int i = 0; i < particles.Length; i++)
            {
                particles[i].Position += particles[i].Speed * Engine.DeltaTime;
                particles[i].Speed.X = Calc.Approach(particles[i].Speed.X, 0f, 80f * Engine.DeltaTime);
                particles[i].Speed.Y = Calc.Approach(particles[i].Speed.Y, 20f, 100f * Engine.DeltaTime);
                particles[i].Timer += Engine.DeltaTime;
                particles[i].Percent += Engine.DeltaTime / particles[i].Duration;
                particles[i].Alpha = Calc.ClampedMap(particles[i].Percent, 0.9f, 1f, 1f, 0f);

                if (particles[i].Speed.Y > 0f)
                {
                    particles[i].Approach = Calc.Approach(particles[i].Approach, 5f, Engine.DeltaTime * 16f);
                }
            }
        }

        public override void Render()
        {
            for (int i = 0; i < particles.Length; i++)
            {
                Vector2 position = particles[i].Position;
                float angle;

                if (particles[i].Speed.Y < 0f)
                {
                    angle = Calc.Angle(particles[i].Speed);
                }
                else
                {
                    angle = (float)Math.Sin(particles[i].Timer * 4f) * 1f;
                    position += Calc.AngleToVector(1.5707964f + angle, particles[i].Approach);
                }

                GFX.Game["particles/confetti"].DrawCentered(position + Vector2.UnitY, Color.Black * (particles[i].Alpha * 0.5f), 1f, angle);
                GFX.Game["particles/confetti"].DrawCentered(position, particles[i].Color * particles[i].Alpha, 1f, angle);
            }
        }
    }
}
