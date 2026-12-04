using System;
using System.Collections.Generic;
using PlantType = MixData.PlantType;

namespace GameLevel.RogueShooting
{
    [Serializable]
    public class ShootingRecord
    {
        public float recordDuring;
        public PlantType basicPlant;
        public List<RecordMoving> movings;
        public List<RecordBuff> buffs;
        public List<RecordUpgrade> recordUpgrades;

        public ShootingRecord()
        {
            movings = new List<RecordMoving>();
            buffs = new List<RecordBuff>();
            recordUpgrades = new List<RecordUpgrade>();
        }
    }
}
