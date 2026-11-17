using System;
using System.Collections;
using Celeste.Mod.Entities;
using CorreWithCare.Core.SparkyHelper;
using CorreWithCare.Utils;

namespace CorreWithCare.Entities.SparkyHelper;

/// <summary>
/// 拾取后增加爆炸次数的补给点，外观与重生节奏对齐原版 Refill。
/// </summary>
[Tracked(false)]
[CustomEntity("SparkyHelper/BulbRefill")]
public class BulbRefill : Entity
{
    public enum WaveMode
    {
        None,
        Vertical,
        Horizontal,
        ForwardSlash,
        BackSlash,
        Clockwise,
        CounterClockwise
    }

    private const string DefaultSpriteTag = "SparkyHelper_BulbRefill";

    private const string DefaultTouchSound = "event:/game/general/diamond_touch";

    private const string DefaultRespawnSound = "event:/game/general/diamond_return";

    private const string OutlineTexturePath = "objects/refill/outline";

    private const float PickupFreeze = 3f / 60f;

    protected Sprite sprite;

    protected Sprite flash;

    protected Image outline;

    protected Vector2 centerPosition;

    protected Level level;

    protected BloomPoint bloomPoint;

    protected VertexLight vertexLight;

    protected Vector2 waveMoveOffset;

    protected Color particleShatterColor1;

    protected Color particleRegenColor1;

    private Color spriteColor;

    private Color outlineColor;

    private int outlineWidth;

    private float respawnTime;

    private bool onlyOnce;

    private int bulbDashes;

    private float bloomAlpha;

    private float bloomRadius;

    private float waveFrequency;

    private float waveRadius;

    private WaveMode waveMode;

    private Color particleShatterColor2;

    private Color particleRegenColor2;

    private Color particleGlowColor1;

    private Color particleGlowColor2;

    private string touchSound;

    private string respawnSound;

    private ParticleType particleShatter;

    private ParticleType particleRegen;

    private ParticleType particleGlow;

    private Wiggler wiggler;

    private SineWave sineWave;

    private float respawnTimer;

    private float rotateCounter;

    private float rotateSpriteCenterOffset;

    /// <summary>
    /// 由地图数据创建一个补给点。
    /// </summary>
    public BulbRefill(EntityData data, Vector2 offset) : base(data.Position + offset)
    {
        spriteColor = ParseColor(data.Attr("spriteColor", "ffffff"), Color.White);
        outlineColor = ParseColor(data.Attr("outlineColor", "000000"), Color.Black);
        outlineWidth = data.Int("outlineWidth", 1);
        bloomAlpha = data.Float("bloomAlpha", 0.8f);
        bloomRadius = data.Float("bloomRadius", 16f);
        waveFrequency = data.Float("waveFrequency", 0.6f);
        waveRadius = data.Float("waveRadius", 2f);
        waveMode = ParseWaveMode(data.Attr("waveMode", "Vertical"));

        respawnTime = data.Float("respawnTime", 2.5f);
        if (respawnTime <= 0f)
        {
            respawnTime = Engine.DeltaTime;
        }

        onlyOnce = data.Bool("onlyOnce", false);

        bulbDashes = data.Int("bulbDashes", 1);

        particleShatterColor1 = ParseColor(data.Attr("particleShatterColor1", "d3ffd4"), Calc.HexToColor("d3ffd4"));
        particleShatterColor2 = ParseColor(data.Attr("particleShatterColor2", "d3ffd4"), Calc.HexToColor("d3ffd4"));
        particleRegenColor1 = ParseColor(data.Attr("particleRegenColor1", "a5fff7"), Calc.HexToColor("a5fff7"));
        particleRegenColor2 = ParseColor(data.Attr("particleRegenColor2", "a5fff7"), Calc.HexToColor("a5fff7"));
        particleGlowColor1 = ParseColor(data.Attr("particleGlowColor1", "a5fff7"), Calc.HexToColor("a5fff7"));
        particleGlowColor2 = ParseColor(data.Attr("particleGlowColor2", "a5fff7"), Calc.HexToColor("a5fff7"));

        touchSound = data.Attr("touchSound", "");
        respawnSound = data.Attr("respawnSound", "");

        Depth = data.Int("depth", -100);
        Collider = new Hitbox(16f, 16f, -8f, -8f);
        Add(new PlayerCollider(OnPlayer));

        centerPosition = Position;

        SetupSprite(data.Attr("sprite", DefaultSpriteTag));
    }

    private void SetupSprite(string spriteTag)
    {
        particleShatter = new ParticleType(global::Celeste.Refill.P_Shatter)
        {
            Color = particleShatterColor1,
            Color2 = particleShatterColor2
        };
        particleRegen = new ParticleType(global::Celeste.Refill.P_Regen)
        {
            Color = particleRegenColor1,
            Color2 = particleRegenColor2
        };
        particleGlow = new ParticleType(global::Celeste.Refill.P_Glow)
        {
            Color = particleGlowColor1,
            Color2 = particleGlowColor2
        };

        MTexture outlineTexture = GFX.Game[OutlineTexturePath];
        if (outlineTexture != null)
        {
            Add(outline = new Image(outlineTexture));
            outline.CenterOrigin();
            outline.Visible = false;
        }

        Add(sprite = SafeCreateSprite(spriteTag));
        sprite.Color = spriteColor;
        sprite.CenterOrigin();
        sprite.Play("idle", false, false);

        Add(flash = SafeCreateSprite(spriteTag));
        flash.CenterOrigin();
        flash.Visible = false;
        flash.OnFinish = (s) =>
        {
            flash.Visible = false;
        };

        rotateSpriteCenterOffset = sprite.Width / 2f + sprite.Width / 4f;

        Add(wiggler = Wiggler.Create(1f, 4f, delegate (float v)
        {
            sprite.Scale = flash.Scale = Vector2.One * (1f + v * 0.02f);
        }, false, false));

        Add(new MirrorReflection());
        Add(bloomPoint = new BloomPoint(bloomAlpha, bloomRadius));
        Add(vertexLight = new VertexLight(Color.White, 1f, 16, 48));
        Add(sineWave = new SineWave(waveFrequency, 0f));

        if (waveMode != WaveMode.None)
        {
            waveMoveOffset = Vector2.One;
            sineWave.Randomize();
            WaveMove();
        }
        else
        {
            Remove(sineWave);
        }
    }

    protected static Sprite SafeCreateSprite(string tag)
    {
        Sprite created = GFX.SpriteBank.Create(string.IsNullOrWhiteSpace(tag) ? DefaultSpriteTag : tag);
        
        if (created == null)
        {
            created = GFX.SpriteBank.Create(DefaultSpriteTag);
        }

        return created;
    }

    /// <summary>
    /// 解析 "RRGGBB" 或 "RRGGBBAA" 形式的颜色，失败时使用备用颜色。
    /// </summary>
    protected static Color ParseColor(string hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return fallback;
        }

        hex = hex.Trim().TrimStart('#');

        try
        {
            if (hex.Length == 6)
            {
                return new Color(
                    Convert.ToInt32(hex.Substring(0, 2), 16),
                    Convert.ToInt32(hex.Substring(2, 2), 16),
                    Convert.ToInt32(hex.Substring(4, 2), 16));
            }

            if (hex.Length == 8)
            {
                return new Color(
                    Convert.ToInt32(hex.Substring(0, 2), 16),
                    Convert.ToInt32(hex.Substring(2, 2), 16),
                    Convert.ToInt32(hex.Substring(4, 2), 16),
                    Convert.ToInt32(hex.Substring(6, 2), 16));
            }
        }
        catch (Exception ex)
        {
            Log.Warn($"invalid color \"{hex}\": {ex.Message}");
        }

        return fallback;
    }

    private static WaveMode ParseWaveMode(string value)
    {
        return Enum.TryParse(value, true, out WaveMode mode) ? mode : WaveMode.Vertical;
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);

        level = SceneAs<Level>();
    }

    public override void Update()
    {
        base.Update();

        if (respawnTimer > 0f)
        {
            respawnTimer -= Engine.DeltaTime;
        }

        if (respawnTimer <= 0f)
        {
            Respawn();

            if (Scene.OnInterval(0.1f))
            {
                level.ParticlesFG.Emit(particleGlow, 1, centerPosition, Vector2.One * 5f);
            }
        }

        if (waveMode != WaveMode.None)
        {
            WaveMove();
        }

        vertexLight.Alpha = Calc.Approach(vertexLight.Alpha, sprite.Visible ? 1f : 0f, 4f * Engine.DeltaTime);
        bloomPoint.Alpha = vertexLight.Alpha * 0.8f;

        if (Scene.OnInterval(2f) && sprite.Visible)
        {
            flash.Play("flash", true, false);
            flash.Visible = true;
        }
    }

    public override void Render()
    {
        if (sprite.Visible)
        {
            sprite.DrawOutline(outlineColor, outlineWidth);
        }

        base.Render();

        RenderAfter(respawnTimer);
    }

    protected virtual void RenderAfter(float respawnTimer)
    {
    }

    private void OnPlayer(Player player)
    {
        //SparkyHelperSession session = SparkyHelperModule.Session;
        //if (session == null || session.BulbDashes > 0)
        //{
        //    return;
        //}

        //session.BulbDashes += bulbDashes;

        Session session = SceneAs<Level>().Session;
        if(session == null || session.GetCounter(BulbExplosion.CounterName) > 0)
        {
            return;
        }

        session.SetCounter(BulbExplosion.CounterName,
            session.GetCounter(BulbExplosion.CounterName) + bulbDashes);

        Audio.Play(string.IsNullOrWhiteSpace(touchSound) ? DefaultTouchSound : touchSound, centerPosition);
        Input.Rumble(RumbleStrength.Medium, RumbleLength.Medium);

        Collidable = false;
        Celeste.Celeste.Freeze(PickupFreeze);

        Add(new Coroutine(RefillRoutine(player)));

        respawnTimer = respawnTime;
    }

    private IEnumerator RefillRoutine(Player player)
    {
        yield return null;

        level.Shake(0.3f);
        sprite.Visible = false;
        flash.Visible = false;

        if (!onlyOnce && outline != null)
        {
            outline.Visible = true;
        }

        yield return 0.05f;

        float num = player.Speed.Angle();
        level.ParticlesFG.Emit(particleShatter, 5, centerPosition, Vector2.One * 4f, num - 1.5707964f);
        level.ParticlesFG.Emit(particleShatter, 5, centerPosition, Vector2.One * 4f, num + 1.5707964f);
        SlashFx.Burst(centerPosition, num);

        if (onlyOnce)
        {
            RemoveSelf();
        }
    }

    private void Respawn()
    {
        if (Collidable)
        {
            return;
        }

        Collidable = true;
        sprite.Visible = true;
        flash.Visible = false;

        if (outline != null)
        {
            outline.Visible = false;
        }

        wiggler.Start();

        Audio.Play(string.IsNullOrWhiteSpace(respawnSound) ? DefaultRespawnSound : respawnSound, centerPosition);
        level.ParticlesFG.Emit(particleRegen, 16, centerPosition, Vector2.One * waveRadius);
    }

    private void WaveMove()
    {
        float xPosition = bloomPoint.X;
        float yPosition = bloomPoint.Y;
        float waveValue = sineWave.Value * waveRadius;

        switch (waveMode)
        {
            case WaveMode.Vertical:
                yPosition = waveValue + waveMoveOffset.Y;
                break;
            case WaveMode.Horizontal:
                xPosition = waveValue + waveMoveOffset.X;
                break;
            case WaveMode.ForwardSlash:
                xPosition = -waveValue + waveMoveOffset.X;
                yPosition = waveValue + waveMoveOffset.Y;
                break;
            case WaveMode.BackSlash:
                xPosition = waveValue + waveMoveOffset.X;
                yPosition = waveValue + waveMoveOffset.Y;
                break;
            case WaveMode.Clockwise:
            case WaveMode.CounterClockwise:
                rotateCounter += waveFrequency * Engine.DeltaTime * (waveMode == WaveMode.Clockwise ? -2f : 2f);
                if (rotateCounter >= 4f)
                {
                    rotateCounter = 0f;
                }

                double radian = (rotateCounter / 180.0) * (270 + rotateSpriteCenterOffset);
                xPosition = (float)(waveRadius * Math.Sin(radian)) + waveMoveOffset.X;
                yPosition = (float)(waveRadius * Math.Cos(radian)) + waveMoveOffset.Y;
                break;
            default:
                return;
        }

        flash.X = sprite.X = bloomPoint.X = xPosition;
        flash.Y = sprite.Y = bloomPoint.Y = yPosition;
    }
}
