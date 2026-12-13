using Celeste.Mod.Entities;
using CorreWithCare.Core;
using CorreWithCare.Utils;
using static CorreWithCare.Core.ExtendedAttributes;

namespace CorreWithCare.Entities;

[CustomEntity("CorreWithCare/DecalColorController")]
public class DecalColorController : BaseEntity
{
    private readonly ccolor? color;

    [SelectLoad]
    public static void Load()
    {
        On.Celeste.Decal.Added += WhenDecalAdded;
    }

    [SelectUnload]
    public static void Unload()
    {
        On.Celeste.Decal.Added -= WhenDecalAdded;
    }

    public DecalColorController(EntityData data, vec2 offset) : base(data, offset)
    {
        var c = data.Attr("color");
        if (c.HasValidContent()) { color = new(c); }
        else { color = null; }

        ldm.LoadHook(typeof(DecalColorController));
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);

        md.Session.DecalColor = color;

        if (scene is Level level)
        {
            ApplyToExistingDecals(level);
        }
    }

    private static void WhenDecalAdded(On.Celeste.Decal.orig_Added orig, Decal self, Scene scene)
    {
        orig(self, scene);

        ApplyColor(self);
    }

    // 房间内已经载入的装饰一并染色
    private static void ApplyToExistingDecals(Level level)
    {
        foreach (Entity entity in level.Entities)
        {
            if (entity is Decal decal)
            {
                ApplyColor(decal);
            }
        }
    }

    private static void ApplyColor(Decal decal)
    {
        if (md.Session?.DecalColor is not { } decalColor)
        {
            return;
        }

        decal.Color = decalColor.Parsed();
    }
}
