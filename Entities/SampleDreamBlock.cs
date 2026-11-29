using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Celeste;
using Celeste.Mod.Entities;
using CorreWithCare.Utils;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod.Utils;
using static CorreWithCare.Core.ExtendedAttributes;

namespace CorreWithCare.Entities;

/// <summary>
/// 可配置的梦块。
/// 支持自定义配色、冲刺速度、重定向，可与相邻的同类梦块连接成组，
/// 也可选择自己下落或悬浮。
/// </summary>
[exa.Credits("JaThePlayer for FrostHelper source codes", 
    "CommunalHelper Team for Communal Helper source codes")]
[exa.Note("Groupping Logic from Chronia Helper, but the entity is based on Dream Block",
    "Unable to change the base directly")]
[TrackedAs(typeof(DreamBlock))]
[Tracked]
[CustomEntity("CorreWithCare/SampleDreamBlock")]
public class SampleDreamBlock : DreamBlock
{
    #region 钩子

    [SelectLoad]
    public static void Load()
    {
        On.Celeste.Player.DreamDashBegin += PlayerDreamDashBegin;
        On.Celeste.Player.DreamDashUpdate += PlayerDreamDashUpdate;
        On.Celeste.Player.DreamDashEnd += PlayerDreamDashEnd;
        On.Celeste.DreamBlock.OneUseDestroy += DreamBlockOneUseDestroy;
    }

    [SelectUnload]
    public static void Unload()
    {
        On.Celeste.Player.DreamDashBegin -= PlayerDreamDashBegin;
        On.Celeste.Player.DreamDashUpdate -= PlayerDreamDashUpdate;
        On.Celeste.Player.DreamDashEnd -= PlayerDreamDashEnd;
        On.Celeste.DreamBlock.OneUseDestroy -= DreamBlockOneUseDestroy;
    }

    private static void PlayerDreamDashBegin(On.Celeste.Player.orig_DreamDashBegin orig, Player player)
    {
        Vector2 previousSpeed = player.Speed;
        orig(player);

        if (player.dreamBlock is not SampleDreamBlock block)
        {
            return;
        }

        player.Speed = block.conserveSpeed
            ? previousSpeed * Math.Sign(block.dashSpeed)
            : player.DashDir * Math.Abs(block.dashSpeed);

        DynamicData.For(player).Set("cwcDreamDashSpeed", block.dashSpeed);
    }

    private static int PlayerDreamDashUpdate(On.Celeste.Player.orig_DreamDashUpdate orig, Player player)
    {
        SampleDreamBlock block = player.dreamBlock as SampleDreamBlock ?? player.CollideFirst<SampleDreamBlock>();

        if (block != null)
        {
            DynamicData data = DynamicData.For(player);

            if (!block.conserveSpeed
                && data.TryGet<float>("cwcDreamDashSpeed", out float lastSpeed)
                && lastSpeed != block.dashSpeed)
            {
                player.Speed = player.DashDir * block.dashSpeed;
                data.Set("cwcDreamDashSpeed", block.dashSpeed);
            }

            if (block.featherMode)
            {
                block.HandleFeatherSteer(player);
            }
            else
            {
                block.HandleRedirect(player);
            }
        }

        return orig(player);
    }

    private static void PlayerDreamDashEnd(On.Celeste.Player.orig_DreamDashEnd orig, Player player)
    {
        DynamicData.For(player).Set("cwcDreamDashSpeed", 0f);
        orig(player);
    }

    private void HandleRedirect(Player player)
    {
        if (!allowRedirects || !player.CanDash)
        {
            return;
        }

        Vector2 aim = Input.GetAimVector(player.Facing);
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
    /// 羽毛模式：按摇杆方向持续平滑地偏转冲刺方向。
    /// </summary>
    private void HandleFeatherSteer(Player player)
    {
        Vector2 input = Calc.SafeNormalize(Input.Aim.Value);
        if (input == Vector2.Zero)
        {
            return;
        }

        Vector2 direction = Calc.SafeNormalize(player.Speed);
        if (direction == Vector2.Zero)
        {
            return;
        }

        // 输入方向与运动方向正好垂直向后时不偏转
        if (Vector2.Dot(input, direction) != -0.8f)
        {
            direction = direction.RotateTowards(input.Angle(), 5f * Engine.DeltaTime);
            direction = CorrectJoystickPrecision(direction);
        }

        player.DashDir = direction;
        player.Speed = direction * dashSpeed;
    }

    /// <summary>
    /// 把摇杆产生的极小分量吸附到纯轴向，避免斜向输入抖动。
    /// </summary>
    private static Vector2 CorrectJoystickPrecision(Vector2 dir)
    {
        if (dir.X != 0f && Math.Abs(dir.X) < 0.001f)
        {
            dir.X = 0f;
            dir.Y = Math.Sign(dir.Y);
        }
        else if (dir.Y != 0f && Math.Abs(dir.Y) < 0.001f)
        {
            dir.Y = 0f;
            dir.X = Math.Sign(dir.X);
        }

        return dir;
    }

    private static void DreamBlockOneUseDestroy(On.Celeste.DreamBlock.orig_OneUseDestroy orig, DreamBlock self)
    {
        if (self is SampleDreamBlock block && block.connected && block.masterOfGroup)
        {
            foreach (SampleDreamBlock member in block.group)
            {
                member.Collidable = member.Visible = false;
                member.DisableStaticMovers();
                member.RemoveSelf();
            }

            return;
        }

        orig(self);
    }

    #endregion

    public static class AttributeType
    {
        public const int None = 0;
        public const int Floaty = 1;
        public const int Falling = 2;
    }


    private readonly float dashSpeed;
    private readonly bool conserveSpeed;
    private readonly bool allowRedirects;
    private readonly bool allowSameDirectionDash;
    private readonly float sameDirectionSpeedMultiplier;

    private readonly Color activeBack;
    private readonly Color disabledBack;
    private readonly Color activeLine;
    private readonly Color disabledLine;

    private readonly float moveSpeedMult;
    private readonly Ease.Easer moveEase;

    private readonly bool connected;
    private readonly int attribute;
    private readonly bool featherMode;

    private readonly bool forceShake;
    private readonly bool noCollide;
    private readonly bool legacyLandingBehavior;

    private enum EdgeKind
    {
        North,
        East,
        South,
        West
    }

    private struct EdgeTile
    {
        public readonly int[] Indices;
        public readonly bool Exist;

        public EdgeTile(bool exist)
        {
            Indices = new int[] { -1, -1, -1, -1 };
            Exist = exist;
        }

        public bool TryGet(EdgeKind kind, out int index)
        {
            index = Indices[(int)kind];
            return index != -1;
        }

        public int this[EdgeKind kind]
        {
            get => Indices[(int)kind];
            set => Indices[(int)kind] = value;
        }
    }

    private struct GroupEdge
    {
        public Vector2 Start;
        public Vector2 End;
        public float WobbleOffset;
        public bool FlipNormal;
        public EdgeKind Facing;

        public GroupEdge(Vector2 start, Vector2 end, float wobbleOffset, bool flipNormal, EdgeKind facing)
        {
            Start = start;
            End = end;
            WobbleOffset = wobbleOffset;
            FlipNormal = flipNormal;
            Facing = facing;
        }
    }

    private readonly struct GroupCorner
    {
        public readonly int X;
        public readonly int Y;
        public readonly bool Upright;
        public readonly bool Upleft;
        public readonly bool Downright;
        public readonly bool Downleft;
        public readonly bool InUpright;
        public readonly bool InUpleft;
        public readonly bool InDownright;
        public readonly bool InDownleft;

        public GroupCorner(int x, int y, bool ur, bool ul, bool dr, bool dl, bool iur, bool iul, bool idr, bool idl)
        {
            X = x;
            Y = y;
            Upright = ur;
            Upleft = ul;
            Downright = dr;
            Downleft = dl;
            InUpright = iur;
            InUpleft = iul;
            InDownright = idr;
            InDownleft = idl;
        }
    }

    private bool awake;

    private bool hasGroup;
    private bool masterOfGroup;
    private SampleDreamBlock master;
    private List<SampleDreamBlock> group = new();
    private List<JumpThru> jumpThrus = new();
    private Dictionary<Platform, Vector2> moves = new();
    private Vector2 groupMin;
    private Vector2 groupMax;
    private List<GroupEdge> groupEdges = new();
    private List<GroupCorner> groupCorners = new();

    private MTexture[] featherTextures;
    private float[] featherSpeed;
    private float[] featherSpin;
    private float[] featherRotation;
    private float[] featherMaxRotate;

    private bool triggered;
    private bool hasLanded;
    public float FallDelay;

    private Vector2 dashDirection;
    private float dashEase;
    private float sineWave;
    private float sinkTimer;
    private float yLerp;

    public SampleDreamBlock(EntityData data, vec2 offset)
        : base(data.Position + offset, data.Width, data.Height, data.FirstNodeNullable(offset), data.Bool("fastMoving"), data.Bool("oneUse"), false)
    {
        Depth = data.Int("depth", Depth);

        dashSpeed = data.Float("speed", 240f);
        conserveSpeed = data.Bool("conserveSpeed");
        allowRedirects = data.Bool("allowRedirects");
        allowSameDirectionDash = data.Bool("allowSameDirectionDash");
        sameDirectionSpeedMultiplier = data.Float("sameDirectionSpeedMultiplier", 1f);

        activeBack = data.PackColor("activeBackColor", "000000ff").Parsed();
        disabledBack = data.PackColor("disabledBackColor", "1f2e2dff").Parsed();
        activeLine = data.PackColor("activeLineColor", "ffffffff").Parsed();
        disabledLine = data.PackColor("disabledLineColor", "6a8480ff").Parsed();

        moveSpeedMult = data.Float("moveSpeedMult", 1f);
        moveEase = EaseUtils.GetEase(data.Int("moveEase", EaseUtils.EaseWrapper.SineInOut));

        attribute = data.Int("attribute", AttributeType.None);
        featherMode = data.Bool("featherMode");
        connected = data.Bool("connected") || attribute == AttributeType.Floaty || featherMode;

        forceShake = data.Bool("forceShake");
        noCollide = data.Bool("noCollide");
        legacyLandingBehavior = data.Bool("legacyLandingBehavior");

        MTexture particleTexture = GFX.Game[data.Attr("particlePath", "objects/dreamblock/particles")];
        particleTextures = new[]
        {
            particleTexture.GetSubtexture(14, 0, 7, 7),
            particleTexture.GetSubtexture(7, 0, 7, 7),
            particleTexture.GetSubtexture(0, 0, 7, 7),
            particleTexture.GetSubtexture(7, 0, 7, 7)
        };

        if (attribute == AttributeType.Falling)
        {
            Add(new Coroutine(FallSequence()));
        }

        ldm.LoadHook(typeof(SampleDreamBlock));
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);
        playerHasDreamDash = SceneAs<Level>().Session.Inventory.DreamDash;

        if (playerHasDreamDash && node != null)
        {
            Remove(Get<Tween>());
            Vector2 start = Position;
            Vector2 end = node.Value;
            float duration = Vector2.Distance(start, end) / (12f * moveSpeedMult);
            if (fastMoving)
            {
                duration /= 3f;
            }

            Tween tween = Tween.Create(Tween.TweenMode.YoyoLooping, moveEase, duration, true);
            tween.OnUpdate = t =>
            {
                Vector2 target = Vector2.Lerp(start, end, t.Eased);

                // 组内只由 master 驱动整组，避免多个节点互相拉扯
                if (!masterOfGroup && group.Count > 1)
                {
                    return;
                }

                float moveH = target.X - X - movementCounter.X;
                float moveV = target.Y - Y - movementCounter.Y;

                // 组内其他方块没有节点，靠 master 的位移同量带动
                if (masterOfGroup && group.Count > 1)
                {
                    foreach (SampleDreamBlock block in group)
                    {
                        block.MoveBy(moveH, moveV);
                    }

                    return;
                }

                MoveBy(moveH, moveV);
            };

            Add(tween);
            node = null;
        }
    }

    public override void Awake(Scene scene)
    {
        base.Awake(scene);
        awake = true;

        if (!connected)
        {
            hasGroup = true;
            masterOfGroup = true;
            master = this;
            group = new List<SampleDreamBlock> { this };
            moves = new Dictionary<Platform, Vector2> { { this, Position } };
            groupMin = new Vector2((int)X, (int)Y);
            groupMax = new Vector2((int)Right, (int)Bottom);
        }
        else if (!hasGroup)
        {
            AddToGroupAndFindChildren();
            RebuildEdges();
            SetupGroupParticles();
        }

        if (attribute == AttributeType.Floaty)
        {
            TryInitFloaty();
        }
    }

    public override void Update()
    {
        base.Update();
        LiftSpeed = Vector2.Zero;

        if (connected && masterOfGroup)
        {
            RecomputeGroupBounds();

            if (attribute == AttributeType.Floaty)
            {
                UpdateFloaty();
            }

            UpdateFeatherParticles();
        }
        else if (!connected)
        {
            groupMin = new Vector2((int)X, (int)Y);
            groupMax = new Vector2((int)Right, (int)Bottom);
        }
    }

    #region Chronia 形式分组

    /// <summary>
    /// 把一个方块加入它所在的组，并递归吸收相接的同类方块。
    /// </summary>
    private void AddToGroupAndFindChildren()
    {
        if (hasGroup && group.Count > 0)
        {
            return;
        }

        masterOfGroup = true;
        master = this;
        group = new List<SampleDreamBlock> { this };
        jumpThrus = new List<JumpThru>();
        moves = new Dictionary<Platform, Vector2> { { this, Position } };

        groupMin = new Vector2((int)X, (int)Y);
        groupMax = new Vector2((int)Right, (int)Bottom);

        int count = 0;
        while (count != group.Count)
        {
            count = group.Count;

            foreach (SampleDreamBlock item in group.ToList())
            {
                foreach (SampleDreamBlock other in Scene.Tracker.GetEntities<SampleDreamBlock>())
                {
                    if (group.Contains(other) || !ShouldAddIntoGroup(other))
                    {
                        continue;
                    }

                    bool touching =
                        Scene.CollideCheck(new Rectangle((int)item.X - 1, (int)item.Y, (int)item.Width + 2, (int)item.Height), other)
                        || Scene.CollideCheck(new Rectangle((int)item.X, (int)item.Y - 1, (int)item.Width, (int)item.Height + 2), other);

                    if (!touching)
                    {
                        continue;
                    }

                    group.Add(other);

                    if (other.X < groupMin.X)
                    {
                        groupMin.X = (int)other.X;
                    }
                    if (other.Y < groupMin.Y)
                    {
                        groupMin.Y = (int)other.Y;
                    }
                    if (other.Right > groupMax.X)
                    {
                        groupMax.X = (int)other.Right;
                    }
                    if (other.Bottom > groupMax.Y)
                    {
                        groupMax.Y = (int)other.Bottom;
                    }
                }
            }
        }

        foreach (SampleDreamBlock block in group)
        {
            foreach (JumpThru jumpThru in Scene.CollideAll<JumpThru>(new Rectangle((int)block.X - 1, (int)block.Y, (int)block.Width + 2, (int)block.Height)))
            {
                if (!jumpThrus.Contains(jumpThru))
                {
                    jumpThrus.Add(jumpThru);
                    moves[jumpThru] = jumpThru.Position;
                }
            }

            foreach (JumpThru jumpThru in Scene.CollideAll<JumpThru>(new Rectangle((int)block.X, (int)block.Y - 1, (int)block.Width, (int)block.Height + 2)))
            {
                if (!jumpThrus.Contains(jumpThru))
                {
                    jumpThrus.Add(jumpThru);
                    moves[jumpThru] = jumpThru.Position;
                }
            }
        }

        foreach (SampleDreamBlock block in group)
        {
            block.hasGroup = true;
            block.masterOfGroup = block == this;
            block.master = this;
            block.group = group;
            block.jumpThrus = jumpThrus;
            block.moves = moves;
            block.groupMin = groupMin;
            block.groupMax = groupMax;
        }
    }

    /// <summary>
    /// 判断另一个方块是否应当并入本组：配置一致且允许连接。
    /// </summary>
    private bool ShouldAddIntoGroup(SampleDreamBlock other)
    {
        return other != this
               && other.connected
               && !other.masterOfGroup
               && other.Depth == Depth
               && other.dashSpeed == dashSpeed
               && other.conserveSpeed == conserveSpeed
               && other.allowRedirects == allowRedirects
               && other.allowSameDirectionDash == allowSameDirectionDash
               && other.sameDirectionSpeedMultiplier == sameDirectionSpeedMultiplier
               && other.activeBack == activeBack
               && other.disabledBack == disabledBack
               && other.activeLine == activeLine
               && other.disabledLine == disabledLine
               && other.attribute == attribute
               && other.featherMode == featherMode
               && other.noCollide == noCollide
               && other.moveSpeedMult == moveSpeedMult
               && other.oneUse == oneUse;
    }

    /// <summary>
    /// 按组内当前各块的位置刷新组的包围盒。
    /// </summary>
    private void RecomputeGroupBounds()
    {
        Vector2 min = new(float.MaxValue, float.MaxValue);
        Vector2 max = new(float.MinValue, float.MinValue);

        foreach (SampleDreamBlock block in group)
        {
            min = Vector2.Min(min, new Vector2((int)block.X, (int)block.Y));
            max = Vector2.Max(max, new Vector2((int)block.Right, (int)block.Bottom));
        }

        groupMin = min;
        groupMax = max;

        foreach (SampleDreamBlock block in group)
        {
            block.groupMin = min;
            block.groupMax = max;
        }
    }

    /// <summary>
    /// 按位移量平移自身；不可碰撞时走朴素移动。
    /// </summary>
    private void MoveBy(float moveH, float moveV)
    {
        if (Collidable)
        {
            MoveH(moveH);
            MoveV(moveV);
        }
        else
        {
            MoveHNaive(moveH);
            MoveVNaive(moveV);
        }
    }

    private Rectangle GroupRect => new(
        (int)groupMin.X,
        (int)groupMin.Y,
        (int)(groupMax.X - groupMin.X),
        (int)(groupMax.Y - groupMin.Y));

    #endregion

    #region 组移动

    private ulong lastCarryFrame;
    private readonly HashSet<Actor> carriedRiders = new();

    public override void MoveVExact(int move) => MoveGroupExact(move, true);

    public override void MoveHExact(int move) => MoveGroupExact(move, false);

    /// <summary>
    /// 移动自身并带动站在上面的角色。
    /// 同一名角色在一帧内只会被同一组带动一次，避免站在两块交界处时位移翻倍。
    /// </summary>
    private void MoveGroupExact(int move, bool vertical)
    {
        Vector2 direction = vertical ? Vector2.UnitY : Vector2.UnitX;

        GetRiders();

        float top = Top;
        float bottom = Bottom;
        float left = Left;
        float right = Right;

        Position += direction * move;
        MoveStaticMovers(direction * move);

        if (!Collidable)
        {
            riders.Clear();
            return;
        }

        SampleDreamBlock owner = masterOfGroup ? this : master ?? this;
        if (owner.lastCarryFrame != Engine.FrameCounter)
        {
            owner.lastCarryFrame = Engine.FrameCounter;
            owner.carriedRiders.Clear();
        }

        foreach (Actor entity in Scene.Tracker.GetEntities<Actor>())
        {
            if (!entity.AllowPushing)
            {
                continue;
            }

            bool collidable = entity.Collidable;
            entity.Collidable = true;

            if (!entity.TreatNaive && CollideCheck(entity, Position))
            {
                Collidable = false;

                if (vertical)
                {
                    int pushV = move <= 0 ? move - (int)(entity.Bottom - top) : move - (int)(entity.Top - bottom);
                    entity.MoveVExact(pushV, entity.SquishCallback, this);
                }
                else
                {
                    int pushH = move <= 0 ? move - (int)(entity.Right - left) : move - (int)(entity.Left - right);
                    entity.MoveHExact(pushH, entity.SquishCallback, this);
                }

                entity.LiftSpeed = LiftSpeed;
                Collidable = true;
            }
            else if (riders.Contains(entity))
            {
                if (owner.carriedRiders.Contains(entity))
                {
                    entity.Collidable = collidable;
                    continue;
                }

                owner.carriedRiders.Add(entity);

                // 角色可能同时踩在组内多块上，带动时要让这些方块暂时不参与碰撞，
                // 否则他会在途中被相邻的同组方块挡住。
                List<SampleDreamBlock> ridingBlocks = new();
                foreach (SampleDreamBlock block in group)
                {
                    if (block.Collidable && entity.IsRiding(block))
                    {
                        ridingBlocks.Add(block);
                        block.Collidable = false;
                    }
                }

                Collidable = false;

                if (entity.TreatNaive)
                {
                    entity.NaiveMove(direction * move);
                }
                else if (vertical)
                {
                    entity.MoveVExact(move);
                }
                else
                {
                    entity.MoveHExact(move);
                }

                entity.LiftSpeed = LiftSpeed;
                Collidable = true;

                foreach (SampleDreamBlock block in ridingBlocks)
                {
                    block.Collidable = true;
                }
            }

            entity.Collidable = collidable;
        }

        riders.Clear();
    }

    #endregion

    #region 边线生成

    private void RebuildEdges()
    {
        groupEdges.Clear();
        groupCorners.Clear();

        float groupW = groupMax.X - groupMin.X;
        float groupH = groupMax.Y - groupMin.Y;

        int tileW = (int)(groupW / 8f);
        int tileH = (int)(groupH / 8f);

        EdgeTile[,] tiles = new EdgeTile[tileW + 2, tileH + 2];
        for (int x = 0; x < tileW + 2; x++)
        {
            for (int y = 0; y < tileH + 2; y++)
            {
                tiles[x, y] = new EdgeTile(TileHasGroupDreamBlock(x - 1, y - 1));
            }
        }

        for (int x = 1; x < tileW + 1; x++)
        {
            for (int y = 1; y < tileH + 1; y++)
            {
                if (tiles[x, y].Exist)
                {
                    AutoEdge(tiles, x, y);
                }
            }
        }

        Vector2 groupCenter = new(groupW / 2f, groupH / 2f);
        for (int i = 0; i < groupEdges.Count; i++)
        {
            GroupEdge edge = groupEdges[i];
            float angle = Calc.Angle(groupCenter, Vector2.Lerp(edge.Start, edge.End, 0.5f)) + Calc.HalfCircle;
            groupEdges[i] = new GroupEdge(edge.Start, edge.End, edge.WobbleOffset + angle, edge.FlipNormal, edge.Facing);
        }
    }

    private bool TileHasGroupDreamBlock(int x, int y)
    {
        Rectangle rect = new(x * 8, y * 8, 8, 8);
        rect.Offset((int)groupMin.X, (int)groupMin.Y);

        foreach (SampleDreamBlock block in group)
        {
            if (block.CollideRect(rect))
            {
                return true;
            }
        }

        return false;
    }

    private static Vector2 TileToPoint(int x, int y) => new(x * 8, y * 8);

    private void AutoEdge(EdgeTile[,] tiles, int x, int y)
    {
        EdgeTile self = tiles[x, y];
        EdgeTile nNorth = tiles[x, y - 1];
        EdgeTile nEast = tiles[x + 1, y];
        EdgeTile nSouth = tiles[x, y + 1];
        EdgeTile nWest = tiles[x - 1, y];
        EdgeTile nSouthEast = tiles[x + 1, y + 1];
        EdgeTile nSouthWest = tiles[x - 1, y + 1];
        EdgeTile nNorthEast = tiles[x + 1, y - 1];
        EdgeTile nNorthWest = tiles[x - 1, y - 1];

        bool upright = !nNorth.Exist && !nEast.Exist;
        bool upleft = !nNorth.Exist && !nWest.Exist;
        bool downright = !nSouth.Exist && !nEast.Exist;
        bool downleft = !nSouth.Exist && !nWest.Exist;
        bool inupright = nNorth.Exist && nEast.Exist && !nNorthEast.Exist;
        bool inupleft = nNorth.Exist && nWest.Exist && !nNorthWest.Exist;
        bool indownright = nSouth.Exist && nEast.Exist && !nSouthEast.Exist;
        bool indownleft = nSouth.Exist && nWest.Exist && !nSouthWest.Exist;

        if (upright || upleft || downright || downleft || inupright || inupleft || indownright || indownleft)
        {
            groupCorners.Add(new GroupCorner(x - 1, y - 1, upright, upleft, downright, downleft, inupright, inupleft, indownright, indownleft));
        }

        if (!nNorth.Exist)
        {
            if (nWest.TryGet(EdgeKind.North, out int index))
            {
                GroupEdge edge = groupEdges[index];
                edge.End.X += 8;
                groupEdges[index] = edge;
                self[EdgeKind.North] = index;
            }
            else
            {
                Vector2 start = TileToPoint(x - 1, y - 1);
                GroupEdge edge = new(start, start + new Vector2(8, 0), 0f, false, EdgeKind.North);
                self[EdgeKind.North] = groupEdges.Count;
                groupEdges.Add(edge);
            }
        }

        if (!nEast.Exist)
        {
            if (nNorth.TryGet(EdgeKind.East, out int index))
            {
                GroupEdge edge = groupEdges[index];
                edge.End.Y += (nSouth.Exist && nSouthEast.Exist) ? 9 : 8;
                groupEdges[index] = edge;
                self[EdgeKind.East] = index;
            }
            else
            {
                Vector2 start = TileToPoint(x, y - 1);
                GroupEdge edge = new(start, start + new Vector2(0, (nSouth.Exist && nSouthEast.Exist) ? 9 : 8), 0.7f, false, EdgeKind.East);
                if (nNorth.Exist)
                {
                    edge.Start.Y -= 1;
                }
                self[EdgeKind.East] = groupEdges.Count;
                groupEdges.Add(edge);
            }
        }

        if (!nSouth.Exist)
        {
            if (nWest.TryGet(EdgeKind.South, out int index))
            {
                GroupEdge edge = groupEdges[index];
                edge.End.X += 8;
                groupEdges[index] = edge;
                self[EdgeKind.South] = index;
            }
            else
            {
                Vector2 start = TileToPoint(x - 1, y);
                start.Y -= 1;
                GroupEdge edge = new(start, start + new Vector2(8, 0), 1.5f, true, EdgeKind.South);
                self[EdgeKind.South] = groupEdges.Count;
                groupEdges.Add(edge);
            }
        }

        if (!nWest.Exist)
        {
            if (nNorth.TryGet(EdgeKind.West, out int index))
            {
                GroupEdge edge = groupEdges[index];
                edge.End.Y += (nSouth.Exist && nSouthWest.Exist) ? 9 : 8;
                groupEdges[index] = edge;
                self[EdgeKind.West] = index;
            }
            else
            {
                Vector2 start = TileToPoint(x - 1, y - 1);
                start.X += 1;
                GroupEdge edge = new(start, start + new Vector2(0, (nSouth.Exist && nSouthWest.Exist) ? 9 : 8), 2.5f, true, EdgeKind.West);
                if (nNorth.Exist)
                {
                    edge.Start.Y -= 1;
                }
                self[EdgeKind.West] = groupEdges.Count;
                groupEdges.Add(edge);
            }
        }
    }

    #endregion

    #region 粒子

    /// <summary>
    /// 按整组范围重建粒子，让一组方块共用一套粒子。
    /// </summary>
    private void SetupGroupParticles()
    {
        Rectangle rect = GroupRect;
        float density = featherMode ? 0.5f : 0.7f;
        int count = (int)(rect.Width / 8f * (rect.Height / 8f) * density);
        particles = new DreamBlock.DreamParticle[count];

        if (featherMode)
        {
            LoadFeatherTextures();

            featherSpeed = new float[count];
            featherSpin = new float[count];
            featherRotation = new float[count];
            featherMaxRotate = new float[count];
        }

        for (int i = 0; i < count; i++)
        {
            particles[i].Position = new Vector2(Calc.Random.NextFloat(rect.Width), Calc.Random.NextFloat(rect.Height));
            particles[i].Layer = Calc.Random.Choose(0, 1, 1, 2, 2, 2);
            particles[i].TimeOffset = Calc.Random.NextFloat();
            particles[i].Color = Color.LightGray * (0.5f + particles[i].Layer / 2f * 0.5f);

            if (playerHasDreamDash)
            {
                particles[i].Color = particles[i].Layer switch
                {
                    0 => Calc.Random.Choose(Calc.HexToColor("FFEF11"), Calc.HexToColor("FF00D0"), Calc.HexToColor("08a310")),
                    1 => Calc.Random.Choose(Calc.HexToColor("5fcde4"), Calc.HexToColor("7fb25e"), Calc.HexToColor("E0564C")),
                    _ => Calc.Random.Choose(Calc.HexToColor("5b6ee1"), Calc.HexToColor("CC3B3B"), Calc.HexToColor("7daa64"))
                };
            }

            if (featherMode)
            {
                featherSpeed[i] = Calc.Random.Range(6f, 16f);
                featherSpin[i] = Calc.Random.Range(8f, 12f) * 0.2f;
                featherRotation[i] = Calc.Random.NextAngle();
                featherMaxRotate[i] = Calc.Random.Range(0.3f, 0.6f) * (MathF.PI / 2f);
            }
        }
    }

    /// <summary>
    /// 加载羽毛粒子贴图；未安装 CommunalHelper 时整体退回原版粒子。
    /// </summary>
    private void LoadFeatherTextures()
    {
        featherTextures = new MTexture[3];
        bool any = false;

        for (int i = 0; i < 3; i++)
        {
            string path = i switch
            {
                0 => "particles/CommunalHelper/featherBig",
                1 => "particles/CommunalHelper/featherMedium",
                _ => "particles/CommunalHelper/featherSmall"
            };

            if (GFX.Game.Has(path))
            {
                featherTextures[i] = GFX.Game[path];
                any = true;
            }
        }

        if (!any)
        {
            featherTextures = null;
        }
    }

    /// <summary>
    /// 羽毛模式下粒子一边缓慢下落一边自转。
    /// </summary>
    private void UpdateFeatherParticles()
    {
        if (!featherMode)
        {
            return;
        }

        if (Scene.OnInterval(1f))
        {
            Logger.Info("CwcDreamFeather",
                $"dash={playerHasDreamDash} master={masterOfGroup} count={particles?.Length ?? -1} " +
                $"rot={(featherRotation is { Length: > 0 } ? featherRotation[0] : -1f)}");
        }

        if (featherRotation == null || !playerHasDreamDash)
        {
            return;
        }

        float height = GroupRect.Height;

        for (int i = 0; i < particles.Length; i++)
        {
            Vector2 position = particles[i].Position;
            position.Y += 0.5f * featherSpeed[i] * GetLayerScaleFactor(particles[i].Layer) * Engine.DeltaTime;

            // 粒子坐标是相对组范围的，必须在这里就地回绕：
            // 否则 Position 会无限累加，渲染端每帧用 while 反复减高度，越跑越卡
            if (position.Y > height)
            {
                position.Y -= height;
            }
            else if (position.Y < 0f)
            {
                position.Y += height;
            }

            particles[i].Position = position;
            featherRotation[i] = (featherRotation[i] + featherSpin[i] * Engine.DeltaTime) % MathHelper.TwoPi;
        }
    }

    private static float GetLayerScaleFactor(int layer) => 1f / (0.3f + 0.25f * layer);

    private static Vector2 PutInside(Vector2 position, Rectangle rect)
    {
        while (position.X < rect.X)
        {
            position.X += rect.Width;
        }
        while (position.X > rect.X + rect.Width)
        {
            position.X -= rect.Width;
        }
        while (position.Y < rect.Y)
        {
            position.Y += rect.Height;
        }
        while (position.Y > rect.Y + rect.Height)
        {
            position.Y -= rect.Height;
        }

        return position;
    }

    #endregion

    #region 渲染

    private Color PreviousActiveBack;
    private Color PreviousDisabledBack;
    private Color PreviousActiveLine;
    private Color PreviousDisabledLine;

    /// <summary>
    /// 抖动线与底色读取的是梦块静态配色，绘制期间临时换成当前方块自己的配色。
    /// </summary>
    private void PushColors()
    {
        PreviousActiveBack = activeBackColor;
        PreviousDisabledBack = disabledBackColor;
        PreviousActiveLine = activeLineColor;
        PreviousDisabledLine = disabledLineColor;

        activeBackColor = activeBack;
        disabledBackColor = disabledBack;
        activeLineColor = activeLine;
        disabledLineColor = disabledLine;
    }

    private void PopColors()
    {
        activeBackColor = PreviousActiveBack;
        disabledBackColor = PreviousDisabledBack;
        activeLineColor = PreviousActiveLine;
        disabledLineColor = PreviousDisabledLine;
    }

    public override void Render()
    {
        if (!connected)
        {
            PushColors();
            base.Render();
            PopColors();
            return;
        }

        if (!masterOfGroup)
        {
            return;
        }

        RenderGroup();
    }

    private void RenderGroup()
    {
        Camera camera = SceneAs<Level>().Camera;
        Rectangle rect = GroupRect;

        if (rect.Right < camera.Left || rect.Left > camera.Right || rect.Bottom < camera.Top || rect.Top > camera.Bottom)
        {
            return;
        }

        PushColors();

        Color lineColor = playerHasDreamDash ? activeLine : disabledLine;
        Color backColor = playerHasDreamDash ? activeBack : disabledBack;

        if (whiteFill > 0f)
        {
            lineColor = Color.Lerp(lineColor, Color.White, whiteFill);
            if (whiteHeight == 1f)
            {
                backColor = Color.Lerp(backColor, Color.White, whiteFill);
            }
        }

        foreach (SampleDreamBlock block in group)
        {
            if (block.Right < camera.Left || block.Left > camera.Right || block.Bottom < camera.Top || block.Top > camera.Bottom)
            {
                continue;
            }

            Draw.Rect(block.Position + shake, block.Width, block.Height, backColor);
        }

        RenderGroupParticles(camera, rect, lineColor);

        if (whiteFill > 0f && whiteHeight < 1f)
        {
            float whiteBottom = rect.Y + rect.Height * whiteHeight;
            foreach (SampleDreamBlock block in group)
            {
                if (block.Right < camera.Left || block.Left > camera.Right || block.Bottom < camera.Top || block.Top > camera.Bottom)
                {
                    continue;
                }

                if (block.Top <= whiteBottom)
                {
                    Draw.Rect(block.Position + shake, block.Width, Calc.Clamp(whiteBottom - block.Y, 1f, block.Height), Color.White);
                }
            }
        }

        if (whiteFill > 0f && whiteHeight < 1f)
        {
            backColor = Color.Lerp(backColor, Color.White, whiteFill);
        }

        foreach (GroupCorner corner in groupCorners)
        {
            RenderCorner(groupMin + shake, corner, lineColor, backColor);
        }

        foreach (GroupEdge edge in groupEdges)
        {
            Vector2 start = edge.Start;
            Vector2 end = edge.End;

            if (edge.FlipNormal)
            {
                start = edge.End;
                end = edge.Start;

                if (start.X == end.X)
                {
                    start.X -= 1;
                    end.X -= 1;
                }
                if (start.Y == end.Y)
                {
                    start.Y += 1;
                    end.Y += 1;
                }
            }

            WobbleLineCustom(groupMin + start + shake, groupMin + end + shake, edge.WobbleOffset, lineColor, backColor);
        }

        PopColors();
    }

    private void RenderGroupParticles(Camera camera, Rectangle rect, Color lineColor)
    {
        for (int i = 0; i < particles.Length; i++)
        {
            DreamBlock.DreamParticle particle = particles[i];
            int layer = particle.Layer;

            Vector2 position = particle.Position + camera.Position * (0.3f + 0.25f * layer);

            MTexture texture;
            float rotation = 0f;

            if (featherMode && featherTextures != null)
            {
                rotation = MathHelper.PiOver2 - 0.8f + MathF.Sin(featherRotation[i] * featherMaxRotate[i]);
                position += Calc.AngleToVector(rotation, 4f);
                texture = featherTextures[layer] ?? particleTextures[2];
            }
            else
            {
                texture = layer switch
                {
                    0 => particleTextures[3 - (int)((particle.TimeOffset * 4f + animTimer) % 4f)],
                    1 => particleTextures[1 + (int)((particle.TimeOffset * 2f + animTimer) % 2f)],
                    _ => particleTextures[2]
                };
            }

            if (texture == null)
            {
                continue;
            }

            position = PutInside(position, rect);

            if (position.X < rect.Left + 2f || position.Y < rect.Top + 2f
                || position.X >= rect.Right - 2f || position.Y >= rect.Bottom - 2f)
            {
                continue;
            }

            bool inside = false;
            foreach (SampleDreamBlock block in group)
            {
                if (block.CollidePoint(position))
                {
                    inside = true;
                    break;
                }
            }

            if (!inside)
            {
                continue;
            }

            texture.DrawCentered(position + shake, particle.Color, 1f, rotation);
        }
    }

    private static void RenderCorner(Vector2 position, GroupCorner corner, Color line, Color back)
    {
        int x = (int)(corner.X * 8 + position.X);
        int y = (int)(corner.Y * 8 + position.Y);

        if (corner.Upright)
        {
            Draw.Rect(x + 6, y, 2, 2, line);
        }
        if (corner.Upleft)
        {
            Draw.Rect(x, y, 2, 2, line);
        }
        if (corner.Downright)
        {
            Draw.Rect(x + 6, y + 6, 2, 2, line);
        }
        if (corner.Downleft)
        {
            Draw.Rect(x, y + 6, 2, 2, line);
        }

        if (corner.InUpright)
        {
            Draw.Rect(x + 6, y, 4, 3, back);
            Draw.Rect(x + 5, y - 1, 3, 3, back);
            Draw.Line(x + 7, y, x + 10, y, line);
            Draw.Line(x + 7, y, x + 7, y - 1, line);
        }
        if (corner.InUpleft)
        {
            Draw.Rect(x - 2, y, 4, 3, back);
            Draw.Rect(x, y - 1, 3, 3, back);
            Draw.Line(x - 2, y, x, y, line);
            Draw.Line(x, y + 1, x, y - 1, line);
        }
        if (corner.InDownright)
        {
            Draw.Rect(x + 6, y + 5, 4, 3, back);
            Draw.Rect(x + 5, y + 6, 3, 3, back);
            Draw.Line(x + 7, y + 7, x + 10, y + 7, line);
            Draw.Line(x + 8, y + 8, x + 8, y + 9, line);
        }
        if (corner.InDownleft)
        {
            Draw.Rect(x - 2, y + 5, 4, 3, back);
            Draw.Rect(x, y + 6, 3, 3, back);
            Draw.Line(x - 2, y + 7, x + 1, y + 7, line);
            Draw.Line(x + 1, y + 8, x + 1, y + 9, line);
        }
    }

    private void WobbleLineCustom(Vector2 from, Vector2 to, float offset, Color line, Color back)
    {
        Vector2 direction = to - from;
        float length = direction.Length();
        Vector2 normal = Vector2.Normalize(direction);
        Vector2 side = new(normal.Y, -normal.X);

        float previousScale = 0f;
        const int Increment = 16;

        for (int i = 2; i < length - 2; i += Increment)
        {
            float scale = MathHelper.Lerp(
                LineAmplitude(wobbleFrom + offset, i),
                LineAmplitude(wobbleTo + offset, i),
                wobbleEase);

            if (i + Increment >= length)
            {
                scale = 0f;
            }

            float stepLength = Math.Min(Increment, length - 2f - i);
            Vector2 a = from + normal * i + side * previousScale;
            Vector2 b = from + normal * (i + stepLength) + side * scale;

            Draw.Line(a - side, b - side, back);
            Draw.Line(a - side * 2f, b - side * 2f, back);
            Draw.Line(a, b, line);

            previousScale = scale;
        }
    }

    #endregion

    #region 下落

    /// <summary>
    /// 组内任一块是否有人站在上面或贴在侧面。
    /// </summary>
    private bool PlayerFallCheck()
    {
        foreach (SampleDreamBlock block in group)
        {
            if (block.HasPlayerRider() || block.CollideCheck<Player>(block.Position - Vector2.UnitX) || block.CollideCheck<Player>(block.Position + Vector2.UnitX))
            {
                return true;
            }
        }

        foreach (JumpThru jumpThru in jumpThrus)
        {
            if (jumpThru.HasPlayerRider())
            {
                return true;
            }
        }

        return false;
    }

    private bool PlayerWaitCheck() => triggered || forceShake || PlayerFallCheck();

    /// <summary>
    /// 检测下方是否有本组之外的梦块，用于 noCollide 模式下的落地判定。
    /// </summary>
    private static bool BlockedByForeignDreamBlock(SampleDreamBlock block)
    {
        foreach (DreamBlock other in block.Scene.Tracker.GetEntities<DreamBlock>())
        {
            if (other == block)
            {
                continue;
            }

            if (other is SampleDreamBlock member && member.group == block.group)
            {
                continue;
            }

            if (block.CollideCheck(other, block.Position + Vector2.UnitY))
            {
                return true;
            }
        }

        return false;
    }

    public override void OnStaticMoverTrigger(StaticMover sm)
    {
        SampleDreamBlock target = masterOfGroup ? this : master;
        if (target == null)
        {
            return;
        }

        target.triggered = true;

        if (target.attribute != AttributeType.Floaty || sm.Entity is not Spring spring)
        {
            return;
        }

        switch (spring.Orientation)
        {
            case Spring.Orientations.Floor:
                target.sinkTimer = 0.5f;
                break;
            case Spring.Orientations.WallLeft:
                target.dashEase = 1f;
                target.dashDirection = -Vector2.UnitX;
                break;
            case Spring.Orientations.WallRight:
                target.dashEase = 1f;
                target.dashDirection = Vector2.UnitX;
                break;
        }
    }

    private IEnumerator FallSequence()
    {
        while (!awake)
        {
            yield return null;
        }

        if (connected && !masterOfGroup)
        {
            yield break;
        }

        List<SampleDreamBlock> blocks = connected ? group : new List<SampleDreamBlock> { this };

        while (!triggered && !PlayerFallCheck())
        {
            yield return null;
        }

        while (FallDelay > 0f)
        {
            FallDelay -= Engine.DeltaTime;
            yield return null;
        }

        while (true)
        {
            ShakeSfx();
            StartShaking();
            Input.Rumble(RumbleStrength.Medium, RumbleLength.Medium);
            yield return 0.2f;

            float timer = 0.4f;
            while (timer > 0f && PlayerWaitCheck())
            {
                yield return null;
                timer -= Engine.DeltaTime;
            }

            StopShaking();

            foreach (SampleDreamBlock block in blocks)
            {
                for (int i = 2; i < block.Width; i += 4)
                {
                    if (Scene.CollideCheck<Solid>(block.TopLeft + new Vector2(i, -2f)))
                    {
                        SceneAs<Level>().Particles.Emit(FallingBlock.P_FallDustA, 2, new Vector2(block.X + i, block.Y), Vector2.One * 4f, MathF.PI / 2f);
                    }

                    SceneAs<Level>().Particles.Emit(FallingBlock.P_FallDustB, 2, new Vector2(block.X + i, block.Y), Vector2.One * 4f);
                }
            }

            float speed = 0f;
            hasLanded = false;

            while (true)
            {
                Level level = SceneAs<Level>();
                speed = Calc.Approach(speed, 160f, 500f * Engine.DeltaTime);

                bool hit = false;
                List<SampleDreamBlock> hitters = new();

                foreach (SampleDreamBlock block in blocks)
                {
                    bool blocked = noCollide
                        ? BlockedByForeignDreamBlock(block)
                        : block.MoveVCollideSolids(speed * Engine.DeltaTime, thruDashBlocks: true);

                    if (noCollide && !blocked)
                    {
                        block.MoveV(speed * Engine.DeltaTime);
                    }

                    if (blocked)
                    {
                        hit = true;
                        hitters.Add(block);
                    }
                }

                foreach (JumpThru jumpThru in jumpThrus)
                {
                    jumpThru.MoveV(speed * Engine.DeltaTime);
                }

                if (hit)
                {
                    foreach (SampleDreamBlock block in blocks)
                    {
                        if (!hitters.Contains(block))
                        {
                            block.MoveV(-speed * Engine.DeltaTime);
                        }
                    }

                    foreach (JumpThru jumpThru in jumpThrus)
                    {
                        jumpThru.MoveV(-speed * Engine.DeltaTime);
                    }

                    hasLanded = true;
                    break;
                }

                bool leftLevel = false;
                foreach (SampleDreamBlock block in blocks)
                {
                    if (block.Top > level.Bounds.Bottom + 16
                        || (block.Top > level.Bounds.Bottom - 1 && block.CollideCheck<Solid>(block.Position + Vector2.UnitY)))
                    {
                        leftLevel = true;
                        break;
                    }
                }

                if (leftLevel)
                {
                    foreach (SampleDreamBlock block in blocks)
                    {
                        block.Collidable = block.Visible = false;
                    }

                    yield return 0.2f;

                    if (level.Session.MapData.CanTransitionTo(level, new Vector2(Center.X, Bottom + 12f)))
                    {
                        yield return 0.2f;
                        SceneAs<Level>().Shake();
                        Input.Rumble(RumbleStrength.Strong, RumbleLength.Medium);
                    }

                    foreach (SampleDreamBlock block in blocks)
                    {
                        block.RemoveSelf();
                        block.DestroyStaticMovers();
                    }

                    foreach (JumpThru jumpThru in jumpThrus)
                    {
                        jumpThru.RemoveSelf();
                        jumpThru.DestroyStaticMovers();
                    }

                    yield break;
                }

                yield return null;
            }

            ImpactSfx();
            Input.Rumble(RumbleStrength.Strong, RumbleLength.Medium);
            SceneAs<Level>().DirectionalShake(Vector2.UnitY, 0.3f);
            StartShaking();
            LandParticles();
            yield return 0.2f;
            StopShaking();

            if (!legacyLandingBehavior && hasLanded)
            {
                break;
            }

            bool onSolidTiles = false;
            foreach (SampleDreamBlock block in blocks)
            {
                if (block.CollideCheck<SolidTiles>(block.Position + new Vector2(0f, 1f)))
                {
                    onSolidTiles = true;
                    break;
                }
            }

            if (onSolidTiles)
            {
                break;
            }

            bool restingOnPlatform;
            do
            {
                restingOnPlatform = false;

                foreach (SampleDreamBlock block in blocks)
                {
                    foreach (Platform platform in Scene.Tracker.GetEntities<Platform>())
                    {
                        if (platform is SampleDreamBlock other && blocks.Contains(other))
                        {
                            continue;
                        }

                        if (block.CollideCheck(platform, block.Position + new Vector2(0f, 1f)))
                        {
                            restingOnPlatform = true;
                            break;
                        }
                    }

                    if (restingOnPlatform)
                    {
                        break;
                    }
                }

                if (restingOnPlatform)
                {
                    yield return 0.1f;
                }
            }
            while (restingOnPlatform);
        }

        Safe = true;
    }

    private void ShakeSfx()
    {
        Audio.Play(SFX.game_gen_fallblock_shake, masterOfGroup ? GetGroupCenter() : Position);
    }

    private void ImpactSfx()
    {
        Audio.Play(SFX.game_gen_fallblock_impact, masterOfGroup ? GetGroupBottomCenter() : BottomCenter);
    }

    private void LandParticles()
    {
        List<SampleDreamBlock> blocks = connected ? group : new List<SampleDreamBlock> { this };

        foreach (SampleDreamBlock block in blocks)
        {
            for (int i = 2; i <= block.Width; i += 4)
            {
                if (Scene.CollideCheck<SolidTiles>(block.BottomLeft + new Vector2(i, 3f)))
                {
                    SceneAs<Level>().ParticlesFG.Emit(FallingBlock.P_FallDustA, 1, new Vector2(block.X + i, block.Bottom), Vector2.One * 4f, -MathF.PI / 2f);
                    float direction = (!(i < block.Width / 2f)) ? 0f : MathF.PI;
                    SceneAs<Level>().ParticlesFG.Emit(FallingBlock.P_LandDust, 1, new Vector2(block.X + i, block.Bottom), Vector2.One * 4f, direction);
                }
            }
        }
    }

    private Vector2 GetGroupCenter()
    {
        float area = 0f;
        float sumX = 0f;
        float sumY = 0f;

        foreach (SampleDreamBlock block in group)
        {
            float blockArea = block.Width * block.Height;
            area += blockArea;
            sumX += (block.CenterX - CenterX) * blockArea;
            sumY += (block.CenterY - CenterY) * blockArea;
        }

        return area <= 0f ? Center : Center + new Vector2(sumX / area, sumY / area);
    }

    private Vector2 GetGroupBottomCenter()
    {
        float area = 0f;
        float sumX = 0f;
        float maxY = float.MinValue;

        foreach (SampleDreamBlock block in group)
        {
            float blockArea = block.Width * block.Height;
            area += blockArea;
            sumX += (block.CenterX - CenterX) * blockArea;

            if (block.Bottom > maxY)
            {
                maxY = block.Bottom;
            }
        }

        return new Vector2(area <= 0f ? CenterX : CenterX + sumX / area, maxY);
    }

    #endregion

    #region 悬浮

    private void TryInitFloaty()
    {
        if (!masterOfGroup)
        {
            master?.TryInitFloaty();
            return;
        }

        foreach (SampleDreamBlock block in group)
        {
            if (!block.awake)
            {
                return;
            }
        }

        MoveGroupToTarget();
    }

    private void UpdateFloaty()
    {
        bool hasRider = false;

        foreach (SampleDreamBlock block in group)
        {
            if (block.HasPlayerRider())
            {
                hasRider = true;
                break;
            }
        }

        if (!hasRider)
        {
            foreach (JumpThru jumpThru in jumpThrus)
            {
                if (jumpThru.HasPlayerRider())
                {
                    hasRider = true;
                    break;
                }
            }
        }

        if (hasRider)
        {
            sinkTimer = 0.3f;
        }
        else if (sinkTimer > 0f)
        {
            sinkTimer -= Engine.DeltaTime;
        }

        yLerp = sinkTimer > 0f ? Calc.Approach(yLerp, 1f, Engine.DeltaTime) : Calc.Approach(yLerp, 0f, Engine.DeltaTime);
        sineWave += Engine.DeltaTime;
        dashEase = Calc.Approach(dashEase, 0f, Engine.DeltaTime * 1.5f);

        MoveGroupToTarget();
    }

    private void MoveGroupToTarget()
    {
        float sine = MathF.Sin(sineWave) * 4f;
        Vector2 push = Calc.YoYo(Ease.QuadIn(dashEase)) * dashDirection * 8f;

        for (int pass = 0; pass < 2; pass++)
        {
            foreach (KeyValuePair<Platform, Vector2> pair in moves)
            {
                Platform platform = pair.Key;
                bool hasRider = platform is Solid solid ? solid.HasPlayerRider() : platform is JumpThru jumpThru && jumpThru.HasRider();

                if ((hasRider || pass != 0) && (!hasRider || pass != 1))
                {
                    Vector2 home = pair.Value;
                    float targetY = MathHelper.Lerp(home.Y, home.Y + 12f, Ease.SineInOut(yLerp)) + sine;
                    platform.MoveToY(targetY + push.Y);
                    platform.MoveToX(home.X + push.X);
                }
            }
        }
    }

    public override void OnShake(Vector2 amount)
    {
        if (!masterOfGroup)
        {
            return;
        }

        base.OnShake(amount);

        foreach (JumpThru jumpThru in jumpThrus)
        {
            foreach (Component component in jumpThru.Components)
            {
                if (component is Image image)
                {
                    image.Position += amount;
                }
            }
        }
    }

    #endregion
}
