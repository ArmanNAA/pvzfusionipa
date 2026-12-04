using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day13 : LevelData
    {
        public override string Name => "1-3b";
        public override Level Level => Level.Day13;
        public override Level? PrerequisiteLevel => Level.Day12;
        public override int MaxWave => 20;
        public override (int offered, int pick) FusionReward => (3, 1);

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_polevaulter_bucket,
            ZombieType.Zombie_bucket,
            ZombieType.Zombie_ironcone,
            ZombieType.Zombie_screendoor,
            ZombieType.Zombie_bucket_screendoor
        };
    }
}
