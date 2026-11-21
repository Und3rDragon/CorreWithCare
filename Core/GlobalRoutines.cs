using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CorreWithCare.Core;

public class GlobalRoutines
{
    public static List<Coroutine> GlobalCoroutines = new();
    public static List<Coroutine> ToBeRemoved = new();

    [exa.Load]
    public static void Load()
    {
        On.Monocle.Engine.Update += GlobalUpdate;
    }
    [exa.Unload]
    public static void Unload()
    {
        On.Monocle.Engine.Update -= GlobalUpdate;
    }

    public static void GlobalUpdate(On.Monocle.Engine.orig_Update orig, Engine self, GameTime time)
    {
        orig(self, time);

        foreach(var r in GlobalCoroutines)
        {
            r.Update();
            if(r.Finished && r.RemoveOnComplete)
            {
                ToBeRemoved.Add(r);
            }
        }
        foreach(var r in ToBeRemoved)
        {
            GlobalCoroutines.Remove(r);
        }
        ToBeRemoved.Clear();
    }
}
