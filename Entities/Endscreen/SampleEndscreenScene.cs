using System;
using Celeste.Mod.Meta;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Monocle;

namespace CorreWithCare.Entities.Endscreen;

[exa.Credits("Xaphan for XaphanHelper Custom Endscreen Controller codes")]
public class SampleEndscreenScene : Scene
{
    private readonly Session session;
    private readonly SampleEndscreenData data;
    private readonly HiresSnow snow;
    private readonly CompleteRenderer complete;
    private readonly AreaCompleteTitle title;
    private readonly string version;
    private readonly string clearTime;
    private readonly int strawberries;
    private readonly int maxStrawberries;
    private readonly float itemPercent;
    private readonly string speedrunTimerChapterString;
    private readonly string speedrunTimerFileString;
    private readonly string chapterSpeedrunText = Dialog.Get("OPTIONS_SPEEDRUN_CHAPTER") + ":";

    private bool finishedSlide;
    private bool canConfirm = true;
    private float speedrunTimerDelay = 1.1f;
    private float speedrunTimerEase;
    private float buttonTimerDelay;
    private float buttonTimerEase;
    private float everestTime;

    public SampleEndscreenScene(Session session, Atlas atlas, HiresSnow snow, MapMetaCompleteScreen meta, string clearTime, int strawberries, int maxStrawberries, float itemPercent, SampleEndscreenData data)
    {
        this.session = session;
        this.data = data;
        this.clearTime = clearTime;
        this.strawberries = strawberries;
        this.maxStrawberries = maxStrawberries;
        this.itemPercent = itemPercent;
        version = global::Celeste.Celeste.Instance.Version.ToString();

        if (session.Area.ID != 7)
        {
            string text = Dialog.Clean(data.Title);

            if (string.IsNullOrEmpty(text))
            {
                text = Dialog.Clean(string.Concat("areacomplete_", session.Area.Mode, session.FullClear ? "_fullclear" : ""));
            }

            Vector2 origin = new(960f, 200f);
            float scale = Math.Min(1600f / ActiveFont.Measure(text).X, 3f);
            title = new AreaCompleteTitle(origin, text, scale);
        }

        Add(complete = new CompleteRenderer(null, atlas, 1f, delegate
        {
            finishedSlide = true;
        }, meta));

        complete.SlideDuration = data.SlideDuration;

        if (title != null)
        {
            complete.RenderUI = delegate
            {
                title.DrawLineUI();
            };
        }

        complete.RenderPostUI = RenderUI;

        speedrunTimerChapterString = TimeSpan.FromTicks(session.Time).ShortGameplayFormat();
        speedrunTimerFileString = Dialog.FileTime(SaveData.Instance.Time);
        SpeedrunTimerDisplay.CalculateBaseSizes();

        Add(this.snow = snow);
        RendererList.UpdateLists();
    }

    public override void Begin()
    {
        base.Begin();

        buttonTimerDelay = 2.2f;
        buttonTimerEase = 0f;
    }

    public override void End()
    {
        base.End();

        complete.Dispose();
    }

    public override void Update()
    {
        base.Update();

        if (Input.MenuConfirm.Pressed && finishedSlide && canConfirm)
        {
            canConfirm = false;

            HiresSnow outSnow = new HiresSnow();
            outSnow.Alpha = 0f;
            outSnow.AttachAlphaTo = new FadeWipe(this, false, delegate
            {
                Engine.Scene = new OverworldLoader(Overworld.StartMode.AreaComplete, outSnow);
            });

            Add(outSnow);
        }

        snow.Alpha = Calc.Approach(snow.Alpha, 0f, Engine.DeltaTime * 0.5f);
        snow.Direction.Y = Calc.Approach(snow.Direction.Y, 1f, Engine.DeltaTime * 24f);

        speedrunTimerDelay -= Engine.DeltaTime;

        if (speedrunTimerDelay <= 0f)
        {
            speedrunTimerEase = Calc.Approach(speedrunTimerEase, 1f, Engine.DeltaTime * 2f);
        }

        if (title != null)
        {
            title.Update();
        }

        if (global::Celeste.Celeste.PlayMode == global::Celeste.Celeste.PlayModes.Debug)
        {
            if (MInput.Keyboard.Pressed(Keys.F2))
            {
                global::Celeste.Celeste.ReloadAssets(levels: false, graphics: true, hires: false);
                Engine.Scene = new LevelExit(LevelExit.Mode.Completed, session);
            }
            else if (MInput.Keyboard.Pressed(Keys.F3))
            {
                global::Celeste.Celeste.ReloadAssets(levels: false, graphics: true, hires: true);
                Engine.Scene = new LevelExit(LevelExit.Mode.Completed, session);
            }
        }

        buttonTimerDelay -= Engine.DeltaTime;

        if (buttonTimerDelay <= 0f)
        {
            buttonTimerEase = Calc.Approach(buttonTimerEase, 1f, Engine.DeltaTime * 4f);
        }
    }

    private void RenderUI()
    {
        Entities.Render();
        DrawInfo(speedrunTimerEase);

        if (complete.HasUI && title != null)
        {
            title.Render();
        }

        if (!(buttonTimerEase > 0f) || Settings.Instance.SpeedrunClock != 0)
        {
            return;
        }

        MTexture mTexture = Input.GuiButton(Input.MenuConfirm, "controls/keyboard/oemquestion");
        Vector2 position = new(1860f - mTexture.Width, 1020f - mTexture.Height);
        float num = buttonTimerEase * buttonTimerEase;
        float num2 = 0.9f + buttonTimerEase * 0.1f;

        for (int i = -1; i <= 1; i++)
        {
            for (int j = -1; j <= 1; j++)
            {
                if (i != 0 && j != 0)
                {
                    mTexture.DrawCentered(position + new Vector2(i, j), Color.Black * num * num * num * num, Vector2.One * num2);
                }
            }
        }

        mTexture.DrawCentered(position, Color.White * num, Vector2.One * num2);
    }

    // 画速通计时、副标题、时间/草莓与收集物百分比
    // Sourced from XaphanHelper, might do some tweaks afterwards
    private void DrawInfo(float ease)
    {
        if (ease > 0f && Settings.Instance.SpeedrunClock != 0)
        {
            if (!data.HideVanillaTimer)
            {
                Vector2 timerPosition = new(80f - 300f * (1f - Ease.CubeOut(ease)), 1000f);

                if (Settings.Instance.SpeedrunClock == SpeedrunType.Chapter)
                {
                    SpeedrunTimerDisplay.DrawTime(timerPosition, speedrunTimerChapterString);
                }
                else
                {
                    timerPosition.Y -= 16f;
                    SpeedrunTimerDisplay.DrawTime(timerPosition, speedrunTimerFileString);
                    ActiveFont.DrawOutline(chapterSpeedrunText, timerPosition + new Vector2(0f, 40f), new Vector2(0f, 1f), Vector2.One * 0.6f, Color.White, 2f, Color.Black);
                    SpeedrunTimerDisplay.DrawTime(timerPosition + new Vector2(ActiveFont.Measure(chapterSpeedrunText).X * 0.6f + 8f, 40f), speedrunTimerChapterString, 0.6f);
                }
            }

            VersionNumberAndVariants(version, ease);
        }

        bool hasStrawberries = strawberries != -1 && maxStrawberries != -1;
        bool hasItemPercent = itemPercent != -1;

        Vector2 center = new(Engine.Width / 2, Engine.Height - 30f + 300f * (1f - Ease.CubeOut(ease)));
        float paddingText = ((!data.ShowTime && !hasStrawberries) ? 50 : 0) + (hasItemPercent ? 0 : 50);

        if (!string.IsNullOrEmpty(data.SubText1))
        {
            ActiveFont.DrawOutline(Dialog.Clean(data.SubText1), center - new Vector2(0f, 175f - paddingText), new Vector2(0.5f, 1f), Vector2.One, data.SubText1Color, 2f, Color.Black);
        }

        if (!string.IsNullOrEmpty(data.SubText2))
        {
            ActiveFont.DrawOutline(Dialog.Clean(data.SubText2), center - new Vector2(0f, 125f - paddingText), new Vector2(0.5f, 1f), Vector2.One * 0.6f, data.SubText2Color, 2f, Color.Black);
        }

        if (data.ShowTime || hasStrawberries)
        {
            float padding = hasItemPercent ? 0 : 50;
            MTexture iconTime = MTN.Journal["time"];
            float timeWidth = SpeedrunTimerDisplay.GetTimeWidth(clearTime) * 0.8f;
            float iconTimeWidth = iconTime.Width;
            float totalTimeWidth = iconTimeWidth + timeWidth;
            MTexture iconStrawberry = MTN.Journal["strawberry"];
            string strawberryCounter = strawberries.ToString() + "/" + maxStrawberries.ToString();
            float iconStrawberryWidth = iconStrawberry.Width;
            float counterWidth = ActiveFont.Measure(strawberryCounter).X * 0.8f;
            float totalStrawberriesWidth = iconStrawberryWidth + counterWidth;
            Vector2 adjust;

            if (data.ShowTime && !hasStrawberries)
            {
                adjust = new Vector2(2f, 0f);
                iconTime.DrawCentered(center - new Vector2(0f, 75f - padding) - new Vector2(totalTimeWidth / 2, 0f) + new Vector2(iconTimeWidth / 2, 0f) - adjust, Color.White, 1f);
                SpeedrunTimerDisplay.DrawTime(center - new Vector2(0f, 50f - padding) - new Vector2(totalTimeWidth / 2, 0f) + new Vector2(iconTimeWidth, 0f) - adjust, clearTime, 0.8f);
            }
            else if (!data.ShowTime && hasStrawberries)
            {
                adjust = new Vector2(4f, 0f);
                iconStrawberry.DrawCentered(center - new Vector2(0f, 75f - padding) - new Vector2(totalStrawberriesWidth / 2, 0f) + new Vector2(iconStrawberryWidth / 2, 0f) - adjust, Color.White, 1f);
                ActiveFont.DrawOutline(strawberryCounter, center - new Vector2(0f, 75f - padding) - new Vector2(totalStrawberriesWidth / 2, 0f) + new Vector2(iconStrawberryWidth, 0f) - adjust, new Vector2(0f, 0.5f), Vector2.One * 0.8f, strawberries < maxStrawberries ? data.StrawberriesColor : data.StrawberriesMaxColor, 2f, Color.Black);
            }
            else if (data.ShowTime && hasStrawberries)
            {
                adjust = new Vector2(2f, 0f);
                iconTime.DrawCentered(center - new Vector2(250f, 0f) - new Vector2(0f, 75f - padding) - new Vector2(totalTimeWidth / 2, 0f) + new Vector2(iconTimeWidth / 2, 0f) - adjust, Color.White, 1f);
                SpeedrunTimerDisplay.DrawTime(center - new Vector2(250f, 0f) - new Vector2(0f, 50f - padding) - new Vector2(totalTimeWidth / 2, 0f) + new Vector2(iconTimeWidth, 0f) - adjust, clearTime, 0.8f);
                adjust = new Vector2(4f, 0f);
                iconStrawberry.DrawCentered(center + new Vector2(250f, 0f) - new Vector2(0f, 75f - padding) - new Vector2(totalStrawberriesWidth / 2, 0f) + new Vector2(iconStrawberryWidth / 2, 0f) - adjust, Color.White, 1f);
                ActiveFont.DrawOutline(strawberryCounter, center + new Vector2(250f, 0f) - new Vector2(0f, 75f - padding) - new Vector2(totalStrawberriesWidth / 2, 0f) + new Vector2(iconStrawberryWidth, 0f) - adjust, new Vector2(0f, 0.5f), Vector2.One * 0.8f, strawberries < maxStrawberries ? data.StrawberriesColor : data.StrawberriesMaxColor, 2f, Color.Black);
            }
        }

        if (hasItemPercent)
        {
            ActiveFont.DrawOutline(Dialog.Clean("CorreWithCare_EndScreen_Items") + " " + itemPercent + " %", center, new Vector2(0.5f, 1f), Vector2.One * 0.8f, itemPercent < 100f ? data.ItemPercentColor : data.ItemPercentMaxColor, 2f, Color.Black);
        }
    }

    // 画版本号，以及助手模式/变体模式图标
    private void VersionNumberAndVariants(string versionText, float ease)
    {
        everestTime += Engine.RawDeltaTime;
        Vector2 position = new(1820f + 300f * (1f - Ease.CubeOut(ease)), 1020f);

        if (SaveData.Instance.AssistMode || SaveData.Instance.VariantMode)
        {
            MTexture mTexture = GFX.Gui[SaveData.Instance.AssistMode ? "cs_assistmode" : "cs_variantmode"];
            position.Y -= 32f;
            mTexture.DrawJustified(position + new Vector2(0f, -8f), new Vector2(0.5f, 1f), Color.White, 0.6f);
            ActiveFont.DrawOutline(versionText, position, new Vector2(0.5f, 0f), Vector2.One * 0.5f, Color.White, 2f, Color.Black);
        }
        else
        {
            ActiveFont.DrawOutline(versionText, position, new Vector2(0.5f, 0.5f), Vector2.One * 0.5f, Color.White, 2f, Color.Black);
        }
    }
}
