using System;
using System.Collections.Generic;
using Celeste;
using Celeste.Mod.Entities;
using CorreWithCare.Utils;
using Microsoft.Xna.Framework;
using Monocle;

namespace CorreWithCare.Entities;

[exa.Credits("ShroomHelper for reference source codes")]
[CustomEntity(
    "CorreWithCare/SampleHeartGate = LoadVertical",
    "CorreWithCare/SampleHeartGateHorizontal = LoadHorizontal"
)]
public class SampleHeartGate : Entity
{
    public enum GateCondition
    {
        HeartGem,
        Strawberry,
        GoldenStrawberry,
        Dash,
        Jump,
        Counter
    }

    public enum GateSide
    {
        Left,
        Right,
        Down,
        Up
    }

    private const float DefaultOpenDistance = 32f;

    public static Entity LoadVertical(Level level, LevelData levelData, vec2 offset, EntityData entityData)
    {
        return new SampleHeartGate(entityData, offset, false);
    }

    public static Entity LoadHorizontal(Level level, LevelData levelData, vec2 offset, EntityData entityData)
    {
        return new SampleHeartGate(entityData, offset, true);
    }

    // 配置
    private readonly bool horizontal;
    private readonly GateSide side;
    private readonly GateCondition condition;
    private readonly int requires;
    private readonly int size;
    private readonly float triggerDistance;
    private readonly float loadingDistance;
    private readonly float openDistance;
    private readonly ccolor interiorColor;
    private readonly string texturePath;
    private readonly bool accelerate;
    private readonly int entityID;
    private bool startHidden;

    // 运行时状态
    private Solid firstSolid;
    private Solid secondSolid;
    private float offset;
    private vec2 mist;
    private float heartAlpha = 1f;
    private float openPercent;

    // 渲染
    private readonly List<MTexture> icon;
    private readonly MTexture temp = new();
    private readonly Particle[] particles = new Particle[50];

    public SampleHeartGate(EntityData data, vec2 offset, bool horizontal)
        : base(data.Position + offset)
    {
        this.horizontal = horizontal;

        condition = ParseCondition(data.Attr("condition", "heartGem"));
        side = ParseSide(data.Attr("side", horizontal ? "down" : "left"), horizontal);
        requires = Math.Max(1, data.Int("requires", 1));
        size = Math.Max(8, horizontal ? data.Height : data.Width);
        triggerDistance = data.Float("triggerDistance", 100f);
        loadingDistance = data.Float("loadingDistance", 80f);
        interiorColor = data.PackColor("customColor", "18668f");
        startHidden = data.Bool("startHidden", true);
        accelerate = data.Bool("accelerate", false);
        entityID = data.ID;

        openDistance = DefaultOpenDistance;
        if (data.FirstNodeNullable(offset) is vec2 node)
        {
            openDistance = horizontal ? Math.Abs(node.X - X) : Math.Abs(node.Y - Y);
        }

        texturePath = data.Attr("directory", "objects/heartdoor/").TrimEnd('/') + '/';

        icon = GFX.Game.GetAtlasSubtextures(texturePath + "icon");

        Add(new CustomBloom(RenderBloom));
    }

    // 已累积的解锁进度
    public float Counter { get; private set; }

    // 门是否已经打开
    public bool Opened { get; private set; }

    // 当前从存档统计中读到的解锁条件数量
    public int Amount
    {
        get
        {
            if (SaveData.Instance.CheatMode)
            {
                return requires;
            }

            return condition switch
            {
                GateCondition.Strawberry => SaveData.Instance.TotalStrawberries_Safe,
                GateCondition.GoldenStrawberry => SaveData.Instance.LevelSetStats.TotalGoldenStrawberries,
                GateCondition.Dash => SaveData.Instance.TotalDashes,
                GateCondition.Jump => SaveData.Instance.TotalJumps,
                GateCondition.Counter => SceneAs<Level>()?.Session.GetCounter(CounterName) ?? 0,
                _ => SaveData.Instance.TotalHeartGems
            };
        }
    }

    private string OpenedFlag => $"opened_sample_heart_gate_{condition}_{requires}";

    private string CounterName => $"Corre_HeartGate_{entityID}";

    private float openAmount => openPercent * openDistance;

    public override void Added(Scene scene)
    {
        base.Added(scene);

        Level level = scene as Level;

        for (int i = 0; i < particles.Length; i++)
        {
            particles[i].Position = horizontal
                ? new vec2(Calc.Random.NextFloat(level.Bounds.Width), Calc.Random.NextFloat(size))
                : new vec2(Calc.Random.NextFloat(size), Calc.Random.NextFloat(level.Bounds.Height));
            particles[i].Speed = Calc.Random.Range(4, 12);
            particles[i].Color = Color.White * Calc.Random.Range(0.2f, 0.6f);
        }

        if (horizontal)
        {
            float leftLength = Math.Max(0f, X - level.Bounds.Left + 32f);
            float rightLength = Math.Max(0f, level.Bounds.Right - X + 32f);

            level.Add(firstSolid = new Solid(new vec2(level.Bounds.Left - 32, Y), leftLength, size, safe: true));
            level.Add(secondSolid = new Solid(new vec2(X, Y), rightLength, size, safe: true));
        }
        else
        {
            float topLength = Math.Max(0f, Y - level.Bounds.Top + 32f);
            float bottomLength = Math.Max(0f, level.Bounds.Bottom - Y + 32f);

            level.Add(firstSolid = new Solid(new vec2(X, level.Bounds.Top - 32), size, topLength, safe: true));
            level.Add(secondSolid = new Solid(new vec2(X, Y), size, bottomLength, safe: true));
        }

        foreach (Solid solid in new[] { firstSolid, secondSolid })
        {
            solid.SurfaceSoundIndex = 32;
            solid.SquishEvenInAssistMode = true;
            solid.EnableAssistModeChecks = false;
        }

        if (level.Session.GetFlag(OpenedFlag))
        {
            Opened = true;
            Visible = true;
            openPercent = 1f;
            Counter = requires;

            if (horizontal)
            {
                firstSolid.X -= openDistance;
                secondSolid.X += openDistance;
            }
            else
            {
                firstSolid.Y -= openDistance;
                secondSolid.Y += openDistance;
            }
        }
        else
        {
            Add(new Coroutine(Routine()));
        }
    }

    public override void Awake(Scene scene)
    {
        base.Awake(scene);

        if (Opened)
        {
            Scene.CollideFirst<DashBlock>(secondSolid.Collider.Bounds)?.RemoveSelf();
        }
        else if (startHidden)
        {
            Player player = Scene.Tracker.GetEntity<Player>();

            if (player != null && IsBeyondGate(player))
            {
                startHidden = false;
                Scene.CollideFirst<DashBlock>(secondSolid.Collider.Bounds)?.RemoveSelf();
            }
            else
            {
                Visible = false;
            }
        }
    }

    public override void Removed(Scene scene)
    {
        base.Removed(scene);

        firstSolid?.RemoveSelf();
        firstSolid = null;

        secondSolid?.RemoveSelf();
        secondSolid = null;
    }

    public override void Update()
    {
        base.Update();

        if (Opened)
        {
            return;
        }

        offset += 12f * Engine.DeltaTime;
        mist.X -= 4f * Engine.DeltaTime;
        mist.Y -= 24f * Engine.DeltaTime;

        for (int i = 0; i < particles.Length; i++)
        {
            if (horizontal)
            {
                particles[i].Position.X += particles[i].Speed * Engine.DeltaTime;
            }
            else
            {
                particles[i].Position.Y += particles[i].Speed * Engine.DeltaTime;
            }
        }
    }

    public override void Render()
    {
        Color color = Opened ? Color.White * 0.25f : Color.White;

        if (!Opened && firstSolid.Visible && secondSolid.Visible)
        {
            Rectangle bounds = FullBounds;
            DrawInterior(bounds);
            DrawEdges(bounds, color);
        }
        else
        {
            if (firstSolid.Visible)
            {
                Rectangle bounds = FirstBounds;
                DrawInterior(bounds);
                DrawEdges(bounds, color);
            }

            if (secondSolid.Visible)
            {
                Rectangle bounds = SecondBounds;
                DrawInterior(bounds);
                DrawEdges(bounds, color);
            }
        }

        if (condition == GateCondition.Counter || !(heartAlpha > 0f))
        {
            return;
        }

        Color iconColor = color * heartAlpha;
        float step = 12f;
        int perLine = Math.Max(1, (int)((size - 8) / step));
        int lines = (int)Math.Ceiling((float)requires / perLine);

        for (int i = 0; i < lines; i++)
        {
            int count = (i + 1) * perLine < requires ? perLine : requires - i * perLine;

            vec2 center = horizontal
                ? new vec2(X, Y + size * 0.5f) + new vec2(-lines / 2f + i + 0.5f, -count / 2f + 0.5f) * step
                : new vec2(X + size * 0.5f, Y) + new vec2(-count / 2f + 0.5f, -lines / 2f + i + 0.5f) * step;

            if (Opened)
            {
                float shift = openAmount + 8f;
                bool away = i < lines / 2;

                if (horizontal)
                {
                    center.X += away ? -shift : shift;
                }
                else
                {
                    center.Y += away ? -shift : shift;
                }
            }

            for (int j = 0; j < count; j++)
            {
                int index = i * perLine + j;
                float progress = Ease.CubeIn(Calc.ClampedMap(Counter, index, index + 1f));
                vec2 position = horizontal
                    ? center + new vec2(0f, j * step)
                    : center + new vec2(j * step, 0f);

                icon[(int)(progress * (icon.Count - 1))].DrawCentered(position, iconColor);
            }
        }
    }

    public void RenderBloom()
    {
        if (!Opened && Visible)
        {
            DrawBloom(FullBounds);
        }
    }

    private Rectangle FullBounds => horizontal
        ? new Rectangle((int)firstSolid.X, (int)Y, (int)(firstSolid.Width + secondSolid.Width), size)
        : new Rectangle((int)firstSolid.X, (int)firstSolid.Y, size, (int)(firstSolid.Height + secondSolid.Height));

    private Rectangle FirstBounds => horizontal
        ? new Rectangle((int)firstSolid.X, (int)Y, (int)firstSolid.Width, size)
        : new Rectangle((int)firstSolid.X, (int)firstSolid.Y, size, (int)firstSolid.Height);

    private Rectangle SecondBounds => horizontal
        ? new Rectangle((int)secondSolid.X, (int)Y, (int)secondSolid.Width, size)
        : new Rectangle((int)secondSolid.X, (int)secondSolid.Y, size, (int)secondSolid.Height);

    // 门的下边与右边，另一边直接用实体位置
    private float GateRight => X + size;

    private float GateBottom => Y + size;

    // 玩家完全离开门体、且间隔在范围内才算命中
    private static bool InRange(float interval, float range)
    {
        return interval >= 0f && interval < range;
    }

    private bool IsBeyondGate(Player player)
    {
        return side switch
        {
            GateSide.Left => player.Left >= GateRight,
            GateSide.Right => player.Right <= X,
            GateSide.Down => player.Bottom <= Y,
            _ => player.Top >= GateBottom
        };
    }

    private bool IsInsideTriggerRange(Player player)
    {
        // 显形按玩家与门边缘的间隔算，两侧任一方向都算
        if (horizontal)
        {
            return InRange(Y - player.Bottom, triggerDistance) || InRange(player.Top - GateBottom, triggerDistance);
        }

        return InRange(X - player.Right, triggerDistance) || InRange(player.Left - GateRight, triggerDistance);
    }

    private bool IsInsideLoadingRange(Player player)
    {
        return side switch
        {
            GateSide.Left => InRange(X - player.Right, loadingDistance),
            GateSide.Right => InRange(player.Left - GateRight, loadingDistance),
            GateSide.Down => InRange(player.Top - GateBottom, loadingDistance),
            _ => InRange(Y - player.Bottom, loadingDistance)
        };
    }

    private ien Routine()
    {
        Level level = Scene as Level;

        if (startHidden)
        {
            Player player;

            do
            {
                yield return null;
                player = Scene.Tracker.GetEntity<Player>();
            }
            while (player == null || !IsInsideTriggerRange(player));

            Audio.Play("event:/new_content/game/10_farewell/heart_door", Position);
            Visible = true;
            heartAlpha = 0f;

            float firstTo;
            float secondTo;
            float firstFrom;
            float secondFrom;

            // 显形前把两块实心块移到房间外，横向门不会带着半截机体滑入
            float revealDistance = (horizontal ? level.Bounds.Width : level.Bounds.Height) + 60f;

            if (horizontal)
            {
                firstTo = firstSolid.X;
                secondTo = secondSolid.X;
                firstFrom = firstSolid.X -= revealDistance;
                secondFrom = secondSolid.X -= revealDistance;

                for (float progress = 0f; progress < 1f; progress += Engine.DeltaTime * 1.2f)
                {
                    float ease = Ease.CubeIn(progress);
                    firstSolid.MoveToX(firstFrom + (firstTo - firstFrom) * ease);
                    secondSolid.MoveToX(secondFrom + (secondTo - secondFrom) * ease);

                    BreakDashBlocks(level);

                    yield return null;
                }
            }
            else
            {
                firstTo = firstSolid.Y;
                secondTo = secondSolid.Y;
                firstFrom = firstSolid.Y -= revealDistance;
                secondFrom = secondSolid.Y -= revealDistance;

                for (float progress = 0f; progress < 1f; progress += Engine.DeltaTime * 1.2f)
                {
                    float ease = Ease.CubeIn(progress);
                    firstSolid.MoveToY(firstFrom + (firstTo - firstFrom) * ease);
                    secondSolid.MoveToY(secondFrom + (secondTo - secondFrom) * ease);

                    BreakDashBlocks(level);

                    yield return null;
                }
            }

            level.Shake(0.5f);
            Celeste.Celeste.Freeze(0.1f);

            if (horizontal)
            {
                firstSolid.X = firstTo;
                secondSolid.X = secondTo;
            }
            else
            {
                firstSolid.Y = firstTo;
                secondSolid.Y = secondTo;
            }

            while (heartAlpha < 1f)
            {
                heartAlpha = Calc.Approach(heartAlpha, 1f, Engine.DeltaTime * 2f);
                yield return null;
            }

            yield return 0.6f;
        }

        if (condition == GateCondition.Counter)
        {
            // Counter 模式不显示收集物图标，计数器达标即直接进入解锁
            while (!Opened)
            {
                if (Amount >= requires)
                {
                    break;
                }

                yield return null;
            }

            Counter = requires;
        }
        else
        {
            // 加速模式下图标不再逐颗等待，按 5 秒总时长均匀推进
            bool fastFill = accelerate && requires > 50;
            float fillRate = fastFill ? requires / 5f : requires * 0.8f;

            while (!Opened && Counter < requires)
            {
                Player player = Scene.Tracker.GetEntity<Player>();

                if (player != null && IsInsideLoadingRange(player))
                {
                    if (Counter == 0f && Amount > 0)
                    {
                        Audio.Play("event:/game/09_core/frontdoor_heartfill", Position);
                    }

                    if (Amount < requires)
                    {
                        level.Session.SetFlag("granny_door");
                    }

                    int before = (int)Counter;
                    int target = Math.Min(Amount, requires);
                    Counter = Calc.Approach(Counter, target, Engine.DeltaTime * fillRate);

                    if (before != (int)Counter)
                    {
                        if (!fastFill)
                        {
                            yield return 0.1f;
                        }

                        if (Counter < target)
                        {
                            Audio.Play("event:/game/09_core/frontdoor_heartfill", Position);
                        }
                    }
                }
                else
                {
                    Counter = Calc.Approach(Counter, 0f, Engine.DeltaTime * requires * 4f);
                }

                yield return null;
            }
        }

        yield return 0.5f;

        Scene.Add(new GateWhiteLine(Position, size, horizontal));
        level.Shake();
        Input.Rumble(RumbleStrength.Strong, RumbleLength.Long);
        level.Flash(Color.White * 0.5f);
        Audio.Play("event:/game/09_core/frontdoor_unlock", Position);

        Opened = true;
        level.Session.SetFlag(OpenedFlag);
        offset = 0f;

        yield return 0.6f;

        float fromFirst;
        float fromSecond;
        float toFirst;
        float toSecond;

        if (horizontal)
        {
            fromFirst = firstSolid.X;
            fromSecond = secondSolid.X;
            toFirst = firstSolid.X - openDistance;
            toSecond = secondSolid.X + openDistance;

            for (float progress = 0f; progress < 1f; progress += Engine.DeltaTime)
            {
                level.Shake();
                openPercent = Ease.CubeIn(progress);
                firstSolid.MoveToX(MathHelper.Lerp(fromFirst, toFirst, openPercent));
                secondSolid.MoveToX(MathHelper.Lerp(fromSecond, toSecond, openPercent));

                if (progress >= 0.4f && level.OnInterval(0.1f))
                {
                    EmitShimmer(level);
                }

                yield return null;
            }

            firstSolid.MoveToX(toFirst);
            secondSolid.MoveToX(toSecond);
        }
        else
        {
            fromFirst = firstSolid.Y;
            fromSecond = secondSolid.Y;
            toFirst = firstSolid.Y - openDistance;
            toSecond = secondSolid.Y + openDistance;

            for (float progress = 0f; progress < 1f; progress += Engine.DeltaTime)
            {
                level.Shake();
                openPercent = Ease.CubeIn(progress);
                firstSolid.MoveToY(MathHelper.Lerp(fromFirst, toFirst, openPercent));
                secondSolid.MoveToY(MathHelper.Lerp(fromSecond, toSecond, openPercent));

                if (progress >= 0.4f && level.OnInterval(0.1f))
                {
                    EmitShimmer(level);
                }

                yield return null;
            }

            firstSolid.MoveToY(toFirst);
            secondSolid.MoveToY(toSecond);
        }

        openPercent = 1f;
    }

    private void BreakDashBlocks(Level level)
    {
        DashBlock block = Scene.CollideFirst<DashBlock>(secondSolid.Collider.Bounds);

        if (block == null)
        {
            return;
        }

        level.Shake(0.5f);
        Celeste.Celeste.Freeze(0.1f);
        Input.Rumble(RumbleStrength.Strong, RumbleLength.Medium);

        if (horizontal)
        {
            block.Break(secondSolid.Position + new vec2(0f, secondSolid.Height / 2f), new vec2(1f, 0f), playSound: true, playDebrisSound: false);
        }
        else
        {
            block.Break(secondSolid.BottomCenter, new vec2(0f, 1f), playSound: true, playDebrisSound: false);
        }

        Player player = Scene.Tracker.GetEntity<Player>();

        // 弹开判定统一按 X 距离，横向门暂时沿用同一规则
        if (player != null && Math.Abs(player.X - X) < 40f)
        {
            player.PointBounce(player.Position + (horizontal ? new vec2(0f, 8f) : new vec2(8f, 0f)));
        }
    }

    private void EmitShimmer(Level level)
    {
        if (horizontal)
        {
            for (int i = 4; i < size; i += 4)
            {
                level.ParticlesBG.Emit(HeartGemDoor.P_Shimmer, 1, new vec2(firstSolid.Right - 2f, firstSolid.Top + i + 1f), new vec2(2f, 2f), 0f);
                level.ParticlesBG.Emit(HeartGemDoor.P_Shimmer, 1, new vec2(secondSolid.Left + 2f, secondSolid.Top + i + 1f), new vec2(2f, 2f), MathF.PI);
            }
        }
        else
        {
            for (int i = 4; i < size; i += 4)
            {
                level.ParticlesBG.Emit(HeartGemDoor.P_Shimmer, 1, new vec2(firstSolid.Left + i + 1f, firstSolid.Bottom - 2f), new vec2(2f, 2f), -MathF.PI / 2f);
                level.ParticlesBG.Emit(HeartGemDoor.P_Shimmer, 1, new vec2(secondSolid.Left + i + 1f, secondSolid.Top + 2f), new vec2(2f, 2f), MathF.PI / 2f);
            }
        }
    }

    private void DrawBloom(Rectangle bounds)
    {
        if (horizontal)
        {
            Draw.Rect(bounds.Left, bounds.Top - 4, bounds.Width, 2f, Color.White * 0.25f);
            Draw.Rect(bounds.Left, bounds.Top - 2, bounds.Width, 2f, Color.White * 0.5f);
            Draw.Rect(bounds, Color.White * 0.75f);
            Draw.Rect(bounds.Left, bounds.Bottom, bounds.Width, 2f, Color.White * 0.5f);
            Draw.Rect(bounds.Left, bounds.Bottom + 2, bounds.Width, 2f, Color.White * 0.25f);
        }
        else
        {
            Draw.Rect(bounds.Left - 4, bounds.Top, 2f, bounds.Height, Color.White * 0.25f);
            Draw.Rect(bounds.Left - 2, bounds.Top, 2f, bounds.Height, Color.White * 0.5f);
            Draw.Rect(bounds, Color.White * 0.75f);
            Draw.Rect(bounds.Right, bounds.Top, 2f, bounds.Height, Color.White * 0.5f);
            Draw.Rect(bounds.Right + 2, bounds.Top, 2f, bounds.Height, Color.White * 0.25f);
        }
    }

    private void DrawMist(Rectangle bounds, vec2 mistPosition)
    {
        Color color = Color.White * 0.6f;
        MTexture texture = GFX.Game[texturePath + "mist"];
        int stepX = texture.Width / 2;
        int stepY = texture.Height / 2;

        for (int i = 0; i < bounds.Width; i += stepX)
        {
            for (int j = 0; j < bounds.Height; j += stepY)
            {
                texture.GetSubtexture((int)Mod(mistPosition.X, stepX), (int)Mod(mistPosition.Y, stepY), Math.Min(stepX, bounds.Width - i), Math.Min(stepY, bounds.Height - j), temp);
                temp.Draw(new vec2(bounds.X + i, bounds.Y + j), vec2.Zero, color);
            }
        }
    }

    private void DrawInterior(Rectangle bounds)
    {
        if (bounds.Width < 1 || bounds.Height < 1)
        {
            return;
        }

        Draw.Rect(bounds, interiorColor.Parsed());
        DrawMist(bounds, mist);
        DrawMist(bounds, new vec2(mist.Y, mist.X) * 1.5f);

        vec2 camera = (Scene as Level).Camera.Position;

        if (Opened)
        {
            camera = vec2.Zero;
        }

        for (int i = 0; i < particles.Length; i++)
        {
            vec2 position = particles[i].Position + camera * 0.2f;
            position.X = Mod(position.X, bounds.Width);
            position.Y = Mod(position.Y, bounds.Height);
            Draw.Pixel.Draw(new vec2(bounds.X, bounds.Y) + position, vec2.Zero, particles[i].Color);
        }
    }

    private void DrawEdges(Rectangle bounds, Color color)
    {
        MTexture edge = GFX.Game[texturePath + "edge"];
        MTexture cap = GFX.Game[texturePath + "top"];
        int roll = (int)(offset % 8f);

        if (horizontal)
        {
            if (roll > 0)
            {
                edge.GetSubtexture(0, 0, 8, roll, temp);
                temp.DrawJustified(new vec2(bounds.Left, bounds.Top + 4), new vec2(0.5f, 0f), color, vec2.One, -MathHelper.PiOver2);
                temp.DrawJustified(new vec2(bounds.Left + roll, bounds.Bottom - 4), new vec2(0.5f, 0f), color, vec2.One, MathHelper.PiOver2);
            }

            for (int i = roll; i < bounds.Width; i += 8)
            {
                int length = Math.Min(8, bounds.Width - i);
                edge.GetSubtexture(0, 0, 8, length, temp);
                temp.DrawJustified(new vec2(bounds.Left + i, bounds.Top + 4), new vec2(0.5f, 0f), color, vec2.One, -MathHelper.PiOver2);
                temp.DrawJustified(new vec2(bounds.Left + i + length, bounds.Bottom - 4), new vec2(0.5f, 0f), color, vec2.One, MathHelper.PiOver2);
            }

            for (int j = 0; j < bounds.Height; j += 8)
            {
                cap.DrawCentered(new vec2(bounds.Left + 4, bounds.Top + 4 + j), color, 1f, -MathHelper.PiOver2);
                cap.DrawCentered(new vec2(bounds.Right - 4, bounds.Top + 4 + j), color, 1f, MathHelper.PiOver2);
            }

            return;
        }

        if (roll > 0)
        {
            edge.GetSubtexture(0, 8 - roll, 7, roll, temp);
            temp.DrawJustified(new vec2(bounds.Left + 4, bounds.Top), new vec2(0.5f, 0f), color, new vec2(-1f, 1f));
            temp.DrawJustified(new vec2(bounds.Right - 4, bounds.Top), new vec2(0.5f, 0f), color, new vec2(1f, 1f));
        }

        for (int i = roll; i < bounds.Height; i += 8)
        {
            edge.GetSubtexture(0, 0, 8, Math.Min(8, bounds.Height - i), temp);
            temp.DrawJustified(new vec2(bounds.Left + 4, bounds.Top + i), new vec2(0.5f, 0f), color, new vec2(-1f, 1f));
            temp.DrawJustified(new vec2(bounds.Right - 4, bounds.Top + i), new vec2(0.5f, 0f), color, new vec2(1f, 1f));
        }

        for (int j = 0; j < bounds.Width; j += 8)
        {
            cap.DrawCentered(new vec2(bounds.Left + 4 + j, bounds.Top + 4), color);
            cap.DrawCentered(new vec2(bounds.Left + 4 + j, bounds.Bottom - 4), color, new vec2(1f, -1f));
        }
    }

    private float Mod(float value, float length)
    {
        return ((value % length) + length) % length;
    }

    private static GateCondition ParseCondition(string value)
    {
        return value switch
        {
            "strawberry" => GateCondition.Strawberry,
            "goldenStrawberry" => GateCondition.GoldenStrawberry,
            "dash" => GateCondition.Dash,
            "jump" => GateCondition.Jump,
            "counter" => GateCondition.Counter,
            _ => GateCondition.HeartGem
        };
    }

    private static GateSide ParseSide(string value, bool horizontal)
    {
        if (horizontal)
        {
            return value == "up" ? GateSide.Up : GateSide.Down;
        }

        return value == "right" ? GateSide.Right : GateSide.Left;
    }

    // 解锁瞬间扫过门体的一道白线
    private class GateWhiteLine : Entity
    {
        private readonly bool horizontal;

        private readonly int blockSize;

        private float fade = 1f;

        public GateWhiteLine(vec2 origin, int blockSize, bool horizontal)
            : base(origin)
        {
            Depth = -1000000;
            this.blockSize = blockSize;
            this.horizontal = horizontal;
        }

        public override void Update()
        {
            base.Update();

            fade = Calc.Approach(fade, 0f, Engine.DeltaTime);

            if (fade > 0f)
            {
                return;
            }

            RemoveSelf();

            Level level = SceneAs<Level>();

            if (horizontal)
            {
                for (float position = (int)level.Camera.Top; position < level.Camera.Bottom; position += 1f)
                {
                    if (position < Y || position >= Y + blockSize)
                    {
                        level.Particles.Emit(HeartGemDoor.P_Slice, new vec2(X, position));
                    }
                }

                return;
            }

            for (float position = (int)level.Camera.Left; position < level.Camera.Right; position += 1f)
            {
                if (position < X || position >= X + blockSize)
                {
                    level.Particles.Emit(HeartGemDoor.P_Slice, new vec2(position, Y));
                }
            }
        }

        public override void Render()
        {
            vec2 camera = (Scene as Level).Camera.Position;
            float thickness = Math.Max(1f, 4f * fade);

            if (horizontal)
            {
                Draw.Rect(X - thickness / 2f, camera.Y - 10f, thickness, 340f, Color.White);
                return;
            }

            Draw.Rect(camera.X - 10f, Y - thickness / 2f, 340f, thickness, Color.White);
        }
    }

    public struct Particle
    {
        public vec2 Position;

        public float Speed;

        public Color Color;
    }
}
