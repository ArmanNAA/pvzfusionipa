using System.Collections.Generic;
using PlantType = MixData.PlantType;

namespace GameLevel.RogueShooting
{
    public class CherryMagnet : BaseConfig
    {
        public override PlantType PlantType => (PlantType)1166;

        public override string Role => "输出/辅助";

        public override List<BaseBuff> Buffs => new List<BaseBuff>
        {
            new UpgradeBuff((PlantType)1166, (PlantType)944)
        };

        public override void ReinforcePlant(Plant plant)
        {
        }
    }
}
