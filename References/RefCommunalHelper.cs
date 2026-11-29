using System;
using Celeste;
using Celeste.Mod.CommunalHelper.Components;
using CorreWithCare.Entities;
using Monocle;
using MonoMod.Utils;

namespace CorreWithCare.References;

internal static class RefCommunalHelper
{
    private static bool? loaded;

    public static bool Loaded => loaded ??= IsModuleLoaded();

    public static void TryAddRedirectable(SampleDreamMoveBlock block)
    {
        if (!Loaded)
        {
            return;
        }

        AddRedirectable(block);
    }

    private static void AddRedirectable(SampleDreamMoveBlock block)
    {
        block.Add(new RedirectableAdapter(new DynamicData(block.GetType(), block), block));
    }

    private static bool IsModuleLoaded()
    {
        foreach (EverestModule module in Everest.Modules)
        {
            if (module.GetType().ToString() == "Celeste.Mod.CommunalHelper.CommunalHelperModule")
            {
                return true;
            }
        }

        return false;
    }

    private sealed class RedirectableAdapter : MoveBlockRedirectable
    {
        private readonly SampleDreamMoveBlock block;

        public RedirectableAdapter(DynamicData data, SampleDreamMoveBlock block)
            : base(data)
        {
            this.block = block;
        }

        public override void OnPause(Coroutine moveCoroutine)
        {
            base.OnPause(moveCoroutine);
            block.PauseMoving();
        }

        public override void OnResume(Coroutine moveCoroutine)
        {
            base.BeforeResumeAnimation();
            block.ResumeMoving();
        }

        public override void OnBreak(Coroutine moveCoroutine)
        {
            base.BeforeBreakAnimation();
            block.RequestBreak();
        }
    }
}
