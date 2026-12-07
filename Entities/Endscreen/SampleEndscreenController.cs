using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Celeste;
using Celeste.Mod.Entities;
using Celeste.Mod.Meta;
using CorreWithCare.Utils;
using Microsoft.Xna.Framework;
using Monocle;
using static CorreWithCare.Core.ExtendedAttributes;

namespace CorreWithCare.Entities.Endscreen;

[CustomEntity("CorreWithCare/SampleEndscreenController")]
[exa.Credits("Xaphan for XaphanHelper Custom Endscreen Controller codes")]
public class SampleEndscreenController : Entity
{
    private const float VanillaExitDelay = 3.3f;

    private static readonly List<SampleEndscreenData> screens = new();

    // 注：实体本身只是标记，配置在通关时从地图整体扫描。
    public SampleEndscreenController(EntityData data, Vector2 offset)
        : base(data.Position + offset)
    {
    }

    [exa.Credits("Xaphan's Custom Endscreen Controller codes")]
    [Load]
    public static void Load()
    {
        On.Celeste.Level.CompleteArea_bool_bool_bool += OnCompleteArea;
        On.Celeste.LevelExit.Begin += OnLevelExitBegin;
    }

    [Unload]
    public static void Unload()
    {
        On.Celeste.Level.CompleteArea_bool_bool_bool -= OnCompleteArea;
        On.Celeste.LevelExit.Begin -= OnLevelExitBegin;

        screens.Clear();
    }

    // 扫全图所有控制器实体并按 priority 排序
    // Check Xaphan Helper for reference
    private static void CollectControllers(Session session)
    {
        screens.Clear();

        AreaKey area = session.Area;
        MapData mapData = AreaData.Areas[area.ID].Mode[(int)area.Mode].MapData;

        if (mapData == null)
        {
            return;
        }

        foreach (LevelData level in mapData.Levels)
        {
            foreach (EntityData entity in level.Entities)
            {
                if (entity.Name == "CorreWithCare/SampleEndscreenController")
                {
                    screens.Add(SampleEndscreenData.FromEntityData(entity));
                }
            }
        }

        screens.Sort();
    }

    private static ScreenWipe OnCompleteArea(On.Celeste.Level.orig_CompleteArea_bool_bool_bool orig, Level self, bool spotlightWipe, bool skipScreenWipe, bool skipCompleteScreen)
    {
        CollectControllers(self.Session);

        if (screens.Count == 0)
        {
            return orig(self, spotlightWipe, skipScreenWipe, skipCompleteScreen);
        }

        self.RegisterAreaComplete();
        self.PauseLock = true;

        Action action = delegate
        {
            Engine.Scene = new LevelExit(LevelExit.Mode.Completed, self.Session);
        };

        if (!self.SkippingCutscene && !skipScreenWipe)
        {
            if (spotlightWipe)
            {
                Player player = self.Tracker.GetEntity<Player>();

                if (player != null)
                {
                    SpotlightWipe.FocusPoint = player.Position - self.Camera.Position - new Vector2(0f, 8f);
                }

                return new SpotlightWipe(self, false, action);
            }

            return new FadeWipe(self, false, action);
        }

        Audio.BusStopAll("bus:/gameplay_sfx", immediate: true);
        action();

        return null;
    }

    private static void OnLevelExitBegin(On.Celeste.LevelExit.orig_Begin orig, LevelExit self)
    {
        if (self.mode != LevelExit.Mode.Completed || screens.Count == 0)
        {
            orig(self);
            return;
        }

        Session session = self.session;
        SampleEndscreenData selected = null;

        foreach (SampleEndscreenData data in screens)
        {
            if (data.Matches(session))
            {
                selected = data;
                break;
            }
        }

        if (selected == null)
        {
            orig(self);
            return;
        }

        Atlas atlas;

        try
        {
            atlas = Atlas.FromAtlas(Path.Combine("Graphics", "Atlases", selected.GetAtlasPath()), Atlas.AtlasDataFormat.PackerNoAtlas);
        }
        catch (Exception exception)
        {
            Log.Error("结算画面图集加载失败：", selected.GetAtlasPath(), exception);
            orig(self);
            return;
        }

        MapMetaCompleteScreen meta = selected.BuildMeta();

        SaveLoadIcon.Show(self);

        HiresSnow snow = new HiresSnow
        {
            Direction = new Vector2(0f, 16f)
        };
        snow.Reset();

        self.completeLoaded = true;

        if (!string.IsNullOrEmpty(selected.Music))
        {
            Audio.SetMusic(selected.Music);
        }
        else
        {
            Audio.SetMusic(session.Area.Mode == AreaMode.Normal
                ? "event:/music/menu/complete_area"
                : "event:/music/menu/complete_bside");
        }

        Audio.SetAmbience(null);

        Entity runner = new Entity();
        self.Add(runner);
        runner.Add(new Coroutine(EndscreenRoutine(
            self,
            session,
            atlas,
            snow,
            meta,
            selected.ShowTime ? EndscreenStats.GetTimeString(selected.RequirementsCheck, session) : "",
            selected.ShowStrawberries ? EndscreenStats.GetStrawberries(selected.RequirementsCheck, session) : -1,
            selected.ShowStrawberries ? EndscreenStats.GetMaxStrawberries(selected.RequirementsCheck, session) : -1,
            selected.ShowItemPercent ? EndscreenStats.GetItemPercent(selected.RequirementsCheck, session) : -1,
            selected)));

        self.Add(snow);
        new FadeWipe(self, wipeIn: true);
        self.RendererList.UpdateLists();
    }

    private static IEnumerator EndscreenRoutine(LevelExit exit, Session session, Atlas atlas, HiresSnow snow, MapMetaCompleteScreen meta, string clearTime, int strawberries, int maxStrawberries, float itemPercent, SampleEndscreenData data)
    {
        UserIO.SaveHandler(file: true, settings: true);

        while (UserIO.Saving)
        {
            yield return null;
        }

        while (!exit.completeLoaded)
        {
            yield return null;
        }

        while (SaveLoadIcon.OnScreen)
        {
            yield return null;
        }

        while (exit.timer < VanillaExitDelay)
        {
            yield return null;
        }

        Audio.SetMusicParam("end", 1f);

        Engine.Scene = new SampleEndscreenScene(session, atlas, snow, meta, clearTime, strawberries, maxStrawberries, itemPercent, data);

        screens.Clear();
    }
}
