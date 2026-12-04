using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day12 : LevelData
    {
        public override string Name => "1-2b";
        public override Level Level => Level.Day12;
        public override Level? PrerequisiteLevel => Level.Day11;
        public override int MaxWave => 20;
        public override (int offered, int pick) FusionReward => (3, 1);

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_normal,
            ZombieType.Zombie_polevaulter,
            ZombieType.Zombie_polevaulter_super
        };
    }
}
