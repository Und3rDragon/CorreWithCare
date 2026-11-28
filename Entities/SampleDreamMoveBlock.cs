using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Celeste;
using Celeste.Mod.Entities;
using CorreWithCare.Utils;
using Microsoft.Xna.Framework;
using Monocle;
using static CorreWithCare.Core.ExtendedAttributes;

namespace CorreWithCare.Entities;

/// <summary>
/// 梦境移动块：玩家踩上去后朝指定方向移动的梦境块，撞到障碍会碎裂，一段时间后回到原位重生。
/// </summary>
[exa.Credits("JaThePlayer for FrostHelper source codes" +
    "CommunalHelper Team for Communal Helper source codes")]
[TrackedAs(typeof(DreamBlock))]
[Tracked]
[CustomEntity("CorreWithCare/SampleDreamMoveBlock")]
public class SampleDreamMoveBlock : DreamBlock
{
    private enum MovementState
    {
        Idling,
        Moving,
        Breaking
    }

    private const string TextureRoot = "objects/CommunalHelper/dreamMoveBlock/";
    private const float Accel = 300f;
    private const float SteerSpeed = MathF.PI * 16f;
    private const float NoSteerTime = 0.2f;
    private const float CrashResetTime = 0.1f;
    private const float CrashStartShakingTime = 0.15f;
    private const int BounceDelayFrames = 2;

    // 配置
    private MoveBlock.Directions direction;
    private readonly float moveSpeed;
    private readonly bool canSteer;
    private readonly bool noCollide;
    private readonly bool noCollideSteer;
    private readonly float crashTime;
    private readonly float regenTime;
    private readonly bool shakeOnCollision;
    private readonly bool noDebris;
    private readonly float dashSpeed;
    private readonly bool allowRedirects;
    private readonly bool allowSameDirectionDash;
    private readonly float sameDirectionSpeedMultiplier;
    private readonly bool conserveSpeed;
    private readonly Color activeBack;
    private readonly Color disabledBack;
    private readonly Color activeLine;
    private readonly Color disabledLine;
    private readonly vec2 startPosition;
    private float homeAngle;
    private int angleSteerSign;

    // 运行时状态
    private MovementState state;
    private bool triggered;
    private Player noSquish;
    private float speed;
    private float targetSpeed;
    private float angle;
    private float targetAngle;
    private float particleRemainder;
    private bool leftPressed;
    private bool rightPressed;
    private bool topPressed;
    private bool shattering;
    private bool breakRequested;
    private float flash;

    // 渲染
    private readonly SoundSource moveSfx;
    private readonly List<MTexture> arrows;
    private readonly MTexture breakTexture;
    private readonly List<Image> body = new();
    private readonly List<Image> topButton = new();
    private readonly List<Image> leftButton = new();
    private readonly List<Image> rightButton = new();
    private bool topWobble = true;
    private bool rightWobble = true;
    private bool bottomWobble = true;
    private bool leftWobble = true;

    public SampleDreamMoveBlock(EntityData data, vec2 offset)
        : base(data.Position + offset, data.Width, data.Height, null, false, data.Bool("oneUse"), false)
    {
        startPosition = Position;

        Depth = data.Int("depth", -100);

        direction = data.Enum("direction", MoveBlock.Directions.Right);
        moveSpeed = data.Float("moveSpeed", 60f);
        canSteer = data.Bool("canSteer");
        noCollide = data.Bool("noCollide");
        noCollideSteer = data.Bool("noCollideSteer");
        crashTime = data.Float("crashTime", 0.15f);
        regenTime = data.Float("regenTime", 3f);
        shakeOnCollision = data.Bool("shakeOnCollision", true);
        noDebris = data.Bool("noDebris");

        dashSpeed = data.Float("speed", 240f);
        allowRedirects = data.Bool("allowRedirects");
        allowSameDirectionDash = data.Bool("allowSameDirectionDash");
        sameDirectionSpeedMultiplier = data.Float("sameDirectionSpeedMultiplier", 1f);
        conserveSpeed = data.Bool("conserveSpeed");

        activeBack = data.PackColor("activeBackColor", "000000ff").Parsed();
        disabledBack = data.PackColor("disabledBackColor", "1f2e2dff").Parsed();
        activeLine = data.PackColor("activeLineColor", "ffffffff").Parsed();
        disabledLine = data.PackColor("disabledLineColor", "6a8480ff").Parsed();

        (homeAngle, angleSteerSign) = DirectionAngles(direction);
        targetAngle = angle = homeAngle;

        int columns = data.Width / 8;
        int rows = data.Height / 8;
        MTexture button = GetTexture("button", "objects/moveBlock/button");
        MTexture bodyTexture = GetTexture("base", "objects/moveBlock/base");

        if (canSteer && direction is MoveBlock.Directions.Left or MoveBlock.Directions.Right)
        {
            for (int i = 0; i < columns; i++)
            {
                int frame = i == 0 ? 0 : i < columns - 1 ? 1 : 2;
                AddButton(button.GetSubtexture(frame * 8, 0, 8, 8), new vec2(i * 8, -4f), 0f, new vec2(1f, 1f), topButton);
            }

            bodyTexture = GetTexture("base_h", "objects/moveBlock/base_h");
        }
        else if (canSteer && direction is MoveBlock.Directions.Up or MoveBlock.Directions.Down)
        {
            for (int i = 0; i < rows; i++)
            {
                int frame = i == 0 ? 0 : i < rows - 1 ? 1 : 2;
                AddButton(button.GetSubtexture(frame * 8, 0, 8, 8), new vec2(-4f, i * 8), MathF.PI / 2f, new vec2(1f, -1f), leftButton);
                AddButton(button.GetSubtexture(frame * 8, 0, 8, 8), new vec2((columns - 1) * 8 + 4f, i * 8), MathF.PI / 2f, new vec2(1f, 1f), rightButton);
            }

            bodyTexture = GetTexture("base_v", "objects/moveBlock/base_v");
        }

        for (int x = 0; x < columns; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                int frameX = x == 0 ? 0 : x < columns - 1 ? 1 : 2;
                int frameY = y == 0 ? 0 : y < rows - 1 ? 1 : 2;
                AddButton(bodyTexture.GetSubtexture(frameX * 8, frameY * 8, 8, 8), new vec2(x, y) * 8f, 0f, vec2.One, body);
            }
        }

        MTexture particleTexture = GFX.Game[data.Attr("particlePath", "objects/dreamblock/particles")];
        particleTextures = new[]
        {
            particleTexture.GetSubtexture(14, 0, 7, 7),
            particleTexture.GetSubtexture(7, 0, 7, 7),
            particleTexture.GetSubtexture(0, 0, 7, 7),
            particleTexture.GetSubtexture(7, 0, 7, 7)
        };

        arrows = GFX.Game.GetAtlasSubtextures(TextureRoot + "arrow");

        if (arrows.Count == 0)
        {
            arrows = GFX.Game.GetAtlasSubtextures("objects/moveBlock/arrow");
        }

        breakTexture = GetTexture("x", "objects/moveBlock/x");

        Add(moveSfx = new SoundSource());
        Add(new Coroutine(Controller()));

        ldm.LoadHook(typeof(SampleDreamMoveBlock));
    }

    private bool IsNoCollide => noCollide || noCollideSteer;

    /// <summary>
    /// 是否允许被外部重定向；可转向的方块自己控制方向，不参与重定向
    /// </summary>
    public bool IsRedirectable => !canSteer;

    /// <summary>
    /// 方块是否正在移动
    /// </summary>
    public bool IsMoving => state == MovementState.Moving;

    /// <summary>
    /// 重定向：改成指定角度与方向，并把目标速度换成 newTargetSpeed
    /// </summary>
    public void Redirect(float newAngle, MoveBlock.Directions newDirection, float newTargetSpeed)
    {
        if (!IsRedirectable)
        {
            return;
        }

        direction = newDirection;
        (homeAngle, angleSteerSign) = DirectionAngles(newDirection);
        angle = targetAngle = newAngle;
        targetSpeed = newTargetSpeed;
    }

    /// <summary>
    /// 暂停移动，方块会平滑减速停下
    /// </summary>
    public void PauseMoving()
    {
        targetSpeed = 0f;
    }

    /// <summary>
    /// 恢复移动
    /// </summary>
    public void ResumeMoving()
    {
        targetSpeed = moveSpeed;
    }

    /// <summary>
    /// 让方块在当前帧之后开始碎裂
    /// </summary>
    public void RequestBreak()
    {
        breakRequested = true;
    }

    private static (float angle, int steerSign) DirectionAngles(MoveBlock.Directions value)
    {
        return value switch
        {
            MoveBlock.Directions.Left => (MathF.PI, -1),
            MoveBlock.Directions.Up => (-MathF.PI / 2f, 1),
            MoveBlock.Directions.Down => (MathF.PI / 2f, -1),
            _ => (0f, 1)
        };
    }

    public override void Update()
    {
        base.Update();

        Color lineColor = playerHasDreamDash ? activeLine : disabledLine;

        if (canSteer)
        {
            bool left = direction is MoveBlock.Directions.Up or MoveBlock.Directions.Down && CollideCheck<Player>(Position - vec2.UnitX);
            bool right = direction is MoveBlock.Directions.Up or MoveBlock.Directions.Down && CollideCheck<Player>(Position + vec2.UnitX);
            bool top = direction is MoveBlock.Directions.Left or MoveBlock.Directions.Right && CollideCheck<Player>(Position - vec2.UnitY);

            foreach (Image image in topButton)
            {
                image.Y = top ? 2f : 0f;
                image.Color = lineColor;
            }

            foreach (Image image in leftButton)
            {
                image.X = left ? 2f : 0f;
                image.Color = lineColor;
            }

            foreach (Image image in body)
            {
                image.Color = lineColor;
            }

            foreach (Image image in rightButton)
            {
                image.X = Width + (right ? -2f : 0f);
                image.Color = lineColor;
            }

            if ((left && !leftPressed) || (top && !topPressed) || (right && !rightPressed))
            {
                Audio.Play("event:/game/04_cliffside/arrowblock_side_depress", Position);
            }

            if ((!left && leftPressed) || (!top && topPressed) || (!right && rightPressed))
            {
                Audio.Play("event:/game/04_cliffside/arrowblock_side_release", Position);
            }

            leftPressed = left;
            rightPressed = right;
            topPressed = top;
        }

        if (moveSfx is { Playing: true })
        {
            int influence = (int)Math.Floor((0f - (Calc.AngleToVector(angle, 1f) * new vec2(-1f, 1f)).Angle() + MathF.PI * 2f) % (MathF.PI * 2f) / (MathF.PI * 2f) * 8f + 0.5f);
            moveSfx.Param("arrow_influence", influence + 1);
        }

        if (canSteer)
        {
            if (state == MovementState.Breaking)
            {
                topWobble = rightWobble = bottomWobble = leftWobble = true;
            }
            else if (direction is MoveBlock.Directions.Left or MoveBlock.Directions.Right)
            {
                topWobble = false;
            }
            else
            {
                leftWobble = false;
                rightWobble = false;
            }
        }

        flash = Calc.Approach(flash, 0f, Engine.DeltaTime * 5f);
    }

    public override void Render()
    {
        Camera camera = SceneAs<Level>().Camera;

        if (Right < camera.Left || Left > camera.Right || Bottom < camera.Top || Top > camera.Bottom)
        {
            return;
        }

        // 绘制期间按 Platform.Shake 位移，激活与撞墙的抖动靠它
        vec2 renderPosition = Position;
        Position += Shake;

        // 抖动线内部读的是原版静态配色，绘制期间临时换成这个方块的配色
        Color previousActiveBack = activeBackColor;
        Color previousDisabledBack = disabledBackColor;
        Color previousActiveLine = activeLineColor;
        Color previousDisabledLine = disabledLineColor;

        try
        {
            activeBackColor = activeBack;
            disabledBackColor = disabledBack;
            activeLineColor = activeLine;
            disabledLineColor = disabledLine;

            Draw.Rect(shake.X + X, shake.Y + Y, Width, Height, playerHasDreamDash ? activeBack : disabledBack);

            vec2 cameraPosition = camera.Position;

            for (int i = 0; i < particles.Length; i++)
            {
                vec2 position = particles[i].Position + cameraPosition * (0.3f + 0.25f * particles[i].Layer);
                position = PutInside(position);

                if (position.X < X + 2f || position.Y < Y + 2f || position.X >= Right - 2f || position.Y >= Bottom - 2f)
                {
                    continue;
                }

                MTexture texture = particles[i].Layer switch
                {
                    0 => particleTextures[3 - (int)((particles[i].TimeOffset * 4f + animTimer) % 4f)],
                    1 => particleTextures[1 + (int)((particles[i].TimeOffset * 2f + animTimer) % 2f)],
                    _ => particleTextures[2]
                };

                texture.DrawCentered(position + shake, particles[i].Color);
            }

            if (whiteFill > 0f)
            {
                Draw.Rect(X + shake.X, Y + shake.Y, Width, Height * whiteHeight, Color.White * whiteFill);
            }

            if (topWobble)
            {
                WobbleLine(shake + new vec2(X, Y), shake + new vec2(X + Width, Y), 0f);
            }

            if (rightWobble)
            {
                WobbleLine(shake + new vec2(X + Width, Y), shake + new vec2(X + Width, Y + Height), 0.7f);
            }

            if (bottomWobble)
            {
                WobbleLine(shake + new vec2(X + Width, Y + Height), shake + new vec2(X, Y + Height), 1.5f);
            }

            if (leftWobble)
            {
                WobbleLine(shake + new vec2(X, Y + Height), shake + new vec2(X, Y), 2.5f);
            }

            Color cornerColor = playerHasDreamDash ? activeLine : disabledLine;

            Draw.Rect(shake + new vec2(X, Y), 2f, 2f, cornerColor);
            Draw.Rect(shake + new vec2(X + Width - 2f, Y), 2f, 2f, cornerColor);
            Draw.Rect(shake + new vec2(X, Y + Height - 2f), 2f, 2f, cornerColor);
            Draw.Rect(shake + new vec2(X + Width - 2f, Y + Height - 2f), 2f, 2f, cornerColor);
        }
        finally
        {
            activeBackColor = previousActiveBack;
            disabledBackColor = previousDisabledBack;
            activeLineColor = previousActiveLine;
            disabledLineColor = previousDisabledLine;
        }

        Color lineColor = playerHasDreamDash ? activeLine : disabledLine;

        if (state != MovementState.Breaking && canSteer)
        {
            foreach (Image image in body)
            {
                image.Render();
            }
        }

        if (state != MovementState.Breaking)
        {
            foreach (Image image in topButton)
            {
                image.Render();
            }

            foreach (Image image in leftButton)
            {
                image.Render();
            }

            foreach (Image image in rightButton)
            {
                image.Render();
            }
        }

        int index = (int)Math.Floor((0f - angle + MathF.PI * 2f) % (MathF.PI * 2f) / (MathF.PI * 2f) * 8f + 0.5f);
        MTexture arrow = state == MovementState.Breaking ? breakTexture : arrows[Calc.Clamp(index, 0, 7)];
        arrow.DrawCentered(Center + shake, lineColor);

        if (flash > 0f)
        {
            float grow = flash * 4f;
            Draw.Rect(X - grow, Y - grow, Width + grow * 2f, Height + grow * 2f, Color.White * flash);
        }

        Position = renderPosition;
    }

    public override void OnStaticMoverTrigger(StaticMover sm)
    {
        triggered = true;
    }

    public override void MoveHExact(int move)
    {
        if (noSquish != null && ((move < 0 && noSquish.X < X) || (move > 0 && noSquish.X > X)))
        {
            while (move != 0 && noSquish.CollideCheck<Solid>(noSquish.Position + vec2.UnitX * move))
            {
                move -= Math.Sign(move);
            }
        }

        base.MoveHExact(move);
    }

    public override void MoveVExact(int move)
    {
        if (noSquish != null && move < 0 && noSquish.Y <= Y)
        {
            while (move != 0 && noSquish.CollideCheck<Solid>(noSquish.Position + vec2.UnitY * move))
            {
                move -= Math.Sign(move);
            }
        }

        base.MoveVExact(move);
    }

    private static MTexture GetTexture(string name, string fallback)
    {
        return GFX.Game[TextureRoot + name] ?? GFX.Game[fallback];
    }

    private void AddButton(MTexture texture, vec2 position, float rotation, vec2 scale, List<Image> buttons)
    {
        Image image = new(texture)
        {
            Position = position + new vec2(4f, 4f),
            Rotation = rotation,
            Scale = scale
        };
        image.CenterOrigin();
        Add(image);
        buttons.Add(image);
    }

    private IEnumerator Controller()
    {
        while (true)
        {
            triggered = false;
            breakRequested = false;
            state = MovementState.Idling;

            while (!triggered && !HasPlayerRider() && !CollideCheck<Player>())
            {
                yield return null;
            }

            Audio.Play("event:/game/04_cliffside/arrowblock_activate", Position);
            state = MovementState.Moving;
            StartShaking(0.2f);
            ActivateParticles();
            yield return 0.2f;

            targetSpeed = moveSpeed;
            moveSfx.Play("event:/game/04_cliffside/arrowblock_move");
            moveSfx.Param("arrow_stop", 0f);
            StopPlayerRunIntoAnimation = false;

            float crashTimer = crashTime;
            float crashResetTimer = CrashResetTime;
            float crashStartShakingTimer = CrashStartShakingTime;
            float noSteerTimer = NoSteerTime;

            while (true)
            {
                if (canSteer)
                {
                    targetAngle = homeAngle;
                    bool riding = direction is MoveBlock.Directions.Up or MoveBlock.Directions.Down ? HasPlayerClimbing() : HasPlayerOnTop();

                    if (riding && noSteerTimer > 0f)
                    {
                        noSteerTimer -= Engine.DeltaTime;
                    }

                    if (riding)
                    {
                        if (noSteerTimer <= 0f)
                        {
                            targetAngle = direction is MoveBlock.Directions.Left or MoveBlock.Directions.Right
                                ? homeAngle + MathF.PI / 4f * angleSteerSign * Input.MoveY.Value
                                : homeAngle + MathF.PI / 4f * angleSteerSign * Input.MoveX.Value;
                        }
                    }
                    else
                    {
                        noSteerTimer = NoSteerTime;
                    }
                }

                if (Scene.OnInterval(0.02f) && Collidable)
                {
                    MoveParticles();
                }

                speed = Calc.Approach(speed, targetSpeed, Accel * Engine.DeltaTime);
                angle = Calc.Approach(angle, targetAngle, SteerSpeed * Engine.DeltaTime);
                vec2 velocity = Calc.AngleToVector(angle, speed);
                vec2 move = velocity * Engine.DeltaTime;

                bool hit;

                if (direction is MoveBlock.Directions.Left or MoveBlock.Directions.Right)
                {
                    hit = MoveCheck(move.XComp());
                    noSquish = Scene.Tracker.GetEntity<Player>();

                    if (canSteer || noCollideSteer)
                    {
                        MoveCheck(move.YComp());
                    }
                    else
                    {
                        MoveVCollideSolids(move.Y, false);
                    }

                    noSquish = null;
                    LiftSpeed = velocity;

                    if (Scene.OnInterval(0.03f))
                    {
                        if (move.Y > 0f)
                        {
                            ScrapeParticles(vec2.UnitY);
                        }
                        else if (move.Y < 0f)
                        {
                            ScrapeParticles(-vec2.UnitY);
                        }
                    }
                }
                else
                {
                    hit = MoveCheck(move.YComp());
                    noSquish = Scene.Tracker.GetEntity<Player>();

                    if (canSteer || noCollideSteer)
                    {
                        MoveCheck(move.XComp());
                    }
                    else
                    {
                        MoveHCollideSolids(move.X, false);
                    }

                    noSquish = null;
                    LiftSpeed = velocity;

                    if (Scene.OnInterval(0.03f))
                    {
                        if (move.X > 0f)
                        {
                            ScrapeParticles(vec2.UnitX);
                        }
                        else if (move.X < 0f)
                        {
                            ScrapeParticles(-vec2.UnitX);
                        }
                    }

                    if (direction == MoveBlock.Directions.Down && Top > SceneAs<Level>().Bounds.Bottom + 32)
                    {
                        hit = true;
                    }
                }

                if (hit)
                {
                    if (crashTimer >= crashTime)
                    {
                    }
                    moveSfx.Param("arrow_stop", crashTimer > CrashStartShakingTime ? 0.5f : 1f);
                    crashResetTimer = CrashResetTime;

                    if (crashStartShakingTimer < 0f && shakeOnCollision)
                    {
                        StartShaking();
                    }

                    if (crashTimer <= 0f)
                    {
                        break;
                    }

                    crashTimer -= Engine.DeltaTime;
                    crashStartShakingTimer -= Engine.DeltaTime;
                }
                else
                {
                    moveSfx.Param("arrow_stop", 0f);

                    if (crashResetTimer > 0f)
                    {
                        crashResetTimer -= Engine.DeltaTime;
                    }
                    else
                    {
                        StopShaking();
                        crashTimer = crashTime;
                        crashStartShakingTimer = CrashStartShakingTime;
                    }
                }

                Level level = SceneAs<Level>();

                if (breakRequested || Left < level.Bounds.Left || Top < level.Bounds.Top || Right > level.Bounds.Right)
                {
                    break;
                }

                yield return null;
            }

            Audio.Play("event:/game/04_cliffside/arrowblock_break", Position);
            moveSfx.Stop();
            state = MovementState.Breaking;
            speed = targetSpeed = 0f;
            angle = targetAngle = homeAngle;
            StartShaking(0.2f);
            StopPlayerRunIntoAnimation = true;
            yield return 0.2f;

            BreakParticles();

            List<MoveBlock.Debris> debris = new();

            if (!noDebris)
            {
                Color debrisColor = playerHasDreamDash ? activeLine : disabledLine;
                List<MTexture> debrisTextures = GFX.Game.GetAtlasSubtextures(TextureRoot + (playerHasDreamDash ? "debris" : "disabledDebris"));

                for (int x = 0; x < Width; x += 8)
                {
                    for (int y = 0; y < Height; y += 8)
                    {
                        vec2 offset = new(x + 4f, y + 4f);
                        MoveBlock.Debris piece = Engine.Pooler.Create<MoveBlock.Debris>().Init(Position + offset, Center, startPosition + offset);

                        if (debrisTextures.Count > 0)
                        {
                            piece.sprite.Texture = Calc.Random.Choose(debrisTextures);
                        }

                        piece.sprite.Color = debrisColor;
                        debris.Add(piece);
                        Scene.Add(piece);
                    }
                }
            }

            DisableStaticMovers();
            MoveStaticMovers(startPosition - Position);
            Position = startPosition;
            Visible = false;
            Collidable = false;

            float waitTime = Calc.Clamp(regenTime - 0.8f, 0f, float.MaxValue);
            float debrisShakeTime = Calc.Clamp(regenTime - 0.6f, 0f, 0.2f);
            float debrisMoveTime = Calc.Clamp(regenTime, 0f, 0.6f);

            yield return waitTime;

            foreach (MoveBlock.Debris piece in debris)
            {
                piece.StopMoving();
            }

            while (CollideCheck<Actor>() || (IsNoCollide ? CollideCheck<DreamBlock>() : CollideCheck<Solid>()))
            {
                yield return null;
            }

            Collidable = true;
            Audio.Play("event:/game/04_cliffside/arrowblock_reform_begin", debris.Count > 0 ? debris[0].Position : Center);

            foreach (MoveBlock.Debris piece in debris)
            {
                piece.StartShaking();
            }

            yield return debrisShakeTime;

            foreach (MoveBlock.Debris piece in debris)
            {
                piece.ReturnHome(debrisMoveTime + 0.05f);
            }

            yield return debrisMoveTime;

            foreach (MoveBlock.Debris piece in debris)
            {
                piece.RemoveSelf();
            }

            if (oneUse)
            {
                Shatter();
                yield break;
            }

            Audio.Play("event:/game/04_cliffside/arrowblock_reappear", Position);
            Visible = true;
            EnableStaticMovers();
            speed = targetSpeed = 0f;
            angle = targetAngle = homeAngle;
            noSquish = null;
            flash = 1f;
        }
    }

    private bool MoveCheck(vec2 speed)
    {
        if (speed.X != 0f)
        {
            if (!IsNoCollide || CollideCheck<DreamBlock>(Position + speed.XComp()))
            {
                if (MoveHCollideSolids(speed.X, false))
                {
                    for (int i = 1; i <= 3; i++)
                    {
                        for (int j = 1; j >= -1; j -= 2)
                        {
                            vec2 check = new(Math.Sign(speed.X), i * j);

                            if (!CollideCheck<Solid>(Position + check))
                            {
                                MoveVExact(i * j);
                                MoveHExact(Math.Sign(speed.X));
                                return false;
                            }
                        }
                    }

                    return true;
                }
            }
            else
            {
                MoveH(speed.X);
                return false;
            }
        }

        if (speed.Y != 0f)
        {
            if (!IsNoCollide || CollideCheck<DreamBlock>(Position + speed.YComp()))
            {
                if (MoveVCollideSolids(speed.Y, false))
                {
                    for (int i = 1; i <= 3; i++)
                    {
                        for (int j = 1; j >= -1; j -= 2)
                        {
                            vec2 check = new(i * j, Math.Sign(speed.Y));

                            if (!CollideCheck<Solid>(Position + check))
                            {
                                MoveHExact(i * j);
                                MoveVExact(Math.Sign(speed.Y));
                                return false;
                            }
                        }
                    }

                    return true;
                }
            }
            else
            {
                MoveV(speed.Y);
                return false;
            }
        }

        return false;
    }

    private void ActivateParticles()
    {
        bool vertical = direction is MoveBlock.Directions.Up or MoveBlock.Directions.Down;
        bool left = (!canSteer || !vertical) && !CollideCheck<Player>(Position - vec2.UnitX);
        bool right = (!canSteer || !vertical) && !CollideCheck<Player>(Position + vec2.UnitX);
        bool top = (!canSteer || vertical) && !CollideCheck<Player>(Position - vec2.UnitY);

        if (left)
        {
            SceneAs<Level>().ParticlesBG.Emit(MoveBlock.P_Activate, (int)(Height / 2f), CenterLeft, vec2.UnitY * (Height - 4f) * 0.5f, MathF.PI);
        }

        if (right)
        {
            SceneAs<Level>().ParticlesBG.Emit(MoveBlock.P_Activate, (int)(Height / 2f), CenterRight, vec2.UnitY * (Height - 4f) * 0.5f, 0f);
        }

        if (top)
        {
            SceneAs<Level>().ParticlesBG.Emit(MoveBlock.P_Activate, (int)(Width / 2f), TopCenter, vec2.UnitX * (Width - 4f) * 0.5f, -MathF.PI / 2f);
        }

        SceneAs<Level>().ParticlesBG.Emit(MoveBlock.P_Activate, (int)(Width / 2f), BottomCenter, vec2.UnitX * (Width - 4f) * 0.5f, MathF.PI / 2f);
    }

    private void BreakParticles()
    {
        vec2 center = Center;

        for (int x = 0; x < Width; x += 4)
        {
            for (int y = 0; y < Height; y += 4)
            {
                vec2 position = Position + new vec2(2 + x, 2 + y);
                SceneAs<Level>().Particles.Emit(MoveBlock.P_Break, 1, position, vec2.One * 2f, (position - center).Angle());
            }
        }
    }

    private void MoveParticles()
    {
        vec2 position;
        vec2 range;
        float directionAngle;
        float amount;

        if (direction == MoveBlock.Directions.Right)
        {
            position = CenterLeft + vec2.UnitX;
            range = vec2.UnitY * (Height - 4f);
            directionAngle = MathF.PI;
            amount = Height / 32f;
        }
        else if (direction == MoveBlock.Directions.Left)
        {
            position = CenterRight;
            range = vec2.UnitY * (Height - 4f);
            directionAngle = 0f;
            amount = Height / 32f;
        }
        else if (direction == MoveBlock.Directions.Down)
        {
            position = TopCenter + vec2.UnitY;
            range = vec2.UnitX * (Width - 4f);
            directionAngle = -MathF.PI / 2f;
            amount = Width / 32f;
        }
        else
        {
            position = BottomCenter;
            range = vec2.UnitX * (Width - 4f);
            directionAngle = MathF.PI / 2f;
            amount = Width / 32f;
        }

        particleRemainder += amount;
        int count = (int)particleRemainder;
        particleRemainder -= count;
        range *= 0.5f;

        if (count > 0)
        {
            SceneAs<Level>().ParticlesBG.Emit(MoveBlock.P_Move, count, position, range, directionAngle);
        }
    }

    private void ScrapeParticles(vec2 dir)
    {
        bool wasCollidable = Collidable;
        Collidable = false;

        if (dir.X != 0f)
        {
            float x = dir.X > 0f ? Right : Left - 1f;

            for (int i = 0; i < Height; i += 8)
            {
                vec2 position = new(x, Top + 4f + i);

                if (Scene.CollideCheck<Solid>(position))
                {
                    SceneAs<Level>().ParticlesFG.Emit(ZipMover.P_Scrape, position);
                }
            }
        }
        else
        {
            float y = dir.Y > 0f ? Bottom : Top - 1f;

            for (int i = 0; i < Width; i += 8)
            {
                vec2 position = new(Left + 4f + i, y);

                if (Scene.CollideCheck<Solid>(position))
                {
                    SceneAs<Level>().ParticlesFG.Emit(ZipMover.P_Scrape, position);
                }
            }
        }

        Collidable = wasCollidable;
    }

    /// <summary>
    /// 玩家在一次梦境冲刺里的状态
    /// </summary>
    private sealed class DashState
    {
        public float AppliedSpeed;
        public bool Bounced;
        public int InsideFrames;
    }

    private static readonly ConditionalWeakTable<Player, DashState> DashStates = new();

    private static DashState GetDashState(Player player)
    {
        return DashStates.GetOrCreateValue(player);
    }

    private void OnDreamDash(Player player)
    {
        DashState dashState = GetDashState(player);
        dashState.InsideFrames++;

        if (!conserveSpeed && dashState.AppliedSpeed != dashSpeed)
        {
            player.Speed = player.DashDir * Math.Abs(dashSpeed);
            dashState.AppliedSpeed = dashSpeed;
        }

        // 速度为负表示「弹回」：先真的进到方块里，下一帧起才把玩家弹回去
        if (!dashState.Bounced && dashSpeed < 0f && dashState.InsideFrames >= BounceDelayFrames)
        {
            dashState.Bounced = true;
            player.Speed = -player.DashDir * player.Speed.Length();
        }

        // 进块后 0.1 秒内不响应，避免把起手那一下冲刺当成重定向
        if (!allowRedirects || player.dreamDashCanEndTimer > 0f)
        {
            return;
        }

        if (!Input.Dash.Pressed && !Input.CrouchDash.Pressed)
        {
            return;
        }

        vec2 aim = Input.GetAimVector(player.Facing);
        bool sameDirection = aim == player.DashDir;

        if (sameDirection && !allowSameDirectionDash)
        {
            return;
        }

        player.DashDir = aim;
        player.Speed = player.DashDir * player.Speed.Length();
        player.Dashes = Math.Max(0, player.Dashes - 1);
        Audio.Play("event:/char/madeline/dreamblock_enter");

        if (sameDirection)
        {
            player.Speed *= sameDirectionSpeedMultiplier;
            player.DashDir *= Math.Sign(sameDirectionSpeedMultiplier);
        }

        if (player.Speed.X != 0f)
        {
            player.Facing = (Facings)Math.Sign(player.Speed.X);
        }

        Input.Dash.ConsumeBuffer();
        Input.Dash.ConsumePress();
        Input.CrouchDash.ConsumeBuffer();
        Input.CrouchDash.ConsumePress();
    }

    /// <summary>
    /// 一次性块：碎成梦境粒子后移除
    /// </summary>
    private void Shatter()
    {
        if (shattering)
        {
            return;
        }

        shattering = true;

        if (Scene is not Level level)
        {
            RemoveSelf();
            return;
        }

        Audio.Play("event:/game/04_cliffside/arrowblock_break", Position);
        moveSfx.Stop();
        level.Shake(0.3f);

        vec2 camera = level.Camera.Position;

        for (int i = 0; i < particles.Length; i++)
        {
            vec2 position = particles[i].Position + camera * (0.3f + 0.25f * particles[i].Layer);
            position = PutInside(position);

            ParticleType type = new(Lightning.P_Shatter)
            {
                ColorMode = ParticleType.ColorModes.Fade,
                Color = particles[i].Color,
                Color2 = Color.Lerp(particles[i].Color, Color.White, 0.6f),
                Source = particleTextures[2],
                Direction = (position - Center).Angle()
            };

            level.ParticlesFG.Emit(type, 1, position, vec2.One * 3f);
        }

        Visible = false;
        Collidable = false;
        DisableStaticMovers();
        Add(new Coroutine(ShatterEnd()));
    }

    private IEnumerator ShatterEnd()
    {
        yield return 0.3f;
        RemoveSelf();
    }

    [SelectLoad]
    private static void Load()
    {
        On.Celeste.Player.DreamDashBegin += PlayerDreamDashBegin;
        On.Celeste.Player.DreamDashUpdate += PlayerDreamDashUpdate;
        On.Celeste.Player.DreamDashEnd += PlayerDreamDashEnd;
        On.Celeste.DreamBlock.OneUseDestroy += DreamBlockOneUseDestroy;
    }

    [SelectUnload]
    private static void Unload()
    {
        On.Celeste.Player.DreamDashBegin -= PlayerDreamDashBegin;
        On.Celeste.Player.DreamDashUpdate -= PlayerDreamDashUpdate;
        On.Celeste.Player.DreamDashEnd -= PlayerDreamDashEnd;
        On.Celeste.DreamBlock.OneUseDestroy -= DreamBlockOneUseDestroy;
    }

    private static void PlayerDreamDashEnd(On.Celeste.Player.orig_DreamDashEnd orig, Player self)
    {
        DashState dashState = GetDashState(self);
        dashState.AppliedSpeed = 0f;
        dashState.Bounced = false;
        dashState.InsideFrames = 0;
        orig(self);
    }

    /// <summary>
    /// 进块时套用本块的冲刺速度；保留速度时沿用进块前的速度
    /// </summary>
    private static void PlayerDreamDashBegin(On.Celeste.Player.orig_DreamDashBegin orig, Player player)
    {
        vec2 previousSpeed = player.Speed;
        orig(player);

        if (player.dreamBlock is not SampleDreamMoveBlock block)
        {
            return;
        }

        player.Speed = block.conserveSpeed
            ? previousSpeed * Math.Sign(block.dashSpeed)
            : player.DashDir * Math.Abs(block.dashSpeed);

        DashState dashState = GetDashState(player);
        dashState.AppliedSpeed = block.dashSpeed;
        dashState.Bounced = false;
        dashState.InsideFrames = 0;
    }

    private static int PlayerDreamDashUpdate(On.Celeste.Player.orig_DreamDashUpdate orig, Player self)
    {
        SampleDreamMoveBlock block = self.dreamBlock as SampleDreamMoveBlock ?? self.CollideFirst<SampleDreamMoveBlock>();
        block?.OnDreamDash(self);
        return orig(self);
    }

    /// <summary>
    /// 一次性块被玩家离开时改为碎裂，而不是原版那样直接消失
    /// </summary>
    private static void DreamBlockOneUseDestroy(On.Celeste.DreamBlock.orig_OneUseDestroy orig, DreamBlock self)
    {
        if (self is SampleDreamMoveBlock { Collidable: true, shattering: false } block)
        {
            block.Shatter();
            return;
        }

        orig(self);
    }
}
