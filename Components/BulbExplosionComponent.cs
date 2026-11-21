using CorreWithCare.Core.SparkyHelper;
using CorreWithCare.Core;

namespace CorreWithCare.Components;

/// <summary>
/// 挂在玩家身上的爆炸能力输入组件：爆炸键按下且还有爆炸次数时消耗一次并触发爆炸。
/// </summary>
[exa.Credits("ricky06 for original codes")]
public class BulbExplosionComponent : BaseComponent
{
    private const float InputBufferTime = 0.08f;

    private bool previousCheck;

    private float bufferTimer;

    public BulbExplosionComponent() : base(true, true)
    {
    }

    public override void Update()
    {
        base.Update();

        Player player = Entity as Player;
        if (player == null || player.Dead)
        {
            return;
        }

        bool check = BulbDashState.BulbHeld;

        if (check && !previousCheck)
        {
            bufferTimer = InputBufferTime;
        }

        previousCheck = check;

        if (bufferTimer <= 0f)
        {
            return;
        }

        bufferTimer -= Engine.DeltaTime;

        //SparkyHelperSession session = SparkyHelperModule.Session;
        //if (session == null || session.BulbDashes <= 0)
        //{
        //    return;
        //}

        Session session = SceneAs<Level>().Session;
        if(session == null || session.GetCounter(BulbExplosion.CounterName) <= 0)
        {
            return;
        }

        bufferTimer = 0f;
        //session.BulbDashes--;
        session.SetCounter(BulbExplosion.CounterName, 
            session.GetCounter(BulbExplosion.CounterName) - 1);

        BulbExplosion.TriggerExplosion(player);
    }
}
