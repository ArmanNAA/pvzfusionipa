using System.Collections.Generic;
using PlantType = MixData.PlantType;

namespace GameLevel.RogueShooting
{
    public class DoomNut : BaseConfig
    {
        public override PlantType PlantType => (PlantType)1236;

        public override string Role => "辅助";

        public override List<BaseBuff> Buffs => new List<BaseBuff>
        {
            new UpgradeBuff((PlantType)1236, (PlantType)0x1391)
        };

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null)
            {
                return;
            }

            plant.thePlantMaxHealth = 1;
            plant.thePlantHealth = 1;
        }
    }
}
