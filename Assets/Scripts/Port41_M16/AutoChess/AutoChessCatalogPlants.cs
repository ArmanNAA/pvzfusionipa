using System.Collections.Generic;
using PlantType = MixData.PlantType;

namespace AutoChess
{
    internal static class AutoChessCatalogPlants
    {
        internal static PlantData[] CreateAll60() => new PlantData[]
        {
            new BambooDragon(), new Cactus(), new CattailLour(), new CattailPlant(), new Chomper(), new ChomperPumpkin(), new CobCannon(), new Cornpult(), new DoomPeashooter(), new ElectricOnion(), new EmeraldUmbrella(), new EndoFlame(), new EndoFlameGirl(), new Garlic(), new GarlicSniper(), new Garlicfume(), new GoldCabbage(), new GoldCorn(), new GoldMagnet(), new GoldMelon(), new IceGloom(), new IceScaredy(), new JackboxStar(), new JalaCaltrop(), new LanternPumpkin(), new LanternUmbrella(), new LaserUmbrella(), new Marigold(), new MelonNut(), new Melonpult(), new NutChomper(), new ObsidianJalapeno(), new PeaFume(), new Plantern(), new SnowPeaShooter(), new StarFruit(), new StarNut(), new Sunflower(), new SuperCherryShooter(), new SuperChomper(), new SuperMachineNut(), new SuperSnowGatling(), new ThreeMine(), new ThreePeater(), new TorchWood(), new UltimateBigChomper(), new UltimateBigGatling(), new UltimateBigSniper(), new UltimateCannon(), new UltimateChomper(), new UltimateCorn(), new UltimateExplodeCannon(), new UltimateHelmetGatling(), new UltimateJalapeno(), new UltimateLanternSplit(), new UltimateMelon(), new UltimateSpruce(), new UltimateStar(), new UltimateSunflower(), new WallNut()
        };
    }

    public class BambooDragon : PlantData
    {
        public override int Cost => 5;
        public override string Description => "小飞龙的召唤频率增加";
        public override PlantType PlantType => (PlantType)979;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.仙舟, SynergyType.群攻 };
        public override string Title => "神威";
    }
    public class Cactus : PlantData
    {
        public override int Cost => 1;
        public override string Description => "我方植物损失生命值时，仙人掌可积攒充能层数，以释放大招攻击敌人";
        public override PlantType PlantType => (PlantType)21;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.星核猎手, SynergyType.燃血 };
        public override string Title => "玉石俱焚";
    }
    public class CattailLour : PlantData
    {
        public override int Cost => 5;
        public override string Description => "每次击杀敌人有概率获得金币，我方小队击杀敌人后也会释放僚机，敌人受到的伤害提高";
        public override PlantType PlantType => (PlantType)926;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.公司, SynergyType.追击_追踪子弹 };
        public override string Title => "猪市";
    }
    public class CattailPlant : PlantData
    {
        public override int Cost => 3;
        public override string Description => "攻击可以使敌人易伤，并触发多次射击";
        public override PlantType PlantType => (PlantType)1067;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.银河学者, SynergyType.星间旅人, SynergyType.追击_追踪子弹 };
        public override string Title => "饱和式提问";
    }
    public class Chomper : PlantData
    {
        public override int Cost => 1;
        public override string Description => "吞噬僵尸可时战神行动提前";
        public override PlantType PlantType => (PlantType)5;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.仙舟, SynergyType.战技点_吞咽 };
        public override string Title => "大嘴一咬，福祸自招";
    }
    public class ChomperPumpkin : PlantData
    {
        public override int Cost => 3;
        public override string Description => "出场自带点数，点数上限增加";
        public override PlantType PlantType => (PlantType)1327;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.夜之半神, SynergyType.战技点_吞咽 };
        public override string Title => "护你左右";
    }
    public class CobCannon : PlantData
    {
        public override int Cost => 2;
        public override string Description => "每次攻击后，提供伤害加成，敌人受到的伤害增加";
        public override PlantType PlantType => (PlantType)1120;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.昼之半神, SynergyType.群攻, SynergyType.量子同频_冷却 };
        public override string Title => "火箭发射";
    }
    public class Cornpult : PlantData
    {
        public override int Cost => 1;
        public override string Description => "黄油概率提高，被黄油命中的僵尸会成为追踪子弹的集火目标";
        public override PlantType PlantType => (PlantType)28;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.夜之半神, SynergyType.追击_追踪子弹, SynergyType.减益 };
        public override string Title => "黄油投手";
    }
    public class DoomPeashooter : PlantData
    {
        public override int Cost => 3;
        public override string Description => "攻击附带余烬效果，并在可发射毁灭菇子弹";
        public override PlantType PlantType => (PlantType)1194;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.仙舟, SynergyType.击破_快速射击 };
        public override string Title => "禁忌之力";
    }
    public class EmeraldUmbrella : PlantData
    {
        public override int Cost => 4;
        public override string Description => "斩杀失败时也能造成5000真实伤害";
        public override PlantType PlantType => (PlantType)916;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.列车同行, SynergyType.能量_金咖啡豆 };
        public override string Title => "欧拉！";
    }
    public class EndoFlame : PlantData
    {
        public override int Cost => 2;
        public override string Description => "不再因为生成肥料而消失，但有冷却时间";
        public override PlantType PlantType => (PlantType)254;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.盛会之星, SynergyType.量子同频_冷却, SynergyType.战技点_吞咽 };
        public override string Title => "高效肥料";
    }
    public class EndoFlameGirl : PlantData
    {
        public override int Cost => 4;
        public override string Description => "攻击造成范围伤害，并削减敌人的护甲";
        public override PlantType PlantType => (PlantType)242;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.量子同频_冷却, SynergyType.星核猎手 };
        public override string Title => "全域封禁";
    }
    public class Garlic : PlantData
    {
        public override int Cost => 1;
        public override string Description => "被敌人啃食时，令敌人进入中毒效果";
        public override PlantType PlantType => (PlantType)29;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.贝洛伯格, SynergyType.星间旅人, SynergyType.持续伤害 };
        public override string Title => "蒜毒骤发";
    }
    public class GarlicSniper : PlantData
    {
        public override int Cost => 4;
        public override string Description => "攻击后为目标叠加持续蒜毒，并使地方被攻击后对范围内敌人额外造成持续蒜毒";
        public override PlantType PlantType => (PlantType)1329;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.昼之半神, SynergyType.持续伤害 };
        public override string Title => "深海回响";
    }
    public class GoldCabbage : PlantData
    {
        public override int Cost => 2;
        public override string Description => "命中目标后为我方小队叠加增益，大招造成额外伤害";
        public override PlantType PlantType => (PlantType)1135;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.星间旅人, SynergyType.群攻, SynergyType.能量_金咖啡豆 };
        public override string Title => "菜菜与共";
    }
    public class GoldMagnet : PlantData
    {
        public override int Cost => 3;
        public override string Description => "吸引子弹可以提高子弹伤害，并提供更多金币";
        public override PlantType PlantType => (PlantType)1150;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.列车同行, SynergyType.盛会之星, SynergyType.能量_金咖啡豆 };
        public override string Title => "护你左右";
    }
    public class GoldMelon : PlantData
    {
        public override int Cost => 1;
        public override string Description => "攻击力随攻速增加而增加";
        public override PlantType PlantType => (PlantType)1142;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.昼之半神, SynergyType.能量_金咖啡豆 };
        public override string Title => "金瓜如梦";
    }
    public class IceGloom : PlantData
    {
        public override int Cost => 3;
        public override string Description => "对陷入减速状态的敌人施加标记，攻击消耗标记造成额外伤害，攻击范围提高";
        public override PlantType PlantType => (PlantType)1072;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.巡海游侠, SynergyType.减益 };
        public override string Title => "飞雷紫";
    }
    public class LanternPumpkin : PlantData
    {
        public override int Cost => 2;
        public override string Description => "使队友获得龙灵，队友攻击时，获得基于光照等级的护盾";
        public override PlantType PlantType => (PlantType)1087;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.夜之半神, SynergyType.护盾 };
        public override string Title => "龙灵在天";
    }
    public class LanternUmbrella : PlantData
    {
        public override int Cost => 3;
        public override string Description => "格挡子弹时会使周围植物回复生命值，并使其造成的攻击力提高";
        public override PlantType PlantType => (PlantType)1185;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.贝洛伯格, SynergyType.治疗 };
        public override string Title => "爱的礼物";
    }
    public class LaserUmbrella : PlantData
    {
        public override int Cost => 4;
        public override string Description => "治疗范围增加到全屏";
        public override PlantType PlantType => (PlantType)937;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.星间旅人, SynergyType.治疗 };
        public override string Title => "生生不息";
    }
    public class Marigold : PlantData
    {
        public override int Cost => 1;
        public override string Description => "可以使用金咖啡豆释放大招，为我方植物积攒能力，并使其攻击力提高";
        public override PlantType PlantType => (PlantType)31;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.仙舟, SynergyType.能量_金咖啡豆, SynergyType.治疗 };
        public override string Title => "玉石俱焚";
    }
    public class MelonNut : PlantData
    {
        public override int Cost => 2;
        public override string Description => "释放攻击时使生命值上限永久提高，生命上限使受伤充能额外提高";
        public override PlantType PlantType => (PlantType)1261;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.夜之半神, SynergyType.燃血 };
        public override string Title => "沐浴神血";
    }
    public class Melonpult : PlantData
    {
        public override int Cost => 1;
        public override string Description => "在敌人血量低于50%时额外发射子弹，并在敌人被消灭后永久提高前后台强度";
        public override PlantType PlantType => (PlantType)32;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.银河学者, SynergyType.群攻 };
        public override string Title => "生瓜蛋子";
    }
    public class NutChomper : PlantData
    {
        public override int Cost => 2;
        public override string Description => "攻击会同时削减僵尸的护甲";
        public override PlantType PlantType => (PlantType)1012;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.列车同行, SynergyType.仙舟, SynergyType.战技点_吞咽 };
        public override string Title => "破甲尖刺";
    }
    public class ObsidianJalapeno : PlantData
    {
        public override int Cost => 2;
        public override string Description => "在场时记录全场植物的治疗量，爆炸时基于治疗量造成额外伤害并治疗全体植物";
        public override PlantType PlantType => (PlantType)1173;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.昼之半神, SynergyType.治疗, SynergyType.燃血 };
        public override string Title => "黑曜护体";
    }
    public class PeaFume : PlantData
    {
        public override int Cost => 2;
        public override string Description => "加速提供更高伤害，同时治疗生命值较低的植物";
        public override PlantType PlantType => (PlantType)1298;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.狼狩, SynergyType.击破_快速射击, SynergyType.治疗 };
        public override string Title => "加速喷雾";
    }
    public class Plantern : PlantData
    {
        public override int Cost => 1;
        public override string Description => "我方小队攻击敌人后，治疗我方低生命值目标";
        public override PlantType PlantType => (PlantType)20;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.狼狩, SynergyType.减益, SynergyType.治疗 };
        public override string Title => "燎烟古方";
    }
    public class SnowPeaShooter : PlantData
    {
        public override int Cost => 2;
        public override string Description => "羁绊的充能速度提高，我方小队的伤害和射速提高";
        public override PlantType PlantType => (PlantType)1034;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.银河学者, SynergyType.击破_快速射击 };
        public override string Title => "傲雪残梅";
    }
    public class StarFruit : PlantData
    {
        public override int Cost => 1;
        public override string Description => "发射的子弹附带追踪效果";
        public override PlantType PlantType => (PlantType)23;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.狼狩, SynergyType.追击_追踪子弹 };
        public override string Title => "大捷！大捷！";
    }
    public class StarNut : PlantData
    {
        public override int Cost => 2;
        public override string Description => "随时间提供更多护盾，我方小队伤害提高";
        public override PlantType PlantType => (PlantType)1257;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.公司, SynergyType.追击_追踪子弹, SynergyType.护盾 };
        public override string Title => "博弈论";
    }
    public class SuperCherryShooter : PlantData
    {
        public override int Cost => 3;
        public override string Description => "造成更高的伤害，我方小队造成的伤害提高";
        public override PlantType PlantType => (PlantType)1005;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.昼之半神, SynergyType.群攻 };
        public override string Title => "护你左右";
    }
    public class SuperChomper : PlantData
    {
        public override int Cost => 3;
        public override string Description => "超级大嘴花的攻击力提高，斩杀线也提高";
        public override PlantType PlantType => (PlantType)1013;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.贝洛伯格, SynergyType.量子同频_冷却 };
        public override string Title => "弱者斩杀";
    }
    public class SuperMachineNut : PlantData
    {
        public override int Cost => 5;
        public override string Description => "我方小队受到伤害时为鱼丸提供能量，释放能量以回复生命值，并发动反击";
        public override PlantType PlantType => (PlantType)1151;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.狼狩, SynergyType.能量_金咖啡豆 };
        public override string Title => "以剑为盾";
    }
    public class SuperSnowGatling : PlantData
    {
        public override int Cost => 4;
        public override string Description => "被减速的敌人受到攻击时获得能量，满能量后释放大招攻击敌人";
        public override PlantType PlantType => (PlantType)1165;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.仙舟, SynergyType.狼狩, SynergyType.减益 };
        public override string Title => "天河本怒涛";
    }
    public class ThreeMine : PlantData
    {
        public override int Cost => 2;
        public override string Description => "可以按星级为前台驯海游侠提供的羁绊增益";
        public override PlantType PlantType => (PlantType)1240;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.巡海游侠, SynergyType.追击_追踪子弹 };
        public override string Title => "贪婪之手";
    }
    public class ThreePeater : PlantData
    {
        public override int Cost => 1;
        public override string Description => "每次发射的豆量提高";
        public override PlantType PlantType => (PlantType)14;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.巡海游侠, SynergyType.击破_快速射击 };
        public override string Title => "三重打击";
    }
    public class TorchWood : PlantData
    {
        public override int Cost => 1;
        public override string Description => "点燃的豌豆升至红火状态";
        public override PlantType PlantType => (PlantType)18;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.盛会之星, SynergyType.击破_快速射击 };
        public override string Title => "高温灼烧";
    }
    public class UltimateBigChomper : PlantData
    {
        public override int Cost => 4;
        public override string Description => "开启晶矿可以获得强化";
        public override PlantType PlantType => (PlantType)951;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.星间旅人, SynergyType.战技点_吞咽 };
        public override string Title => "流量为王";
    }
    public class UltimateBigGatling : PlantData
    {
        public override int Cost => 4;
        public override string Description => "大招回复的生命值提高，普通攻击获得更多能量，造成更高的伤害";
        public override PlantType PlantType => (PlantType)927;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.夜之半神, SynergyType.燃血 };
        public override string Title => "荒芜流淌";
    }
    public class UltimateBigSniper : PlantData
    {
        public override int Cost => 4;
        public override string Description => "场上敌人越多，全队幸运一击的伤害越高";
        public override PlantType PlantType => (PlantType)946;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.夜之半神, SynergyType.燃血 };
        public override string Title => "精准打击";
    }
    public class UltimateCannon : PlantData
    {
        public override int Cost => 5;
        public override string Description => "进入战斗时获得追忆，并强化所有投手植物的角色赋能效果，获得词条绝对力量";
        public override PlantType PlantType => (PlantType)915;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.昼之半神, SynergyType.夜之半神 };
        public override string Title => "爱与黄金";
    }
    public class UltimateChomper : PlantData
    {
        public override int Cost => 5;
        public override string Description => "每第5次攻击强制触发吞噬";
        public override PlantType PlantType => (PlantType)903;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.星间旅人, SynergyType.战技点_吞咽 };
        public override string Title => "幻想崩坏";
    }
    public class UltimateCorn : PlantData
    {
        public override int Cost => 5;
        public override string Description => "黑洞爆炸会延后战斗结束倒计时";
        public override PlantType PlantType => (PlantType)943;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.列车同行, SynergyType.减益 };
        public override string Title => "黑洞领域";
    }
    public class UltimateExplodeCannon : PlantData
    {
        public override int Cost => 5;
        public override string Description => "每个一段时间获得一个究极红温帝果";
        public override PlantType PlantType => (PlantType)953;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.贝洛伯格, SynergyType.燃血 };
        public override string Title => "力量会给予希望";
    }
    public class UltimateHelmetGatling : PlantData
    {
        public override int Cost => 4;
        public override string Description => "攻击造成范围伤害";
        public override PlantType PlantType => (PlantType)985;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.巡海游侠, SynergyType.击破_快速射击 };
        public override string Title => "清空弹匣";
    }
    public class UltimateJalapeno : PlantData
    {
        public override int Cost => 4;
        public override string Description => "全场植物按百分比分摊伤害，我方小队幸运一击伤害提高，新增固定时间获得充能";
        public override PlantType PlantType => (PlantType)977;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.仙舟, SynergyType.治疗, SynergyType.量子同频_冷却 };
        public override string Title => "斩将祭旗";
    }
    public class UltimateLanternSplit : PlantData
    {
        public override int Cost => 5;
        public override string Description => "出场时获得究极路灯花，超新星爆发的能量需求和伤害降低";
        public override PlantType PlantType => (PlantType)984;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.星核猎手, SynergyType.击破_快速射击 };
        public override string Title => "点燃大海";
    }
    public class UltimateMelon : PlantData
    {
        public override int Cost => 5;
        public override string Description => "蒜毒叠加的层数提高";
        public override PlantType PlantType => (PlantType)914;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.盛会之星, SynergyType.持续伤害 };
        public override string Title => "窥视奥纪";
    }
    public class UltimateSpruce : PlantData
    {
        public override int Cost => 4;
        public override string Description => "究极云杉会提供更多护盾，并提高拥有大量护盾目标的攻击力";
        public override PlantType PlantType => (PlantType)947;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.贝洛伯格, SynergyType.护盾 };
        public override string Title => "冰雪之志";
    }
    public class UltimateStar : PlantData
    {
        public override int Cost => 4;
        public override string Description => "使我方小队造成的伤害提高，释放大流星时造成额外伤害";
        public override PlantType PlantType => (PlantType)909;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.盛会之星, SynergyType.追击_追踪子弹 };
        public override string Title => "天河本怒涛";
    }
    public class UltimateSunflower : PlantData
    {
        public override int Cost => 4;
        public override string Description => "释放攻击后生阳光额外攻击，会基于场上向日葵的数量增加攻击段数";
        public override PlantType PlantType => (PlantType)954;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.银河学者, SynergyType.群攻 };
        public override string Title => "双子奇兵";
    }
    public class WallNut : PlantData
    {
        public override int Cost => 1;
        public override string Description => "持续为周围3x3低血量植物提供护盾";
        public override PlantType PlantType => (PlantType)3;
        public override List<SynergyType> Synergy => new List<SynergyType> { SynergyType.列车同行, SynergyType.护盾 };
        public override string Title => "本坚果保护你！";
    }
}
