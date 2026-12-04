using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day3 : LevelData
    {
        public override string Name => "1-3";
        public override Level Level => Level.Day3;
        public override Level? PrerequisiteLevel => Level.Day2;
        public override PlantType? UnlockedReward => PlantType.Wallnut;
        public override (int offered, int pick) FusionReward => (4, 2);
        public override int StartSun => 150;
        public override int MaxWave => 10;
        public override float FirstWaveDelay => 20f;

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_normal,
            ZombieType.Zombie_cone
        };
    }
}
