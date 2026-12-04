using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day14 : LevelData
    {
        public override string Name => "1-4b";
        public override Level Level => Level.Day14;
        public override Level? PrerequisiteLevel => Level.Day13;
        public override int MaxWave => 20;
        public override (int offered, int pick) FusionReward => (2, 1);

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_polevaulter_super,
            ZombieType.Zombie_polevaulter,
            ZombieType.Zombie_bucket,
            ZombieType.Zombie_newspaper
        };
    }
}
