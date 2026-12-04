using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day7 : LevelData
    {
        public override string Name => "1-7";
        public override Level Level => Level.Day7;
        public override Level? PrerequisiteLevel => Level.Day6;
        public override PlantType? UnlockedReward => PlantType.Chomper;
        public override (int offered, int pick) FusionReward => (4, 1);
        public override int MaxWave => 20;

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_normal,
            ZombieType.Zombie_cone,
            ZombieType.Zombie_polevaulter_super
        };
    }
}
