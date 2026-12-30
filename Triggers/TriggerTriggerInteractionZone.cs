using Celeste.Mod.Entities;
using CorreWithCare.Core;

namespace CorreWithCare.Triggers;

[CustomEntity("CorreWithCare/TriggerTriggerInteractionZone")]
public class TriggerTriggerInteractionZone : BaseTrigger
{
    public TriggerTriggerInteractionZone(EntityData data, vec2 offset) : base(data, offset)
    {
        IndicatorX = data.Float("indicatorX", 0f);
        IndicatorY = data.Float("indicatorY", 0f);
        Delay = data.Float("delay", 0f);

        Add(talker = new TalkComponent(new Rectangle(0, 0, (int)Width, (int)Height), new Vector2(IndicatorX, IndicatorY), OnTalk)
        {
            PlayerMustBeFacing = false
        });
    }

    public float IndicatorX;
    public float IndicatorY;
    public float Delay;

    public TalkComponent talker;

    private List<Trigger> triggers;

    public override void Awake(Scene scene)
    {
        base.Awake(scene);

        triggers = new List<Trigger>();

        foreach (vec2 node in Nodes)
        {
            var lastCollideable = new Dictionary<Trigger, bool>();
            foreach (Trigger trig in scene.Tracker.GetEntities<Trigger>())
            {
                lastCollideable.Add(trig, trig.Collidable);
                trig.Collidable = true;
            }

            var trigger = scene.CollideFirst<Trigger>(node);

            foreach (Trigger trig in scene.Tracker.GetEntities<Trigger>())
            {
                trig.Collidable = lastCollideable[trig];
            }

            if (trigger == null)
            {
                trigger = scene.Tracker.GetNearestEntity<Trigger>(node);
            }

            if (trigger != this && trigger != null)
            {
                triggers.Add(trigger);
                trigger.Collidable = false;
            }
        }
    }

    private void OnTalk(Player player)
    {
        if (Delay > 0f)
        {
            Add(Alarm.Create(Alarm.AlarmMode.Oneshot, () => ActivateTriggers(player), Delay, true));
        }
        else
        {
            ActivateTriggers(player);
        }
    }

    private void ActivateTriggers(Player player)
    {
        triggers.RemoveAll((trigger) => trigger.Scene == null);

        foreach (Trigger trigger in triggers)
        {
            if (trigger.PlayerIsInside)
            {
                trigger.OnLeave(player);
            }
            trigger.OnEnter(player);
        }
    }
}
