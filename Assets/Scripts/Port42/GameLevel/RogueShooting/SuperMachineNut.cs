using System.Collections.Generic;
using UI;
using PlantType = MixData.PlantType;

namespace GameLevel.RogueShooting
{
    public class SuperMachineNut : MachineNut
    {
        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1151;
            public override string Title => "质变：连环爆炸";
            public override string Description => TravelDictionary.advancedBuffsText.TryGetValue((AdvBuff)0x2F01, out string desc) ? desc : string.Empty;
            public override Quality Rarity => Quality.diamond;
            public override int MaxCount => 1;
            public override float AppearWeight => 0.05f;

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff((AdvBuff)0x2F01);
            }
        }

        private class UniqueBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)1151;
            public override string Title => "强化：炸弹专家";
            public override string Description => PlantName + "有概率发射超大号保龄球炸弹，造成毁天灭地的伤害，多选提高概率";
            public override Quality Rarity => Quality.gold;
            public override float AppearWeight => 0.33f;

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(1));
            }
        }

        public override PlantType PlantType => (PlantType)1151;

        public override string Role => "输出/防御";

        public override List<BaseBuff> Buffs => new List<BaseBuff>
        {
            new DamageBuff(PlantType),
            new SpeedBuff(PlantType),
            new UniqueBuff(),
            new SuperBuff()
        };
    }
}
