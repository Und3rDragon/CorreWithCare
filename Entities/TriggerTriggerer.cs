using Celeste.Mod.Entities;
using CorreWithCare.Core;
using CorreWithCare.Utils;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YamlDotNet.Core.Tokens;

namespace CorreWithCare.Entities;

[Tracked]
[CustomEntity("CorreWithCare/TriggerTriggerer")]
public class TriggerTriggerer : BaseEntity
{
    public TriggerTriggerer(EntityData data, vec2 offset) : base(data, offset)
    {
        Tag = Tags.TransitionUpdate;

        Argument = data.Attr("argument");
        TriggerCondition = data.Int("triggerCondition", 0);
        TriggerMode = data.Int("triggerMode", 0);

        switch (TriggerCondition)
        {
            case TriggerConditions.Counter:
                Add(activator = new CounterActivator(Argument));
                break;
            case TriggerConditions.Slider:
                Add(activator = new SliderActivator(Argument));
                break;
            case TriggerConditions.Expression:
                Add(activator = new CorreExpressionActivator(Argument));
                break;
            default:
                Add(activator = new FlagActivator(Argument));
                break;
        }
    }
    public string Argument;
    public int TriggerCondition = 0;
    public class TriggerConditions
    {
        public const int Flags = 0;
        public const int Counter = 1;
        public const int Slider = 2;
        public const int Expression = 3;
    }
    public Activator activator;
    public int TriggerMode;
    public class TriggerModes
    {
        public const int Consistent = 0;
        public const int EachMatch = 1;
        public const int Once = 2;
    }

    private bool state0 = false;
    public override void Update()
    {
        base.Update();

        Player player = SceneAs<Level>().Tracker.GetEntity<Player>();

        if(player?.Scene == null) { return; }

        if (activator.state)
        {
            if (TriggerMode == TriggerModes.Once)
            {
                TriggerTriggers(player);

                RemoveSelf();
            }

            if ((state0 != activator.state && TriggerMode == TriggerModes.EachMatch)
                || TriggerMode == TriggerModes.Consistent)
            {
                TriggerTriggers(player);
            }
        }

        state0 = activator.state;
    }

    public void TriggerTriggers(Player player)
    {
        List<Entity> triggers = SceneAs<Level>().Tracker.GetEntities<Trigger>();

        foreach(Trigger t in triggers)
        {
            vec2 p1 = t.TopLeft, p2 = t.BottomRight;
            if(Position.X >= p1.X && Position.X <= p2.X && Position.Y >= p1.Y && Position.Y <= p2.Y)
            {
                t.OnEnter(player);
            }
        }
    }

    public abstract class Activator : BaseComponent
    {
        public Activator(string argument)
        {
            arg = argument;
        }
        public string arg;

        public bool state = false;
    }

    public class FlagActivator : Activator
    {
        public FlagActivator(string arg) : base(arg) { }

        public override void Added(Entity entity)
        {
            base.Added(entity);

            flags = arg.Split(',', StringSplitOptions.TrimEntries).ToList();
        }
        private List<string> flags;

        public override void Update()
        {
            base.Update();

            state = flags.All(f =>
                f.StartsWith('!') ?
                  !f.TrimStart('!').GetFlag() :
                  f.GetFlag());
        }
    }

    public class CounterActivator : Activator
    {
        public CounterActivator(string argument) : base(argument)
        {
        }

        public List<string> Match = new()
        {
            ">=", "<=", "==", "!=", ">", "<",
        };

        public override void Update()
        {
            base.Update();

            int n = 0;
            for(n = 0; n < Match.Count; n++)
            {
                if (arg.Contains(Match[n]))
                {
                    break;
                }
            }

            if(n >= Match.Count) 
            { 
                state = false; 
                return; 
            }

            var s = arg.Split(Match[n], StringSplitOptions.TrimEntries);
            if(s.Length < 2)
            {
                state = false;
                return;
            }

            var counter = s[0].GetCounter(); var value = s[1];
            if(int.TryParse(value, out var i))
            {
                switch (n)
                {
                    case 0:
                        state = counter >= i;
                        break;
                    case 1:
                        state = counter <= i;
                        break;
                    case 3:
                        state = counter != i;
                        break;
                    case 4:
                        state = counter > i;
                        break;
                    case 5:
                        state = counter < i;
                        break;
                    default:
                        state = counter == i;
                        break;
                }
                return;
            }
            if (float.TryParse(value, out var f))
            {
                switch (n)
                {
                    case 0:
                        state = counter >= (int)f;
                        break;
                    case 1:
                        state = counter <= (int)f;
                        break;
                    case 3:
                        state = counter != (int)f;
                        break;
                    case 4:
                        state = counter > (int)f;
                        break;
                    case 5:
                        state = counter < (int)f;
                        break;
                    default:
                        state = counter == (int)f;
                        break;
                }
                return;
            }

            var value1 = value.GetCounter();

            switch (n)
            {
                case 0:
                    state = counter >= value1;
                    break;
                case 1:
                    state = counter <= value1;
                    break;
                case 3:
                    state = counter != value1;
                    break;
                case 4:
                    state = counter > value1;
                    break;
                case 5:
                    state = counter < value1;
                    break;
                default:
                    state = counter == value1;
                    break;
            }
        }
    }

    public class SliderActivator : Activator
    {
        public SliderActivator(string argument) : base(argument)
        {
        }

        public List<string> Match = new()
        {
            ">=", "<=", "==", "!=", ">", "<",
        };

        public override void Update()
        {
            base.Update();

            int n = 0;
            for (n = 0; n < Match.Count; n++)
            {
                if (arg.Contains(Match[n]))
                {
                    break;
                }
            }

            if (n >= Match.Count)
            {
                state = false;
                return;
            }

            var s = arg.Split(Match[n], StringSplitOptions.TrimEntries);
            if (s.Length < 2)
            {
                state = false;
                return;
            }

            var slider = s[0].GetSlider(); var value = s[1];
            if (int.TryParse(value, out var i))
            {
                switch (n)
                {
                    case 0:
                        state = slider >= i;
                        break;
                    case 1:
                        state = slider <= i;
                        break;
                    case 3:
                        state = slider != i;
                        break;
                    case 4:
                        state = slider > i;
                        break;
                    case 5:
                        state = slider < i;
                        break;
                    default:
                        state = Matching(slider, i);
                        break;
                }
                return;
            }
            if (float.TryParse(value, out var f))
            {
                switch (n)
                {
                    case 0:
                        state = slider >= f;
                        break;
                    case 1:
                        state = slider <= f;
                        break;
                    case 3:
                        state = slider != f;
                        break;
                    case 4:
                        state = slider > f;
                        break;
                    case 5:
                        state = slider < f;
                        break;
                    default:
                        state = Matching(slider, f);
                        break;
                }
                return;
            }

            var value1 = value.GetSlider();
            switch (n)
            {
                case 0:
                    state = slider >= value1;
                    break;
                case 1:
                    state = slider <= value1;
                    break;
                case 3:
                    state = slider != value1;
                    break;
                case 4:
                    state = slider > value1;
                    break;
                case 5:
                    state = slider < value1;
                    break;
                default:
                    state = Matching(slider, value1);
                    break;
            }
        }

        public bool Matching(float a, float b) => a - b <= 0.0001f && a - b >= -0.0001f;
    }

    public class CorreExpressionActivator : Activator
    {
        public CorreExpressionActivator(string argument) : base(argument)
        {
        }
        private CorreExpression exp;

        public override void Added(Entity entity)
        {
            base.Added(entity);

            exp = new(arg);
        }

        public override void Update()
        {
            base.Update();

            state = exp.GetBoolValue();
        }
    }
}
