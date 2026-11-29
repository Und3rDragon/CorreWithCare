using Celeste.Mod.Entities;
using CorreWithCare.Core;
using CorreWithCare.Utils;
using MonoMod.Utils;

namespace CorreWithCare.Entities;

[exa.Credits("lucky_boy for LuckyHelper source codes")]
[CustomEntity("CorreWithCare/EntityPinnerExtended")]
public class EntityPinnerExtended : BaseEntity
{
    private const float DefaultRadius = 8f;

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

    private readonly Dictionary<string, int> counts = new();
    private readonly Dictionary<string, int> lastCounts = new();
    private readonly Dictionary<string, int> roomCounts = new();
    private readonly Dictionary<string, int> lastRoomCounts = new();

    private readonly List<Entity> attached = new();
    private readonly List<Entity> previousAttached = new();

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
            if (sprite.CurrentAnimationID == "idle")
                sprite.Play("appear");
        }
        else if (sprite.CurrentAnimationID == "appear" || sprite.CurrentAnimationID == "flash")
        {
            sprite.Play("disappear");
        }
    }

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

    private void UpdateCounters()
    {
        if (!entityCounterName.HasValidContent())
            return;

        ApplyCounters($"Corre_Pinner_{entityCounterName}_{entityID}", counts, lastCounts);
    }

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

    private static string NormalizeTypeName(string typeName)
    {
        return typeName.Replace('.', '_');
    }

    private void OnAnimationFinish(string animation)
    {
        if (animation == "appear")
            sprite.Play("flash");
        else if (animation == "disappear")
            sprite.Play("idle");
    }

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

public class DummyPinnedHandler(Entity entity, bool naiveMove) : PinnedEntityHandler(entity, naiveMove)
{
    public override void PinnedAction(DynamicData dyn)
    {
    }
}

public class PlayerPinnedHandler(Entity entity, bool naiveMove) : PinnedEntityHandler(entity, naiveMove)
{
    public override void PinnedAction(DynamicData dyn)
    {
        dyn.Set("Speed", Vector2.Zero);
    }
}

public class HoldablePinnedHandler(Entity entity, bool naiveMove) : PinnedEntityHandler(entity, naiveMove)
{
    public override void PinnedAction(DynamicData dyn)
    {
        dyn.Set("Speed", Vector2.Zero);
    }
}

public class SeekerPinnedHandler(Entity entity, bool naiveMove) : PinnedEntityHandler(entity, naiveMove)
{
    public override void PinnedAction(DynamicData dyn)
    {
        dyn.Set("Speed", Vector2.Zero);
    }
}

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
