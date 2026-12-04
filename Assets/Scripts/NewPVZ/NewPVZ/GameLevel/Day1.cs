using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day1 : LevelData
    {
        public override string Name => "1-1";
        public override Level Level => Level.Day1;
        public override PlantType? UnlockedReward => PlantType.Sunflower;
        public override (int offered, int pick) FusionReward => (2, 2);
        public override int MaxWave => 7;
        public override int StartSun => 9999;
        public override float FirstWaveDelay => 3f;

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_normal
        };
    }
}
