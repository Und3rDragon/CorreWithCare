using Celeste.Mod.Entities;

namespace CorreWithCare.Entities.SparkyHelper;

/// <summary>
/// 区域型的补给点：玩家进入区域内即可拾取，增加爆炸次数。
/// </summary>
[Tracked(false)]
[CustomEntity("SparkyHelper/BulbRefillWall")]
public class BulbRefillWall : BulbRefill
{
    private Color borderColor;

    private float borderAlpha;

    private Color innerColor;

    private float innerAlpha;

    private int respawnHorizontalPointStep = 2;

    private int respawnVerticalPointStep = 2;

    private int respawnHorizontalPointNumber;

    private int respawnVerticalPointNumber;

    /// <summary>
    /// 由地图数据创建一个区域补给。
    /// </summary>
    public BulbRefillWall(EntityData data, Vector2 position) : base(data, position)
    {
        Collider = new Hitbox(data.Width, data.Height);

        respawnHorizontalPointNumber = (int)((Collider.Width - 2f) / respawnHorizontalPointStep);
        respawnVerticalPointNumber = (int)((Collider.Height - 2f) / respawnVerticalPointStep);

        Vector2 localCenter = Collider.Center;
        centerPosition = Position + localCenter;
        waveMoveOffset = new Vector2(Collider.CenterX, Collider.CenterY);

        sprite.Position = localCenter;
        flash.Position = localCenter;
        if (outline != null)
        {
            outline.Position = localCenter;
        }

        bloomPoint.Position = localCenter;
        vertexLight.Position = localCenter;

        borderColor = ParseColor(data.Attr("borderColor", ""), particleShatterColor1);
        borderAlpha = data.Float("borderAlpha", 0.2f);
        innerColor = ParseColor(data.Attr("innerColor", ""), particleRegenColor1);
        innerAlpha = data.Float("innerAlpha", 0.1f);
    }

    protected override void RenderAfter(float respawnTimer)
    {
        Color borderC = borderColor * borderAlpha;
        Color innerC = innerColor * innerAlpha;

        if (respawnTimer <= 0f)
        {
            Draw.Line(TopLeft, TopRight, borderC);
            Draw.Line(TopLeft + Vector2.One, BottomLeft + Vector2.UnitX, borderC);
            Draw.Line(TopRight + Vector2.UnitY, BottomRight, borderC);
            Draw.Line(BottomLeft + new Vector2(1f, -1f), BottomRight - Vector2.One, borderC);
            Draw.Rect(TopLeft.X, TopLeft.Y, Collider.Width, Collider.Height, innerC);
        }
        else
        {
            Draw.Point(TopLeft, borderC);
            Draw.Point(TopRight - Vector2.UnitX, borderC);
            Draw.Point(BottomRight - Vector2.One, borderC);
            Draw.Point(BottomLeft - Vector2.UnitY, borderC);

            for (int i = 1; i <= respawnHorizontalPointNumber; i++)
            {
                Draw.Point(TopLeft + Vector2.UnitX * (i * respawnHorizontalPointStep), borderC);
                Draw.Point(BottomLeft + Vector2.UnitX * (i * respawnHorizontalPointStep) - Vector2.UnitY, borderC);
            }

            for (int i = 1; i <= respawnVerticalPointNumber; i++)
            {
                Draw.Point(TopLeft + Vector2.UnitY * (i * respawnVerticalPointStep), borderC);
                Draw.Point(TopRight + Vector2.UnitY * (i * respawnVerticalPointStep) - Vector2.UnitX, borderC);
            }
        }
    }
}
