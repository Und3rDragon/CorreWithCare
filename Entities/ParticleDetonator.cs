using System;
using System.Collections.Generic;
using System.Linq;
using Celeste.Mod.Entities;
using CorreWithCare.Components.StateListeners;
using CorreWithCare.Core;
using CorreWithCare.Utils;
using Microsoft.Xna.Framework;
using Monocle;

namespace CorreWithCare.Entities;

/// <summary>
/// 定点粒子爆炸器：flag 由关变开时从实体位置爆出一批粒子，flag 再次触发可重复使用。
/// </summary>
[CustomEntity("CorreWithCare/ParticleDetonator")]
[exa.Credits("limia for FemtoHelper Particle Emitter codes")]
public class ParticleDetonator : BaseEntity
{
    // 旋转零点，0 度即贴图源文件方向
    private const float RotationOffset = 0f;

    // 配置
    private readonly string flag;
    private readonly float minSpeed;
    private readonly float maxSpeed;
    private readonly float minDeceleration;
    private readonly float maxDeceleration;
    private readonly float minExplodeRange;
    private readonly float maxExplodeRange;
    private readonly float minAfterReleaseAccelerationX;
    private readonly float maxAfterReleaseAccelerationX;
    private readonly float minAfterReleaseAccelerationY;
    private readonly float maxAfterReleaseAccelerationY;
    private readonly int particleCount;
    private readonly float minAppearTime;
    private readonly float maxAppearTime;
    private readonly float minFadeTime;
    private readonly float maxFadeTime;
    private readonly float minExistTime;
    private readonly float maxExistTime;
    private readonly float minParticleRotation;
    private readonly float maxParticleRotation;
    private readonly float minRotateSpeed;
    private readonly float maxRotateSpeed;
    private readonly float minFrameRate;
    private readonly float maxFrameRate;
    private readonly ccolor[] particleColors;

    // 渲染
    private readonly MTexture[] frames;

    // 运行时状态
    private readonly DetonatorParticle[] particles;

    public ParticleDetonator(EntityData data, vec2 offset) : base(data, offset)
    {
        flag = data.Attr("flag", "flag");
        minSpeed = data.Float("minSpeed", 19f);
        maxSpeed = data.Float("maxSpeed", 21f);
        minDeceleration = data.Float("minDeceleration", 1.5f);
        maxDeceleration = data.Float("maxDeceleration", 2f);
        minExplodeRange = data.Float("minExplodeRange", -180f);
        maxExplodeRange = data.Float("maxExplodeRange", 180f);
        minAfterReleaseAccelerationX = data.Float("minAfterReleaseAccelerationX", 0f);
        maxAfterReleaseAccelerationX = data.Float("maxAfterReleaseAccelerationX", 0f);
        minAfterReleaseAccelerationY = data.Float("minAfterReleaseAccelerationY", 0f);
        maxAfterReleaseAccelerationY = data.Float("maxAfterReleaseAccelerationY", 0f);
        particleCount = Math.Max(0, data.Int("particleCount", 24));
        minAppearTime = data.Float("minAppearTime", 0.05f);
        maxAppearTime = data.Float("maxAppearTime", 0.1f);
        minFadeTime = data.Float("minFadeTime", 0.2f);
        maxFadeTime = data.Float("maxFadeTime", 0.25f);
        minExistTime = data.Float("minExistTime", 1f);
        maxExistTime = data.Float("maxExistTime", 1.5f);
        minParticleRotation = data.Float("minParticleRotation", -30f);
        maxParticleRotation = data.Float("maxParticleRotation", 30f);
        minRotateSpeed = data.Float("minRotateSpeed", -30f);
        maxRotateSpeed = data.Float("maxRotateSpeed", 30f);
        minFrameRate = data.Float("minFrameRate", 12f);
        maxFrameRate = data.Float("maxFrameRate", 12f);

        particleColors = data.Attr("particleColors", "FFFFFFFF")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(hex => hex.PackColor())
            .ToArray();

        if (particleColors.Length == 0)
        {
            particleColors = new[] { Color.White.PackColor() };
        }

        frames = LoadFrames(data.Attr("particleDirectory", "particles/feather"));
        Depth = data.Int("depth", 0);

        // 每颗粒子先随机好参数，等 flag 开启时才播放
        particles = new DetonatorParticle[particleCount];
        for (int i = 0; i < particles.Length; i++)
        {
            particles[i] = new DetonatorParticle();
            particles[i].Reset(this);
        }

        listener = new(flag, false);
        listener.onEnable += Detonate;
        Add(listener);
    }

    public FlagListener listener;

    // 从材质路径取图：单张图返回单帧，按序号命名（如 00/01/02）则为序列帧
    private static MTexture[] LoadFrames(string path)
    {
        List<MTexture> loaded = GFX.Game.GetAtlasSubtextures(path);

        if (loaded.Count == 0)
        {
            return new[] { GFX.Game["particles/feather"] };
        }

        return loaded.ToArray();
    }

    public override void Update()
    {
        base.Update();

        float deltaTime = Engine.DeltaTime;

        for (int i = 0; i < particles.Length; i++)
        {
            particles[i].Update(deltaTime);
        }
    }

    public override void Render()
    {
        base.Render();

        if (frames.Length == 0)
        {
            return;
        }

        for (int i = 0; i < particles.Length; i++)
        {
            DetonatorParticle particle = particles[i];

            if (!particle.Active)
            {
                continue;
            }

            MTexture frame = frames[particle.FrameIndex(frames.Length, particle.FrameRate)];
            frame.DrawCentered(particle.Position, particle.Color * particle.Alpha, 1f, particle.Rotation);
        }
    }

    // 从实体位置播放一次爆炸，每次触发都重新随机粒子
    public void Detonate()
    {
        for (int i = 0; i < particles.Length; i++)
        {
            particles[i].Reset(this);
            particles[i].Activate(this);
        }
    }

    public class DetonatorParticle
    {
        public vec2 Position;
        public vec2 Direction;
        public vec2 Acceleration;
        public vec2 ExtraVelocity;
        public float Speed;
        public float Deceleration;
        public float AppearTime;
        public float ExistTime;
        public float FadeTime;
        public float Rotation;
        public float RotateSpeed;
        public float FrameRate;
        public Color Color;
        public float Timer;
        public bool Active;

        public float Alpha
        {
            get
            {
                if (AppearTime > 0f && Timer < AppearTime)
                {
                    return Timer / AppearTime;
                }

                float fadeStart = AppearTime + ExistTime;

                if (Timer < fadeStart)
                {
                    return 1f;
                }

                if (FadeTime <= 0f)
                {
                    return 0f;
                }

                return Math.Clamp(1f - (Timer - fadeStart) / FadeTime, 0f, 1f);
            }
        }

        public void Reset(ParticleDetonator owner)
        {
            // 发射方向以正上方为 0 度，角度增大顺时针
            float directionDegrees = Calc.Random.Range(owner.minExplodeRange, owner.maxExplodeRange) - 90f;
            Direction = Calc.AngleToVector(directionDegrees.ToRadians(), 1f);
            Speed = Calc.Random.Range(owner.minSpeed, owner.maxSpeed);
            Deceleration = Calc.Random.Range(owner.minDeceleration, owner.maxDeceleration);
            Acceleration = new vec2(
                Calc.Random.Range(owner.minAfterReleaseAccelerationX, owner.maxAfterReleaseAccelerationX),
                Calc.Random.Range(owner.minAfterReleaseAccelerationY, owner.maxAfterReleaseAccelerationY));
            AppearTime = Calc.Random.Range(owner.minAppearTime, owner.maxAppearTime);
            ExistTime = Calc.Random.Range(owner.minExistTime, owner.maxExistTime);
            FadeTime = Calc.Random.Range(owner.minFadeTime, owner.maxFadeTime);
            Rotation = (Calc.Random.Range(owner.minParticleRotation, owner.maxParticleRotation) + RotationOffset).ToRadians();
            RotateSpeed = Calc.Random.Range(owner.minRotateSpeed, owner.maxRotateSpeed).ToRadians();
            FrameRate = Calc.Random.Range(owner.minFrameRate, owner.maxFrameRate);
            Color = owner.particleColors[Calc.Random.Next(owner.particleColors.Length)].Parsed();
            Position = owner.Center;
            Timer = 0f;
            Active = false;
        }

        public void Activate(ParticleDetonator owner)
        {
            Position = owner.Center;
            ExtraVelocity = vec2.Zero;
            Timer = 0f;
            Active = true;
        }

        public void Update(float deltaTime)
        {
            if (!Active)
            {
                return;
            }

            Timer += deltaTime;

            if (Timer >= AppearTime + ExistTime + FadeTime)
            {
                Active = false;
                return;
            }

            Speed = Math.Max(0f, Speed - Deceleration * deltaTime);
            ExtraVelocity += Acceleration * deltaTime;
            Position += (Direction * Speed + ExtraVelocity) * deltaTime;
            Rotation += RotateSpeed * deltaTime;
        }

        public int FrameIndex(int count, float frameRate)
        {
            if (count <= 1 || frameRate <= 0f)
            {
                return 0;
            }

            return (int)(Timer * frameRate) % count;
        }
    }
}
