using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day6 : LevelData
    {
        public override string Name => "1-6";
        public override Level Level => Level.Day6;
        public override Level? PrerequisiteLevel => Level.Day5;
        public override (int offered, int pick) FusionReward => (3, 1);
        public override int MaxWave => 20;

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_normal,
            ZombieType.Zombie_cone,
            ZombieType.Zombie_polevaulter
        };
    }
}
