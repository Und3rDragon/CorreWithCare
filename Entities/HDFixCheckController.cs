using System.Collections;
using Celeste.Mod.Entities;
using CorreWithCare.Core;
using Microsoft.Xna.Framework.Graphics;
using static CorreWithCare.Core.ExtendedAttributes;

namespace CorreWithCare.Entities;

/// <summary>
/// 进入地图前检查高清图层修复（HDLayerFix）开关是否与 State 一致，不一致时在加载地图前弹出提示明信片，确认后返回地图。
/// </summary>
[CustomEntity("CorreWithCare/HDFixCheckController")]
public class HDFixCheckController : BaseEntity
{
    private const string EntityName = "CorreWithCare/HDFixCheckController";
    private readonly bool state;

    [Load]
    public static void Load()
    {
        On.Celeste.LevelEnter.Routine += LevelEnterRoutine;
    }

    [Unload]
    public static void Unload()
    {
        On.Celeste.LevelEnter.Routine -= LevelEnterRoutine;
    }

    public HDFixCheckController(EntityData data, vec2 offset)
        : base(data, offset)
    {
        state = data.Bool("State", true);
    }

    private static IEnumerator LevelEnterRoutine(On.Celeste.LevelEnter.orig_Routine orig, LevelEnter self)
    {
        if (TryGetMismatch(self.session, out bool requiredState))
            return PostcardRoutine(self, requiredState);

        return orig(self);
    }

    private static bool TryGetMismatch(Session? session, out bool requiredState)
    {
        requiredState = true;
        MapData? mapData = session?.MapData;
        if (mapData?.Levels == null)
            return false;

        foreach (LevelData level in mapData.Levels)
        {
            if (level.Entities == null)
                continue;

            foreach (EntityData entity in level.Entities)
            {
                if (entity.Name != EntityName)
                    continue;

                requiredState = entity.Bool("State", true);
                if (CWCModule.Settings.Fixes.HDLayerFix != requiredState)
                    return true;
            }
        }

        return false;
    }

    private static IEnumerator PostcardRoutine(LevelEnter enter, bool requiredState)
    {
        Postcard postcard = new Postcard(Dialog.Get(requiredState
            ? "postcard_CWC_HDFixCheck_enabled"
            : "postcard_CWC_HDFixCheck_disabled"));
        enter.postcard = postcard;
        enter.Add(postcard);
        yield return postcard.DisplayRoutine();

        Session session = new Session(enter.session.Area, null, null);
        enter.session = session;
        SaveData.Instance.CurrentSession_Safe = session;
        SaveData.Instance.LastArea_Safe = session.Area;
        Engine.Scene = new OverworldLoader(Overworld.StartMode.AreaQuit, null);
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);

        if (scene is Level level)
            Add(new Coroutine(CheckRoutine(level)));
    }

    private IEnumerator CheckRoutine(Level level)
    {
        while (level.Transitioning || level.Wipe != null)
            yield return null;
        yield return null;

        if (CWCModule.Settings.Fixes.HDLayerFix == state)
            yield break;

        Player? player = level.Tracker.GetEntity<Player>();
        if (player != null)
            player.StateMachine.State = Player.StDummy;

        level.PauseLock = true;

        Postcard postcard = new Postcard(Dialog.Get(state
            ? "postcard_CWC_HDFixCheck_enabled"
            : "postcard_CWC_HDFixCheck_disabled"));
        level.Add(postcard);
        GraphicsDevice device = Engine.Graphics.GraphicsDevice;
        var previousTargets = device.GetRenderTargets();
        Viewport previousViewport = device.Viewport;
        postcard.BeforeRender();
        if (previousTargets.Length == 0)
            device.SetRenderTarget(null);
        else
            device.SetRenderTargets(previousTargets);
        device.Viewport = previousViewport;
        yield return postcard.DisplayRoutine();

        ExitToMap(level);
    }

    private static void ExitToMap(Level level)
    {
        level.Paused = true;
        Engine.TimeRate = 1f;
        level.Session.InArea = false;
        Audio.SetMusic(null);
        Audio.BusStopAll("bus:/gameplay_sfx", immediate: true);

        level.DoScreenWipe(false, () =>
        {
            Engine.Scene = new LevelExit(LevelExit.Mode.GiveUp, level.Session, level.HiresSnow);
        }, hiresSnow: true);

        foreach (LevelEndingHook component in level.Tracker.GetComponents<LevelEndingHook>())
            component.OnEnd?.Invoke();
    }
}
