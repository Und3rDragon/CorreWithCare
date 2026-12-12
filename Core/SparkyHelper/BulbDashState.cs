using CorreWithCare.Components;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CorreWithCare.Core.SparkyHelper;

[exa.Credits("ricky06 for original codes")]
public class BulbDashState
{
    [exa.Load]
    public static void Load()
    {
        On.Celeste.Player.ctor += PlayerCtor;
    }
    [exa.Unload]
    public static void Unload()
    {
        On.Celeste.Player.ctor -= PlayerCtor;
    }

    public static bool BulbHeld
    {
        get
        {
            CWCSettings settings = CWCModule.Instance == null ? null : CWCModule.Instance._Settings as CWCSettings;
            return settings != null && settings.ExplosionSetting.BulbAction != null && settings.ExplosionSetting.BulbAction.Check;
        }
    }

    private static void PlayerCtor(On.Celeste.Player.orig_ctor orig, Player self, Vector2 position, PlayerSpriteMode spriteMode)
    {
        orig(self, position, spriteMode);

        BulbExplosion.ExplosionState = self.StateMachine.AddState(
            "BulbExplosion",
            BulbExplosion.LaunchUpdate,
            null,
            BulbExplosion.LaunchBegin,
            null);

        self.Add(new BulbExplosionComponent());
        GlobalRoutines.GlobalCoroutines.Add(new(TryAddBulbAura()));
    }

    public static System.Collections.IEnumerator TryAddBulbAura()
    {
        while(Engine.Scene is not Level)
        {
            yield return null;
        }

        (Engine.Scene as Level).Add(new BulbAura());
    }
}
