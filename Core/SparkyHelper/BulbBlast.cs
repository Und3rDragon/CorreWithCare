namespace CorreWithCare.Core.SparkyHelper;

/// <summary>
/// 爆炸的视觉表现：一圈向外扩散的电光冲击波，持续 0.4 秒后自动移除。
/// </summary>
[exa.Credits("ricky06 for original codes")]
public class BulbBlast : Entity
{
    private const float LifeTime = 0.4f;

    private static readonly Color CoreColor = Calc.HexToColor("fff454");

    private static readonly Color EdgeColor = Calc.HexToColor("fffef2");

    private float timer;

    public BulbBlast(Vector2 position) : base(position)
    {
        Depth = -12000;
    }

    public static void SpawnExplosion(Vector2 position)
    {
        Engine.Scene?.Add(new BulbBlast(position));
    }

    public override void Update()
    {
        base.Update();

        timer += Engine.DeltaTime;
        if (timer >= LifeTime)
        {
            RemoveSelf();
        }
    }

    public override void Render()
    {
        float progress = Calc.Clamp(timer / LifeTime, 0f, 1f);
        float alpha = 1f - progress;
        float radius = 8f + 40f * progress;

        for (int i = 0; i < 3; i++)
        {
            Draw.Circle(Position, radius * (1f - i * 0.18f), CoreColor * (alpha * (0.9f - i * 0.25f)), 2f, 32);
        }

        for (int i = 0; i < 8; i++)
        {
            float angle = i * MathHelper.TwoPi / 8f + timer * 6f;
            Vector2 inner = Position + Calc.AngleToVector(angle, radius * 0.5f);
            Vector2 middle = Position + Calc.AngleToVector(angle + 0.25f, radius * 0.8f);
            Vector2 outer = Position + Calc.AngleToVector(angle - 0.15f, radius);

            Draw.Line(inner, middle, EdgeColor * alpha);
            Draw.Line(middle, outer, EdgeColor * alpha);
        }
    }
}
