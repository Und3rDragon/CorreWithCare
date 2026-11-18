using CorreWithCare.Core;
using CorreWithCare.Core.SparkyHelper;
using CorreWithCare.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CorreWithCare.Components;

public class BulbAuraComponent : BaseComponent
{
    public BulbAuraComponent() : base(true, true)
    {
        aura = GFX.Game["SparkyHelper/BulbAura"];
    }
    private MTexture aura;
    private float alpha = 0f;
    private float rotation = 0f;
    private float scale = 1f;

    public override void Render()
    {
        base.Render();

        bool flag = BulbExplosion.CounterName.GetCounter() > 0;

        alpha = flag ? 
            alpha.Approach(1f, Engine.DeltaTime * 2f) 
            : alpha.Approach(0f, Engine.DeltaTime * 5f);

        scale = flag ?
            scale.Approach(1f, Engine.DeltaTime * 2f)
            : scale.Approach(0.5f, Engine.DeltaTime * 5f);

        rotation += Engine.DeltaTime;
        rotation = rotation > (2 * NumberUtils.Pi).ToDeg() ? rotation - (2 * NumberUtils.Pi).ToDeg() : rotation;

        aura.DrawJustified(Entity.Position, vec2.One * 0.5f, Color.White * alpha, scale, rotation);
    }
}
