using CorreWithCare.Core;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CorreWithCare;

public class CWCSettings : EverestModuleSettings
{
    [SettingSubMenu]
    public class CollectibleCoinSettings
    {
        /// <summary>
        /// 金币计数器同时显示的最大条数，超出的标签排队等待空位。
        /// </summary>
        [SettingRange(1, 20, true)]
        public int CorreCoinMaxSlots { get; set; } = 10;
        /// <summary>
        /// 金币计数器最上一条的屏幕 Y 坐标，其余各条按行高向下排列。
        /// 默认值沿用原实现：装有 DeathTracker 时下移以避免与其 HUD 重叠。
        /// </summary>
        [SettingRange(-1000, 1000, true)]
        public int CorreCoinDisplayerY { get; set; } =
            CWCModule.CheckDependency("DeathTracker", "1.0.0") ? 277 : 202;
        /// <summary>
        /// 金币计数器间隔
        /// </summary>
        [SettingRange(-1000, 1000, true)]
        public int CorreCoinRowHeight { get; set; } = 64;
    }
    public CollectibleCoinSettings CoinSettings { get; set; } = new();

    [SettingSubMenu]
    public class SparkyExplosionSetting
    {
        /// <summary>
        /// 触发爆炸的按键，默认对应原版「抓」键。
        /// </summary>
        [SettingName("SparkyHelper_Options_BulbAction")]
        [DefaultButtonBinding(Buttons.RightTrigger, Keys.Z)]
        public ButtonBinding BulbAction { get; set; }

        // 在这个子菜单里挂出「键盘配置 / 游戏手柄配置」两行
        public void CreateBulbActionEntry(TextMenuExt.SubMenu menu, bool inGame)
        {
            SubMenuBindings.Attach(menu, this);
        }
    }
    public SparkyExplosionSetting ExplosionSetting { get; set; } = new();

    [SettingSubMenu]
    public class PatchFixes
    {
        public bool DzhakeDecalFix { get; set; } = false;
        public bool MaddieHDBGFix { get; set; } = false;
    }
    [SettingInGame(false)]
    [SettingSubText("Corre_ExternalHelperFixes")]
    public PatchFixes Fixes { get; set; } = new();
}
