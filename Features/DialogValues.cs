using System.Collections.Generic;
using Celeste;
using CorreWithCare.Utils;
using static CorreWithCare.Core.ExtendedAttributes;

namespace CorreWithCare.Features;

/// <summary>
/// 对话数值指令：把指定名字的 Counter / Slider 设为指定数值。
///   {corre_setcounter name value} — Counter 设为 value（小数截断取整）
///   {corre_setslider name value}  — Slider 设为 value（小数；填整数同样有效）
/// 同样支持 & 静默与 ~ 并发修饰符。
/// </summary>
public static class DialogValues
{
    public const string SetCounterCmd = "setcounter";
    public const string SetSliderCmd = "setslider";

    [Load]
    public static void Load()
    {
        DialogCommands.Register(SetCounterCmd, SetCounter);
        DialogCommands.Register(SetSliderCmd, SetSlider);
    }

    [Unload]
    public static void Unload()
    {
        DialogCommands.Triggers.Remove(SetCounterCmd);
        DialogCommands.Triggers.Remove(SetSliderCmd);
    }

    private static ien SetCounter(Player player, Level level, List<string> p)
    {
        string name = DialogCommands.GetStringParam(p, 0);
        if (string.IsNullOrWhiteSpace(name))
        {
            Log.Warn($"[{DialogCommands.Prefix}_{SetCounterCmd}] 缺少名字参数");
            yield break;
        }

        string raw = DialogCommands.GetStringParam(p, 1);
        if (!float.TryParse(raw, out float number))
        {
            Log.Warn($"[{DialogCommands.Prefix}_{SetCounterCmd}] 数值 \"{raw}\" 不是数字，按 0 处理");
            number = 0f;
        }

        name.SetCounter((int)number);
        yield return null;
    }

    private static ien SetSlider(Player player, Level level, List<string> p)
    {
        string name = DialogCommands.GetStringParam(p, 0);
        if (string.IsNullOrWhiteSpace(name))
        {
            Log.Warn($"[{DialogCommands.Prefix}_{SetSliderCmd}] 缺少名字参数");
            yield break;
        }

        string raw = DialogCommands.GetStringParam(p, 1);
        if (!float.TryParse(raw, out float value))
        {
            Log.Warn($"[{DialogCommands.Prefix}_{SetSliderCmd}] 数值 \"{raw}\" 不是数字，按 0 处理");
            value = 0f;
        }

        name.SetSlider(value);
        yield return null;
    }
}
