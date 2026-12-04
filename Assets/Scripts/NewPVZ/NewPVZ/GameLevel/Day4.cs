using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day4 : LevelData
    {
        public override string Name => "1-4";
        public override Level Level => Level.Day4;
        public override Level? PrerequisiteLevel => Level.Day3;
        public override (int offered, int pick) FusionReward => (2, 1);
        public override int MaxWave => 10;

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_normal,
            ZombieType.Zombie_cone
        };
    }
}
