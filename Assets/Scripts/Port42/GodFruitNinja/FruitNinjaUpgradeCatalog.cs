using System.Collections.Generic;

namespace GodFruitNinja
{
    public static class FruitNinjaUpgradeCatalog
    {
        private static readonly Dictionary<FruitUpgrade, string> names = new Dictionary<FruitUpgrade, string>
        {
            { FruitUpgrade.Power, "力量" },
            { FruitUpgrade.Speed, "速度" },
            { FruitUpgrade.Quantity, "数量" },
            { FruitUpgrade.BigBlade, "大刀" },
            { FruitUpgrade.LingeringBlade, "延迟刀" },
            { FruitUpgrade.AutoBlade, "自动刀" },
            { FruitUpgrade.LeftLaunch, "左侧来瓜" },
            { FruitUpgrade.RightLaunch, "右侧来瓜" },
            { FruitUpgrade.TopLaunch, "天降西瓜" },
            { FruitUpgrade.Luck, "幸运" },
            { FruitUpgrade.Investment, "合理投资" },
            { FruitUpgrade.BigMelon, "巨型西瓜" },
            { FruitUpgrade.SplitMelon, "分裂瓜" },
            { FruitUpgrade.Rebound, "回弹" },
            { FruitUpgrade.IceUnlock, "获得冰瓜" },
            { FruitUpgrade.FireUnlock, "获得火瓜" },
            { FruitUpgrade.IronUnlock, "获得铁瓜" },
            { FruitUpgrade.HypnoUnlock, "获得魅惑瓜" },
            { FruitUpgrade.GoldUnlock, "获得金瓜" },
            { FruitUpgrade.DoomUnlock, "获得毁灭瓜" },
            { FruitUpgrade.GarlicUnlock, "获得蒜瓜" },
            { FruitUpgrade.IcePower, "冰瓜专属" },
            { FruitUpgrade.IceMutation, "绝对零度" },
            { FruitUpgrade.FirePower, "火瓜专属" },
            { FruitUpgrade.FireMutation, "浴火再生" },
            { FruitUpgrade.IronPower, "铁瓜专属" },
            { FruitUpgrade.IronMutation, "摧甲重击" },
            { FruitUpgrade.HypnoPower, "魅惑瓜专属" },
            { FruitUpgrade.HypnoMutation, "黑橄榄援军" },
            { FruitUpgrade.GoldPower, "金瓜专属" },
            { FruitUpgrade.GoldMutation, "金雨追猎" },
            { FruitUpgrade.DoomPower, "毁灭瓜专属" },
            { FruitUpgrade.DoomMutation, "终焉连爆" },
            { FruitUpgrade.GarlicPower, "蒜瓜专属" },
            { FruitUpgrade.GarlicMutation, "三重蒜毒" },
            { FruitUpgrade.NutGuard, "战术：坚果护体" },
            { FruitUpgrade.PrecisionStrike, "战术：精准打击" },
            { FruitUpgrade.OrbitalStrike, "战术：轨道炮打击" },
        };

        public static string Name(FruitUpgrade upgrade)
        {
            if (names.TryGetValue(upgrade, out string value))
                return value;
            return upgrade.ToString();
        }
    }
}
