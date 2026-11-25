using Celeste.Mod.Entities;
using CorreWithCare.Core;
using CorreWithCare.Utils;
using MonoMod.Utils;

namespace CorreWithCare.Entities;

[CustomEntity("CorreWithCare/EntityPinnerExtended")]
public class EntityPinnerExtended : BaseEntity
{
    /// <summary>
    /// 未给定节点时使用的检测区半径。
    /// </summary>
    private const float DefaultRadius = 8f;

    /// <summary>
    /// 动画状态。
    /// </summary>
    private enum Mode
    {
        Idle,
        Appear,
        Flash,
        Disappear
    }

    private readonly HashSet<string> types;
    private readonly int attractSpeed;
    private readonly bool naiveMove;
    private readonly int adjustX;
    private readonly int adjustY;
    private readonly string spriteXMLID;
    private readonly Sprite sprite;

    private readonly string entityCounterName;
    private readonly string roomCounterName;
    private readonly int entityID;
    private readonly int limits;

    /// <summary>
    /// 本帧吸附的实体统计：完整类名 → 数量。
    /// </summary>
    private readonly Dictionary<string, int> counts = new();
    private readonly Dictionary<string, int> lastCounts = new();
    private readonly Dictionary<string, int> roomCounts = new();
    private readonly Dictionary<string, int> lastRoomCounts = new();

    /// <summary>
    /// 本帧与上一帧被吸住的实体，用来在达到上限时保持已吸住的、拒绝新的。
    /// </summary>
    private readonly List<Entity> attached = new();
    private readonly List<Entity> previousAttached = new();

    private Mode mode = Mode.Idle;

    public EntityPinnerExtended(EntityData data, vec2 offset)
        : base(data, offset)
    {
        Depth = data.Int("depth", -1);

        attractSpeed = data.Int("attractSpeed", 160);
        naiveMove = data.Bool("naiveMove", false);
        adjustX = data.Int("adjustX", 0);
        adjustY = data.Int("adjustY", 0);
        spriteXMLID = data.Attr("spriteXMLID", "corre_TheoSource");

        entityCounterName = data.Attr("entityCounterName", "");
        roomCounterName = data.Attr("roomCounterName", "");
        entityID = data.ID;
        limits = data.Int("limits", -1);

        types = ParseTypes(data.Attr("types", "TheoCrystal"));

        // Nodes[0] 为放置点本身，之后才是编辑器里添加的节点
        if (Nodes.Length >= 3)
        {
            vec2 cornerA = Nodes[1];
            vec2 cornerB = Nodes[2];

            vec2 start = new vec2(Math.Min(cornerA.X, cornerB.X), Math.Min(cornerA.Y, cornerB.Y)) - Position;
            vec2 size = new vec2(Math.Abs(cornerB.X - cornerA.X), Math.Abs(cornerB.Y - cornerA.Y));

            Collider = new Hitbox(size.X, size.Y, start.X, start.Y);
        }
        else if (Nodes.Length == 2)
        {
            Collider = new Circle((Nodes[1] - Nodes[0]).Length());
        }
        else
        {
            Collider = new Circle(DefaultRadius);
        }

        if (!string.IsNullOrEmpty(spriteXMLID))
        {
            sprite = GFX.SpriteBank.Create(spriteXMLID);
            sprite.OnFinish = OnAnimationFinish;

            Add(sprite);
            sprite.Play("idle");
        }
    }

    public override void Update()
    {
        base.Update();

        bool attached = PinTargets();

        UpdateCounters();
        UpdateRoomCounters();

        if (sprite == null)
            return;

        if (attached)
        {
            if (mode == Mode.Idle)
            {
                mode = Mode.Appear;
                sprite.Play("appear");
            }
        }
        else if (mode == Mode.Appear || mode == Mode.Flash)
        {
            mode = Mode.Disappear;
            sprite.Play("disappear");
        }
    }

    /// <summary>
    /// 处理吸附并按实体类型统计数量，返回本帧是否有目标被吸住。
    /// </summary>
    private bool PinTargets()
    {
        counts.Clear();

        previousAttached.Clear();
        previousAttached.AddRange(attached);
        attached.Clear();

        foreach (Entity entity in Scene.Entities)
        {
            if (entity == this)
                continue;
            if (!types.Contains(entity.GetType().Name))
                continue;
            if (!entity.CollideCheck(this))
                continue;

            PinnedEntityHandler handler = GetHandler(entity);
            if (handler == null)
                continue;

            // 达到上限后不再纳入新目标，已经吸住的继续保留
            if (limits > 0 && attached.Count >= limits && !previousAttached.Contains(entity))
                continue;

            vec2 target = Calc.Approach(handler.Position, Position + Collider.Center + new vec2(adjustX, adjustY), attractSpeed * Engine.DeltaTime);
            handler.Position = target;
            handler.PinnedAction(new DynamicData(entity));

            attached.Add(entity);

            string typeName = entity.GetType().FullName;
            counts[typeName] = counts.TryGetValue(typeName, out int count) ? count + 1 : 1;
        }

        return counts.Count > 0;
    }

    /// <summary>
    /// 按实体写入本实体的吸附计数。
    /// </summary>
    private void UpdateCounters()
    {
        if (!entityCounterName.HasValidContent())
            return;

        ApplyCounters($"Corre_Pinner_{entityCounterName}_{entityID}", counts, lastCounts);
    }

    /// <summary>
    /// 汇总房间内同名吸附器的吸附数量并写入计数。
    /// </summary>
    private void UpdateRoomCounters()
    {
        if (!roomCounterName.HasValidContent())
            return;

        roomCounts.Clear();

        foreach (Entity entity in Scene.Entities)
        {
            if (entity is not EntityPinnerExtended pinner || pinner.roomCounterName != roomCounterName)
                continue;

            foreach (KeyValuePair<string, int> pair in pinner.counts)
            {
                roomCounts[pair.Key] = roomCounts.TryGetValue(pair.Key, out int count) ? count + pair.Value : pair.Value;
            }
        }

        ApplyCounters($"Corre_Pinner_{roomCounterName}", roomCounts, lastRoomCounts);
    }

    /// <summary>
    /// 按前缀写入总数与每类数量，并把上一帧有、这一帧没有的计数清零。
    /// </summary>
    private static void ApplyCounters(string prefix, Dictionary<string, int> current, Dictionary<string, int> last)
    {
        int total = 0;

        foreach (KeyValuePair<string, int> pair in current)
        {
            total += pair.Value;
            $"{prefix}_{NormalizeTypeName(pair.Key)}".SetCounter(pair.Value);
        }

        foreach (string typeName in last.Keys)
        {
            if (!current.ContainsKey(typeName))
                $"{prefix}_{NormalizeTypeName(typeName)}".SetCounter(0);
        }

        $"{prefix}_All".SetCounter(total);

        last.Clear();
        foreach (KeyValuePair<string, int> pair in current)
        {
            last[pair.Key] = pair.Value;
        }
    }

    /// <summary>
    /// 把完整类名转成计数名可用的形式，点号替换为下划线。
    /// </summary>
    private static string NormalizeTypeName(string typeName)
    {
        return typeName.Replace('.', '_');
    }

    /// <summary>
    /// 动画播放完毕后推进状态：出现完成进入常驻循环，收起完成回到待机。
    /// </summary>
    private void OnAnimationFinish(string animation)
    {
        if (mode == Mode.Appear && animation == "appear")
        {
            mode = Mode.Flash;
            sprite.Play("flash");
        }
        else if (mode == Mode.Disappear && animation == "disappear")
        {
            mode = Mode.Idle;
            sprite.Play("idle");
        }
    }

    /// <summary>
    /// 解析实体类型列表，只保留类名部分，允许填写完整名称。
    /// </summary>
    private static HashSet<string> ParseTypes(string value)
    {
        HashSet<string> result = new HashSet<string>();

        foreach (string name in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            int index = name.LastIndexOf('.');
            result.Add(index >= 0 ? name.Substring(index + 1) : name);
        }

        return result;
    }

    /// <summary>
    /// 按实体类型选取对应的吸附处理器。
    /// </summary>
    private PinnedEntityHandler GetHandler(Entity entity)
    {
        if (entity is Player player)
        {
            if (player.StateMachine.State == Player.StDash)
                return null;

            return new PlayerPinnedHandler(entity, naiveMove);
        }

        if (entity is Seeker)
            return new SeekerPinnedHandler(entity, naiveMove);

        if (entity.Get<Holdable>() != null)
        {
            if (entity.Get<Holdable>().Holder != null)
                return null;

            return new HoldablePinnedHandler(entity, naiveMove);
        }

        if (entity is Puffer)
            return new PufferPinnedHandler(entity, naiveMove);

        if (entity is FireBall)
            return new FireBallPinnedHandler(entity, naiveMove);

        if (entity is Bumper)
            return new BumperPinnedHandler(entity, naiveMove);

        return new DummyPinnedHandler(entity, naiveMove);
    }
}

/// <summary>
/// 吸附处理器基类：负责按实体的移动方式设置位置。
/// </summary>
public abstract class PinnedEntityHandler(Entity entity, bool naiveMove)
{
    protected Entity entity = entity;
    protected bool naiveMove = naiveMove;

    public abstract void PinnedAction(DynamicData dyn);

    public virtual Vector2 Position
    {
        get
        {
            if (entity.Collider != null)
                return entity.Position + entity.Collider.Center;

            return entity.Position;
        }
        set
        {
            Vector2 targetPos = entity.Collider != null ? value - entity.Collider.Center : value;

            if (!naiveMove && entity is Actor actor)
            {
                actor.MoveToX(targetPos.X);
                actor.MoveToY(targetPos.Y);
            }
            else if (!naiveMove && entity is Solid solid)
            {
                solid.MoveToX(targetPos.X);
                solid.MoveToY(targetPos.Y);
            }
            else
            {
                entity.Position = targetPos;
            }
        }
    }
}

/// <summary>
/// 通用处理器：只移动位置，不额外干预实体自身状态。
/// </summary>
public class DummyPinnedHandler(Entity entity, bool naiveMove) : PinnedEntityHandler(entity, naiveMove)
{
    public override void PinnedAction(DynamicData dyn)
    {
    }
}

/// <summary>
/// 玩家处理器：固定位置并清零速度。
/// </summary>
public class PlayerPinnedHandler(Entity entity, bool naiveMove) : PinnedEntityHandler(entity, naiveMove)
{
    public override void PinnedAction(DynamicData dyn)
    {
        dyn.Set("Speed", Vector2.Zero);
    }
}

/// <summary>
/// 可抓取物处理器：固定位置并清零速度。
/// </summary>
public class HoldablePinnedHandler(Entity entity, bool naiveMove) : PinnedEntityHandler(entity, naiveMove)
{
    public override void PinnedAction(DynamicData dyn)
    {
        dyn.Set("Speed", Vector2.Zero);
    }
}

/// <summary>
/// 搜寻者处理器：固定位置并清零速度。
/// </summary>
public class SeekerPinnedHandler(Entity entity, bool naiveMove) : PinnedEntityHandler(entity, naiveMove)
{
    public override void PinnedAction(DynamicData dyn)
    {
        dyn.Set("Speed", Vector2.Zero);
    }
}

/// <summary>
/// 河豚处理器：移动锚点而非位置。
/// </summary>
public class PufferPinnedHandler(Entity entity, bool naiveMove) : PinnedEntityHandler(entity, naiveMove)
{
    private Puffer Puffer => (Puffer)entity;

    public override Vector2 Position
    {
        get => naiveMove ? Puffer.Position : Puffer.anchorPosition;
        set
        {
            if (naiveMove)
            {
                Puffer.Position = value;
                Puffer.lastSpeedPosition = value;
            }
            else
            {
                Puffer.anchorPosition = value;
                Puffer.lastSpeedPosition = Puffer.Position - Vector2.UnitY;
            }
        }
    }

    public override void PinnedAction(DynamicData dyn)
    {
        dyn.Set("hitSpeed", Vector2.Zero);
    }
}

/// <summary>
/// 火球处理器：清除轨迹并停下。
/// </summary>
public class FireBallPinnedHandler(Entity entity, bool naiveMove) : PinnedEntityHandler(entity, naiveMove)
{
    public override void PinnedAction(DynamicData dyn)
    {
        FireBall fireBall = (FireBall)entity;

        dyn.Set("speed", 0f);
        fireBall.nodes = [entity.Position];
        fireBall.index = 0;
        fireBall.percent = -1;
    }
}

/// <summary>
/// 弹球处理器：移动锚点并移除移动补间。
/// </summary>
public class BumperPinnedHandler(Entity entity, bool naiveMove) : PinnedEntityHandler(entity, naiveMove)
{
    private Bumper Bumper => (Bumper)entity;

    public override Vector2 Position
    {
        get => Bumper.anchor;
        set => Bumper.anchor = value;
    }

    public override void PinnedAction(DynamicData dyn)
    {
        Bumper.Get<Tween>()?.RemoveSelf();
    }
}
