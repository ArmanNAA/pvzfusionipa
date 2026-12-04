using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Survival_day : SurvivalLevelData
    {
        public override string Name => "生存模式：白天";
        public override Level Level => Level.Survival_day;
        public override int MaxRound => 5;
        public override Level? PrerequisiteLevel => Level.Day10;

        public override Dictionary<int, List<ZombieType>> SpawnsInRound => new Dictionary<int, List<ZombieType>>
        {
            [1] = new List<ZombieType>
            {
                ZombieType.Zombie_normal,
                ZombieType.Zombie_cone,
                ZombieType.Zombie_bucket
            },
            [2] = new List<ZombieType>
            {
                ZombieType.Zombie_normal,
                ZombieType.Zombie_newspaper,
                ZombieType.Zombie_screendoor
            },
            [3] = new List<ZombieType>
            {
                ZombieType.Zombie_normal,
                ZombieType.Zombie_cone,
                ZombieType.Zombie_polevaulter
            },
            [4] = new List<ZombieType>
            {
                ZombieType.Zombie_screendoor,
                ZombieType.Zombie_ironcone,
                ZombieType.Zombie_polevaulter_bucket
            },
            [5] = new List<ZombieType>
            {
                ZombieType.Zombie_bucket,
                ZombieType.Zombie_ironcone,
                ZombieType.Zombie_polevaulter_super,
                ZombieType.Zombie_polevaulter_bucket,
                ZombieType.Zombie_bucket_screendoor
            }
        };
    }
}
