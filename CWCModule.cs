using Celeste.Mod.Helpers;
using CorreWithCare.Core;
using CorreWithCare.Utils;
using FMOD.Studio;
using MonoMod.ModInterop;
using System.Reflection;

namespace CorreWithCare;

public class CWCModule : EverestModule
{
    public const string Name = "CorreWithCare";

    public static CWCModule Instance;
    public override Type SettingsType => typeof(CWCSettings);
    public static CWCSettings Settings => (CWCSettings)Instance._Settings;
    public override Type SessionType => typeof(CWCSession);
    public static CWCSession Session => (CWCSession)Instance._Session;
    public override Type SaveDataType => typeof(CWCSaveData);
    public static CWCSaveData SaveData => (CWCSaveData)Instance._SaveData;

    public string ModDirectory
    {
        get => Path.Combine(Path.GetDirectoryName(FakeAssembly.GetFakeEntryAssembly().Location), $"Mods\\{Name}");
    }

    public CWCModule()
    {
        Instance = this;
    }

    public static bool CheckDependency(string modName, string minimumVersion)
    {
        EverestModuleMetadata meta = new()
        {
            Name = modName,
            Version = new Version(minimumVersion)
        };

        return Everest.Loader.DependencyLoaded(meta);
    }

    public static bool CheckDependency(string modName, string minimumVersion,
        out EverestModule module)
    {
        EverestModuleMetadata meta = new()
        {
            Name = modName,
            Version = new Version(minimumVersion)
        };

        return Everest.Loader.TryGetDependency(meta, out module);
    }

    public override void Load()
    {
        Log.Info("Corre is standing by");
        Instance = this;

        LoadingManager.Load();

        typeof(CorreWithCare.Imports.APIGravityHelper).ModInterop();
    }

    public override void Unload()
    {
        LoadingManager.Unload();
    }

    // Create Custom ChroniaHelper-styled Menu
    public override void CreateModMenuSection(TextMenu menu, bool inGame, EventInstance snapshot)
    {
        int start = menu.Items.Count;

        base.CreateModMenuSection(menu, inGame, snapshot);

        HideInGameEntries(menu, start, inGame);

        CorreQoLHUDs.Attach(menu, start);
    }

    // 隐藏带 [SettingInGame] 且与当前环境不符的条目
    // 框架只对普通设置项生效：[SettingSubMenu] 的属性即使在 CreateItem 里被跳过，也仍会生成子菜单
    private static void HideInGameEntries(TextMenu menu, int start, bool inGame)
    {
        List<string> labels = new();

        foreach (PropertyInfo property in typeof(CWCSettings).GetProperties())
        {
            SettingInGameAttribute attribute = property.GetCustomAttribute<SettingInGameAttribute>();

            if (attribute != null && attribute.InGame != inGame)
                labels.Add(EntryLabel(property));
        }

        if (labels.Count < 1)
            return;

        for (int i = menu.Items.Count - 1; i >= start; i--)
        {
            if (labels.Contains(EntryLabel(menu.Items[i])))
                menu.Items.RemoveAt(i);
        }

        menu.RecalculateSize();
    }

    // 与 EverestModule.CreateModMenuSection 内部算法一致的条目名还原
    private static string EntryLabel(PropertyInfo property)
    {
        string key = property.GetCustomAttribute<SettingNameAttribute>()?.Name
            ?? "modoptions_cwc_" + property.Name.ToLowerInvariant();

        return Celeste.Mod.Extensions.DialogCleanOrNull(key) ?? Celeste.Mod.Extensions.SpacedPascalCase(property.Name);
    }

    private static string EntryLabel(TextMenu.Item item)
    {
        return item switch
        {
            TextMenuExt.SubMenu submenu => submenu.Label,
            TextMenuExt.ButtonExt button => button.Label,
            TextMenu.Button button => button.Label,
            TextMenuExt.IntSlider slider => slider.Label,
            TextMenu.OnOff onOff => onOff.Label,
            TextMenu.Slider slider => slider.Label,
            _ => null
        };
    }
}