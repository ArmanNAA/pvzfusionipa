using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day15 : LevelData
    {
        public override string Name => "1-5b";
        public override Level Level => Level.Day15;
        public override Level? PrerequisiteLevel => Level.Day14;
        public override int MaxWave => 20;
        public override (int offered, int pick) FusionReward => (1, 1);

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_normal,
            ZombieType.Zombie_cone,
            ZombieType.Zombie_polevaulter,
            ZombieType.Zombie_bucket,
            ZombieType.Zombie_ironcone,
            ZombieType.Zombie_polevaulter_super
        };
    }
}
