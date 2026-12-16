using System;
using System.Collections;
using System.Collections.Generic;
using Celeste;
using Celeste.Mod;
using Celeste.Mod.Entities;
using CorreWithCare.Utils;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.Utils;
using static CorreWithCare.Core.ExtendedAttributes;

namespace CorreWithCare.Features;

/// <summary>
/// Dialog 指令框架：允许在 Dialog 文件中插入自定义指令 {corre_xxx 参数...}，
/// 对话进行到该位置时自动触发注册表中对应的协程效果。
///
/// Dialog 文件用法：
///   {corre_xxx 参数...}              — 阻塞式：对话等待效果完成
///   {&corre_xxx 参数...}             — 静默式
///   {~corre_xxx 参数...}             — 并发式：不阻塞对话
///   {corre_on_skip xxx 参数...}      — 跳过过场时执行 xxx
///
/// C# 侧注册效果：
///   DialogCommands.Register("xxx", (player, level, param) => SomeRoutine(...));
/// </summary>
public static class DialogCommands
{
    /// <summary>指令前缀。Dialog 中所有 {corre_xxx} 形式的指令都会被框架捕获。</summary>
    public const string Prefix = "corre";

    /// <summary>跳过指令名（作用于任意已注册指令）。</summary>
    public const string OnSkip = "on_skip";

    /// <summary>
    /// 指令注册表：指令名（小写，不含前缀）→ 效果协程工厂。
    /// 工厂签名 (Player, Level, List&lt;string&gt; 参数) → ien。
    /// </summary>
    public static readonly Dictionary<string, Func<Player, Level, List<string>, ien>> Triggers = new();

    /// <summary>
    /// 外部模块的指令解析回调：(指令名, 参数, 节点列表) → 是否已处理。
    /// 返回 true 表示该指令已被外部模块消费。
    /// </summary>
    internal static Func<string, List<string>, List<FancyText.Node>, bool> CustomParseHandler;

    // ==================== 节点 ====================

    /// <summary>对话中遇到的自定义指令节点（承载任意 {corre_xxx} 指令）。</summary>
    public class CorreTriggerNode : FancyText.Trigger
    {
        /// <summary>指令名（不含前缀，如 "walk"、"set_flag"）。</summary>
        public readonly string ID = "";
        public readonly List<string> Params = new();
        /// <summary>是否并发执行（~ 前缀），不阻塞对话。</summary>
        public readonly bool Concurrent;

        public CorreTriggerNode(List<string> rawParams, bool silent, bool concurrent)
        {
            Silent = silent;
            Concurrent = concurrent;

            if (rawParams.Count == 0)
            {
                Log.Warn($"Found empty {Prefix} trigger!");
            }
            else
            {
                ID = rawParams[0];
                Params = rawParams.GetRange(1, rawParams.Count - 1);
            }
        }
    }

    /// <summary>跳过过场时要执行的指令节点。</summary>
    public class CorreRunOnSkipNode : FancyText.Node
    {
        public readonly string ID = "";
        public readonly List<string> Params = new();

        public CorreRunOnSkipNode(List<string> rawParams)
        {
            if (rawParams.Count == 0)
            {
                Log.Warn("CorreWithCare", $"Found empty {Prefix}_{OnSkip}!");
            }
            else
            {
                ID = rawParams[0];
                Params = rawParams.GetRange(1, rawParams.Count - 1);
            }
        }
    }

    // ==================== 钩子生命周期 ====================

    [Load]
    public static void Load()
    {
        IL.Celeste.FancyText.Parse += ParseCorreTriggers;
        On.Celeste.Textbox.ctor_string_Language_Func1Array += AddCorreEvents;
        On.Celeste.Textbox.Update += InstallPendingEvents;
        On.Celeste.Level.SkipCutscene += SkipCutscene;
    }

    [Unload]
    public static void Unload()
    {
        IL.Celeste.FancyText.Parse -= ParseCorreTriggers;
        On.Celeste.Textbox.ctor_string_Language_Func1Array -= AddCorreEvents;
        On.Celeste.Textbox.Update -= InstallPendingEvents;
        On.Celeste.Level.SkipCutscene -= SkipCutscene;
    }

    // ==================== 解析层：FancyText.Parse IL 钩子 ====================

    /// <summary>在 FancyText.Parse 内部识别所有 {corre_xxx ...} 形式的指令并转为节点。</summary>
    private static void ParseCorreTriggers(ILContext il)
    {
        var cursor = new ILCursor(il);
        if (cursor.TryGotoNext(MoveType.Before, instr => instr.MatchLdstr("savedata")))
        {
            cursor.Emit(OpCodes.Ldarg_0); // this (FancyText)
            cursor.Emit(OpCodes.Ldloc_S, il.Method.Body.Variables[7]); // s
            cursor.Emit(OpCodes.Ldloc_S, il.Method.Body.Variables[8]); // stringList
            cursor.EmitDelegate(HandleParse);
        }
    }

    /// <summary>
    /// 先交给 CustomParseHandler处理指令，未处理则按 on_skip 或者 普通指令处理。
    /// 闭合标签 {/corre_xxx}{/corre_hide}解析，解析后 s="/corre_hide"，
    /// 通过 cmd 传 "/xxx"（带前导斜杠）让CustomParseHandler识别为闭合。
    /// </summary>
    private static void HandleParse(FancyText text, string s, List<string> vals)
    {
        var parserData = new DynamicData(text);
        FancyText.Text group = parserData.Get<FancyText.Text>("group");
        List<FancyText.Node> nodes = group.Nodes;

        string baseName = s;
        bool silent = false, concurrent = false;
        if (baseName.StartsWith("&")) { silent = true; baseName = baseName[1..]; }
        else if (baseName.StartsWith("~")) { concurrent = true; baseName = baseName[1..]; }

        // 识别闭合标签 {/corre_xxx}：前导斜杠，去掉后判断名前缀
        bool closing = baseName.StartsWith("/");
        string name = closing ? baseName[1..] : baseName;

        if (!name.StartsWith(Prefix + "_"))
            return;

        string cmd = name[(Prefix.Length + 1)..];
        string dispatchCmd = closing ? "/" + cmd : cmd;

        // 外部模块优先（如 DialogChoices 的 corre_choice、corre_hide 的闭合）
        if (CustomParseHandler?.Invoke(dispatchCmd, vals, nodes) == true)
            return;

        if (cmd == OnSkip)
            nodes.Add(new CorreRunOnSkipNode(vals));
        else
        {
            // vals 只有参数，把指令名补回首位
            List<string> nodeParams = new List<string>(vals.Count + 1) { cmd };
            nodeParams.AddRange(vals);
            nodes.Add(new CorreTriggerNode(nodeParams, silent, concurrent));
        }
    }

    // ==================== 事件层：Textbox 构造钩子 ====================

    /// <summary>Textbox 构造时把 CorreTrigger 节点转换为事件协程，登记待首次 Update 时安装进 events。</summary>
    private static void AddCorreEvents(On.Celeste.Textbox.orig_ctor_string_Language_Func1Array orig,
        Textbox self, string dialog, Language language, Func<ien>[] events)
    {
        orig(self, dialog, language, events);

        var selfData = new DynamicData(self);
        var text = selfData.Get<FancyText.Text>("text");

        var correNodes = new List<FancyText.Trigger>();
        var correEvents = new List<Func<ien>>();

        foreach (var node in text.Nodes)
        {
            if (node is CorreTriggerNode trg)
            {
                Level level = Engine.Scene as Level;
                var cutscene = Get(trg.ID, level?.Tracker.GetEntity<Player>(), level, trg.Params);
                var copy = cutscene; // 避免闭包自引用
                if (trg.Concurrent)
                    cutscene = () => WrapCoroutine(copy());
                correNodes.Add(trg);
                correEvents.Add(cutscene);
            }
        }

        if (correEvents.Count > 0)
            QueueEvents(self, correNodes, correEvents);
    }

    // ==================== 事件安装：延后到 Textbox 首次 Update ====================

    private const string PendingEventsKey = "CorreWithCare:PendingEvents";

    internal sealed class PendingEvent
    {
        public FancyText.Trigger Node;
        public Func<ien> Event;
    }

    /// <summary>
    /// 登记待追加进 events 的事件（节点 + 协程工厂）。
    /// 不在构造钩子里直接写入：其他 Mod 的 Textbox 构造后置钩子（如 PrismaticHelper）
    /// 会用旧的 events 参数整体重建 events 字段，把先写入的事件覆盖掉。
    /// 延后到 Textbox 首次 Update（此时所有构造钩子都已结束）再统一追加。
    /// </summary>
    internal static void QueueEvents(Textbox self, IReadOnlyList<FancyText.Trigger> nodes, IReadOnlyList<Func<ien>> events)
    {
        DynamicData selfData = new(self);
        if (!selfData.TryGet(PendingEventsKey, out List<PendingEvent> pending) || pending == null)
        {
            pending = new List<PendingEvent>();
            selfData.Set(PendingEventsKey, pending);
        }

        for (int i = 0; i < nodes.Count && i < events.Count; i++)
            pending.Add(new PendingEvent { Node = nodes[i], Event = events[i] });
    }

    /// <summary>Textbox 首次 Update：把登记的 CWC 事件追加到 events 末尾并写好节点 Index。</summary>
    private static void InstallPendingEvents(On.Celeste.Textbox.orig_Update orig, Textbox self)
    {
        DynamicData selfData = new(self);
        if (selfData.TryGet(PendingEventsKey, out List<PendingEvent> pending) && pending != null)
        {
            selfData.Set(PendingEventsKey, (List<PendingEvent>)null);

            if (pending.Count > 0)
            {
                var currentEvents = selfData.Get<Func<ien>[]>("events") ?? new Func<ien>[0];
                var newEvents = new Func<ien>[currentEvents.Length + pending.Count];
                Array.Copy(currentEvents, newEvents, currentEvents.Length);
                for (int i = 0; i < pending.Count; i++)
                {
                    pending[i].Node.Index = currentEvents.Length + i;
                    newEvents[currentEvents.Length + i] = pending[i].Event;
                }

                selfData.Set("events", newEvents);
            }
        }

        orig(self);
    }

    // ==================== 跳过处理 ====================

    private static void SkipCutscene(On.Celeste.Level.orig_SkipCutscene orig, Level self)
    {
        var player = self.Tracker.GetEntity<Player>();
        self.Entities.With<Textbox>(textbox =>
        {
            DynamicData boxData = new(textbox);
            List<FancyText.Node> nodes = boxData.Get<FancyText.Text>("text").Nodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] is CorreRunOnSkipNode skip)
                {
                    var cutscene = Get(skip.ID, player, self, skip.Params)();
                    while (cutscene.MoveNext())
                        ; // 跳过时立即跑完，不做延迟
                }
            }
        });
        
        orig(self);
    }

    // ==================== 注册 ====================

    /// <summary>注册一个指令效果（无 mod 前缀）。指令名不含 corre_ 前缀。</summary>
    public static void Register(string triggerName, Func<Player, Level, List<string>, ien> effect)
    {
        Register(null, triggerName, effect);
    }

    /// <summary>注册一个指令效果，支持 "modname:triggername" 前缀区分。</summary>
    public static void Register(string modName, string triggerName, Func<Player, Level, List<string>, ien> effect)
    {
        if (!string.IsNullOrWhiteSpace(modName))
            Triggers[modName.Trim().ToLower() + ":" + triggerName.Trim().ToLower()] = effect;
        else
            Triggers[triggerName.Trim().ToLower()] = effect;
    }

    /// <summary>按指令 ID 查找效果；找不到返回空协程。</summary>
    public static Func<ien> Get(string id, Player player, Level level, List<string> p)
    {
        static ien nothing()
        {
            yield return null;
        }

        string clean = id?.Trim()?.ToLower() ?? "";
        if (Triggers.TryGetValue(clean, out var trigger))
            return () => trigger(player, level, p);
        return nothing;
    }

    // ==================== 参数解析 ====================

    public static float GetFloatParam(List<string> strings, int index, float def = 0)
    {
        return strings.Count <= index ? def : (float.TryParse(strings[index], out float amnt) ? amnt : def);
    }

    public static string GetStringParam(List<string> strings, int index, string def = "")
    {
        return strings.Count <= index ? def : strings[index];
    }

    public static bool GetBoolParam(List<string> strings, int index, bool def = false)
    {
        if (strings.Count <= index) return def;
        return bool.TryParse(strings[index], out bool b) ? b : def;
    }

    public static vec2? GetVectorParam(List<string> strings, int index, vec2? def = null)
    {
        if (strings.Count > index)
        {
            string[] parts = strings[index].Split(',');
            if (parts.Length == 2 && float.TryParse(parts[0], out float x) && float.TryParse(parts[1], out float y))
                return new vec2(x, y);
        }

        return def;
    }

    // ==================== 辅助 ====================

    /// <summary>把协程包到一个临时实体上运行，实现并发（不阻塞对话）。</summary>
    public static ien WrapCoroutine(ien routine)
    {
        Entity entity = new();
        entity.Add(new Coroutine(routine));
        Engine.Scene.Add(entity);
        yield return null;
    }
}
