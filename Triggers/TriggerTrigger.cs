using Celeste.Mod.Entities;
using CorreWithCare.Core;
using CorreWithCare.Entities;
using CorreWithCare.Utils;

namespace CorreWithCare.Triggers;

[CustomEntity("CorreWithCare/TriggerTrigger")]
public class TriggerTrigger : BaseTrigger
{
    public TriggerTrigger(EntityData data, vec2 offset) : base(data, offset)
    {
        Tag = Tags.TransitionUpdate;

        Argument = data.Attr("argument");
        TriggerCondition = data.Int("triggerCondition", 0);

        Delay = data.Float("delay", 0f);
        ActivateOnTransition = data.Bool("activateOnTransition", false);
        MatchPosition = data.Bool("matchPosition", true);
        OneUse = data.Bool("oneUse", false);
        OnlyOnEnter = data.Bool("onlyOnEnter", false);
        Randomize = data.Bool("randomize", false);

        switch (TriggerCondition)
        {
            case TriggerTriggerer.TriggerConditions.Counter:
                activator = new TriggerTriggerer.CounterActivator(Argument);
                break;
            case TriggerTriggerer.TriggerConditions.Slider:
                activator = new TriggerTriggerer.SliderActivator(Argument);
                break;
            default:
                activator = new TriggerTriggerer.FlagActivator(Argument);
                break;
        }

        activator.Added(this);

        Add(new TransitionListener
        {
            OnOut = (f) => DeactivateTriggers(Scene?.Tracker.GetEntity<Player>())
        });
    }

    public string Argument;
    public int TriggerCondition = 0;

    public float Delay;
    public bool ActivateOnTransition;
    public bool MatchPosition;
    public bool OneUse;
    public bool OnlyOnEnter;
    public bool Randomize;

    public TriggerTriggerer.Activator activator;

    public bool Activated;

    private List<Trigger> triggers;
    private bool activating;
    private bool deactivating;
    private Trigger chosenTrigger;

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

    public override void OnEnter(Player player)
    {
        base.OnEnter(player);

        if (!ActivateOnTransition)
        {
            TryActivate(player);

            if (Activated && OneUse)
            {
                TryRemove();
            }
        }
    }

    public override void OnLeave(Player player)
    {
        base.OnLeave(player);

        if (!ActivateOnTransition)
        {
            TryDeactivate(player, false);
        }
    }

    public override void OnStay(Player player)
    {
        base.OnStay(player);

        if (!ActivateOnTransition && !OnlyOnEnter)
        {
            TryActivate(player);
            TryDeactivate(player, true);
        }
    }

    public override void Update()
    {
        base.Update();

        Player player = Scene.Tracker.GetEntity<Player>();

        if (player == null) { return; }

        if (!OnlyOnEnter && ActivateOnTransition)
        {
            TryActivate(player);
            TryDeactivate(player, true);
        }

        if (Activated)
        {
            if (OneUse)
            {
                TryRemove();
            }
            else
            {
                UpdateTriggers(player);
            }
        }
    }

    public bool GetActivateCondition()
    {
        if (activator == null) { return false; }

        activator.Update();

        return activator.state;
    }

    public void TryActivate(Player player)
    {
        if (activating || (Activated && !deactivating)) { return; }

        if (GetActivateCondition())
        {
            if (Delay > 0f)
            {
                activating = true;
                Add(Alarm.Create(Alarm.AlarmMode.Oneshot, () =>
                {
                    activating = false;
                    ActivateTriggers(player);
                }, Delay, true));
            }
            else
            {
                ActivateTriggers(player);
            }
        }
    }

    public void TryDeactivate(Player player, bool inside)
    {
        if (deactivating || (!Activated && !activating)) { return; }

        if (!inside || !GetActivateCondition())
        {
            if (Delay > 0f)
            {
                deactivating = true;
                Add(Alarm.Create(Alarm.AlarmMode.Oneshot, () =>
                {
                    deactivating = false;
                    DeactivateTriggers(player);
                }, Delay, true));
            }
            else
            {
                DeactivateTriggers(player);
            }
        }
    }

    private void CleanTriggers()
    {
        triggers.RemoveAll((trigger) => trigger.Scene == null);

        if (chosenTrigger?.Scene == null)
        {
            chosenTrigger = null;
        }
    }

    private void ActivateTriggers(Player player)
    {
        DeactivateTriggers(player);
        CleanTriggers();

        Activated = true;

        if (!Randomize)
        {
            foreach (Trigger trigger in triggers)
            {
                if (trigger.PlayerIsInside)
                {
                    trigger.OnLeave(player);
                }
                trigger.OnEnter(player);
            }
        }
        else if (triggers.Count > 0)
        {
            chosenTrigger = triggers[RandomUtils.Random.Next(triggers.Count)];

            if (chosenTrigger.PlayerIsInside)
            {
                chosenTrigger.OnLeave(player);
            }
            chosenTrigger.OnEnter(player);
        }
    }

    private void DeactivateTriggers(Player player)
    {
        CleanTriggers();

        Activated = false;

        foreach (Trigger trigger in triggers)
        {
            if (trigger.PlayerIsInside)
            {
                trigger.OnLeave(player);
            }
        }

        chosenTrigger = null;
    }

    private void UpdateTriggers(Player player)
    {
        CleanTriggers();

        foreach (Trigger trigger in triggers)
        {
            if (MatchPosition)
            {
                if (!ActivateOnTransition)
                {
                    trigger.Position = Position;
                    trigger.Collider.Width = Width;
                    trigger.Collider.Height = Height;
                }
                else
                {
                    var level = SceneAs<Level>();
                    trigger.Position = new vec2(level.Bounds.X, level.Bounds.Y);
                    trigger.Collider.Width = level.Bounds.Width;
                    trigger.Collider.Height = level.Bounds.Height;
                }
            }

            if (!Randomize)
            {
                trigger.OnStay(player);
            }
        }

        chosenTrigger?.OnStay(player);
    }

    private void TryRemove()
    {
        RemoveSelf();
    }
}
