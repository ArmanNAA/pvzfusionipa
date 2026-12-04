using System.Collections.Generic;
using UI;
using PlantType = MixData.PlantType;

namespace GameLevel.RogueShooting
{
    public class FearlessCattail : BaseConfig
    {
        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)314;
            public override string Title => "质变：微型核弹";
            public override string Description => "导弹命中时触发微型核爆，爆炸范围扩大。";
            public override Quality Rarity => Quality.diamond;
            public override int MaxCount => 1;
            public override float AppearWeight => 0.05f;

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff(AdvBuff.Shooting_无畏猫质变);
            }
        }

        private class UniqueBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)314;
            public override string Title => "强化：低语";
            public override string Description => PlantName + "速度转伤害的比例提高75%";
            public override Quality Rarity => Quality.gold;
            public override float AppearWeight => 0.33f;

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(1));
            }
        }

        public override PlantType PlantType => (PlantType)314;

        public override string Role => "输出";

        public override List<BaseBuff> Buffs => new List<BaseBuff>
        {
            new DamageBuff(PlantType),
            new SpeedBuff(PlantType),
            new UniqueBuff(),
            new SuperBuff()
        };

        public override void ReinforcePlant(Plant plant)
        {
        }
    }
}
