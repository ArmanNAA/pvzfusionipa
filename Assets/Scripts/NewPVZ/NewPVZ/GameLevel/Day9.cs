using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day9 : LevelData
    {
        public override string Name => "1-9";
        public override Level Level => Level.Day9;
        public override Level? PrerequisiteLevel => Level.Day8;
        public override (int offered, int pick) FusionReward => (3, 1);
        public override int MaxWave => 20;

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_normal,
            ZombieType.Zombie_bucket,
            ZombieType.Zombie_cone,
            ZombieType.Zombie_polevaulter
        };
    }
}
