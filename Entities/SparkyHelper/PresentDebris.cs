namespace CorreWithCare.Entities.SparkyHelper;

/// <summary>
/// 礼物盒炸开时飞散的碎片：会弹跳、受梦境影响并逐渐淡出。
/// </summary>
[Pooled]
public class PresentDebris : Actor
{
    private Image image;

    private float lifeTimer;

    private float alpha;

    private Vector2 speed;

    private Collision collideH;

    private Collision collideV;

    private int rotateSign;

    private float fadeLerp;

    private bool playSound = true;

    private bool dreaming;

    private SineWave dreamSine;

    private bool hasHitGround;

    public PresentDebris() : base(Vector2.Zero)
    {
        Collider = new Hitbox(4f, 4f, -2f, -2f);
        Tag = Tags.Persistent;
        Depth = 2000;
        Add(image = new Image(null));
        collideH = new Collision(OnCollideH);
        collideV = new Collision(OnCollideV);
        Add(dreamSine = new SineWave(0.6f, 0f));
        dreamSine.Randomize();
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);
        dreaming = SceneAs<Level>().Session.Dreaming;
    }

    public PresentDebris Init(Vector2 pos, MTexture texture)
    {
        Position = pos;
        lifeTimer = Calc.Range(Calc.Random, 0.3f, 1.6f);
        alpha = 1f;
        hasHitGround = false;
        speed = 100f * Calc.AngleToVector(Calc.NextAngle(Calc.Random), 1f);
        fadeLerp = 0f;
        rotateSign = Calc.Choose<int>(Calc.Random, 1, -1);
        image.Texture = texture;
        image.CenterOrigin();
        image.Color = Color.White * alpha;
        image.Rotation = Calc.NextAngle(Calc.Random);
        image.Scale.X = Calc.Range(Calc.Random, 0.5f, 1f);
        image.Scale.Y = Calc.Range(Calc.Random, 0.5f, 1f);
        image.FlipX = Calc.Chance(Calc.Random, 0.5f);
        image.FlipY = Calc.Chance(Calc.Random, 0.5f);
        return this;
    }

    public PresentDebris BlastFrom(Vector2 from)
    {
        _ = Calc.Range(Calc.Random, 30, 40);
        speed = Calc.Rotate(speed, Calc.Range(Calc.Random, -0.2617994f, 0.2617994f));
        return this;
    }

    private void OnCollideH(CollisionData data)
    {
        speed.X *= -0.8f;
    }

    private void OnCollideV(CollisionData data)
    {
        if (speed.Y > 0f)
        {
            hasHitGround = true;
        }

        speed.Y *= -0.6f;
        if (speed.Y < 0f && speed.Y > -50f)
        {
            speed.Y = 0f;
        }

        if (speed.Y != 0f || !hasHitGround)
        {
            ImpactSfx(Math.Abs(speed.Y));
        }
    }

    private void ImpactSfx(float spd)
    {
        if (playSound)
        {
            Audio.Play("event:/game/general/debris_stone", Position, "debris_velocity", Calc.ClampedMap(spd, 0f, 150f, 0f, 1f));
        }
    }

    public override void Update()
    {
        base.Update();
        image.Rotation += Math.Abs(speed.X) * (float)rotateSign * Engine.DeltaTime;

        if (fadeLerp < 1f)
        {
            fadeLerp = Calc.Approach(fadeLerp, 1f, 2f * Engine.DeltaTime);
        }

        MoveH(speed.X * Engine.DeltaTime, collideH, null);
        MoveV(speed.Y * Engine.DeltaTime, collideV, null);

        if (dreaming)
        {
            speed.X = Calc.Approach(speed.X, 0f, 50f * Engine.DeltaTime);
            speed.Y = Calc.Approach(speed.Y, 6f * dreamSine.Value, 100f * Engine.DeltaTime);
        }
        else
        {
            bool onGround = OnGround(1);
            speed.X = Calc.Approach(speed.X, 0f, (onGround ? 50f : 20f) * Engine.DeltaTime);
            if (!onGround)
            {
                speed.Y = Calc.Approach(speed.Y, 100f, 400f * Engine.DeltaTime);
            }
        }

        if (lifeTimer > 0f)
        {
            lifeTimer -= Engine.DeltaTime;
        }
        else if (alpha > 0f)
        {
            alpha -= 4f * Engine.DeltaTime;
            if (alpha <= 0f)
            {
                RemoveSelf();
            }
        }

        image.Color = Color.Lerp(Color.White, Color.Gray, fadeLerp) * alpha;
    }
}
