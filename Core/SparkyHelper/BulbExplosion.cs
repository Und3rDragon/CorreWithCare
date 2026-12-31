using System;
using System.Collections;
using System.Reflection;
using CorreWithCare.Entities.SparkyHelper;
using CorreWithCare.Utils;
using MonoMod.Utils;

namespace CorreWithCare.Core.SparkyHelper;

/// <summary>
/// 爆炸能力核心：消耗一次 BulbDashes 后把玩家朝指定方向高速弹射，
/// 并激活爆炸范围内的冲刺开关与可触发平台。
/// </summary>
[exa.Credits("ricky06 for original codes")]
public static class BulbExplosion
{
    /// <summary>
    /// 玩家「爆炸弹射」自定义状态的编号，由 Module 在 Player 构造时注册。
    /// </summary>
    public static int ExplosionState;

    private static readonly Entity Probe = new Entity(Vector2.Zero) { Collider = new Circle(40f) };

    private static float explodeBufferTime;

    private static readonly string BlastSoundEvent = "event:/new_content/game/10_farewell/puffer_splode";

    public static string CounterName = "SparkyHelper_BulbDashes";

    public static void TriggerExplosion(Player player)
    {
        if (player == null)
        {
            return;
        }

        Vector2 offset = GetExplosionOffset(player, new Vector2(Input.MoveX.Value, Input.MoveY.Value));
        Explode(player, player.Center + offset);
    }

    private static void Explode(Player player, Vector2 origin)
    {
        int dashes = player.Dashes;
        float stamina = player.Stamina;

        Celeste.Celeste.Freeze(0.1f);
        player.Add(new Coroutine(ExplodeLaunch(player, true, false)));
        TriggerNearby(player.Scene as Level, origin);
        BulbBlast.SpawnExplosion(origin);
        player.Dashes = dashes;
        player.Stamina = stamina;
        new DynData<Player>(player).Set("dashCooldownTimer", 0f);

        Level level = player.SceneAs<Level>();
        level.Shake(0.3f);
        level.Displacement.AddBurst(origin, 0.4f, 12f, 36f, 0.1f);
        level.Displacement.AddBurst(origin, 0.4f, 24f, 48f, 0.1f);
        level.Displacement.AddBurst(origin, 0.4f, 36f, 60f, 0.1f);
        Audio.Play(BlastSoundEvent, origin);
    }

    private static Vector2 GetExplosionOffset(Player player, Vector2 moveVector)
    {
        Vector2 offset = Vector2.Zero;
        if (moveVector.X == 0f && moveVector.Y == 0f)
        {
            offset = new Vector2(player.Facing == Facings.Right ? 1f : -1f, 0f);
        }

        if (moveVector.X != 0f)
        {
            offset.X = moveVector.X;
        }
        else
        {
            offset.Y = moveVector.Y;
        }

        return offset != Vector2.Zero ? -1f * offset : Vector2.Zero;
    }

    public static void LaunchBegin()
    {
        Player player = Engine.Scene.Tracker.GetEntity<Player>();
        if (player != null)
        {
            new DynData<Player>(player).Set("launched", true);
        }
    }

    public static int LaunchUpdate()
    {
        Player player = Engine.Scene.Tracker.GetEntity<Player>();
        if (player == null)
        {
            return Player.StNormal;
        }

        DynData<Player> playerData = new DynData<Player>(player);

        float? approachX = playerData.Get<float?>("launchApproachX");
        if (approachX != null)
        {
            player.MoveTowardsX(approachX.Value, 60f * Engine.DeltaTime, null);
        }

        if (player.CanDash)
        {
            return player.StartDash();
        }

        if (player.Speed.Y < 0f)
        {
            player.Speed.Y = Calc.Approach(player.Speed.Y, 160f, 450f * Engine.DeltaTime);
        }
        else
        {
            player.Speed.Y = Calc.Approach(player.Speed.Y, 160f, 225f * Engine.DeltaTime);
        }

        player.Speed.X = Calc.Approach(player.Speed.X, 0f, 200f * Engine.DeltaTime);

        if (player.Speed.Length() < 220f || (player.OnGround(1) && Input.Jump.Pressed))
        {
            return Player.StNormal;
        }

        return ExplosionState;
    }

    private static IEnumerator ExplodeLaunch(Player player, bool snapUp, bool sidesOnly)
    {
        explodeBufferTime = 0.08f;

        while (player != null && player.StateMachine.State == Player.StDreamDash && explodeBufferTime >= 0f)
        {
            yield return null;
        }

        if (player == null || player.StateMachine.State == Player.StDreamDash
            || player.StateMachine.State == Player.StCassetteFly || player.StateMachine.State == Player.StDummy)
        {
            yield break;
        }

        Vector2 prePlayerSpeed = player.Speed;
        player.Speed = Vector2.Zero;
        player.Speed = prePlayerSpeed;

        DynData<Player> playerData = new DynData<Player>(player);
        Input.Rumble((RumbleStrength)2, (RumbleLength)1);

        Vector2 from = player.Center + GetExplosionOffset(player, new Vector2(Input.MoveX.Value, Input.MoveY.Value));
        playerData.Set<float?>("launchApproachX", null);

        Vector2 direction = Calc.SafeNormalize(player.Center - from, -Vector2.UnitY);
        float upDot = Vector2.Dot(direction, Vector2.UnitY);

        if (snapUp && upDot <= -0.7f)
        {
            direction.X = 0f;
            direction.Y = -1f;
        }
        else if (upDot <= 0.65f && upDot >= -0.55f)
        {
            direction.Y = 0f;
            direction.X = (float)Math.Sign(direction.X);
        }

        if (sidesOnly && direction.X != 0f)
        {
            direction.Y = 0f;
            direction.X = (float)Math.Sign(direction.X);
        }

        player.Speed = 280f * direction;
        if (player.Speed.Y <= 50f)
        {
            player.Speed.Y = Math.Min(-150f, player.Speed.Y);
            player.AutoJump = true;
        }

        if (player.Speed.X != 0f)
        {
            playerData.Set("explodeLaunchBoostTimer", 0f);
            player.Speed.X *= 1.2f;
        }

        SlashFx.Burst(player.Center, Calc.Angle(player.Speed));
        player.StateMachine.State = ExplosionState;
        yield return null;
    }

    private static void TriggerNearby(Level level, Vector2 origin)
    {
        if (level == null)
        {
            return;
        }

        Probe.Position = origin;

        foreach (Entity entity in level.Entities)
        {
            if (!Collide.Check(Probe, entity))
            {
                continue;
            }

            if (entity is PresentBox presentBox)
            {
                presentBox.Explode();
                continue;
            }

            if (entity.GetType().IsSubclassOf(typeof(DashSwitch)))
            {
                DashSwitch dashSwitch = (DashSwitch)entity;
                DynData<DashSwitch> switchData = new DynData<DashSwitch>(dashSwitch);
                Vector2 direction = Vector2.Zero;

                switch ((int)switchData.Get<DashSwitch.Sides>("side"))
                {
                    case 0:
                        direction = -Vector2.UnitY;
                        break;
                    case 1:
                        direction = Vector2.UnitY;
                        break;
                    case 2:
                        direction = -Vector2.UnitX;
                        break;
                    case 3:
                        direction = Vector2.UnitX;
                        break;
                }

                try
                {
                    dashSwitch.OnDashCollide?.Invoke(null, direction);
                }
                catch (Exception ex)
                {
                    Log.Error(ex.ToString());
                }
            }
            else if (entity.GetType().IsSubclassOf(typeof(Platform)))
            {
                try
                {
                    MethodInfo method = entity.GetType().GetMethod("Switch", new Type[] { typeof(Vector2) });
                    if (method != null)
                    {
                        method.Invoke(entity, new object[] { Calc.SafeNormalize(origin - entity.Position) });
                    }
                    else
                    {
                        ((Platform)entity).OnStaticMoverTrigger(null);
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex.ToString());
                }
            }
        }
    }
}
