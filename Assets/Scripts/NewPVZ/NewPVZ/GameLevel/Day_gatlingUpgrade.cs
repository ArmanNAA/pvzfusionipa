using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day_gatlingUpgrade : LevelData
    {
        public override string Name => "支线-机枪升级";
        public override Level Level => Level.Day_gatlingUpgrade;
        public override Level? PrerequisiteLevel => Level.Day10;
        public override int MaxWave => 20;
        public override float ZombieCountMultiplier => 1.5f;
        public override PlantType? UnlockedReward => PlantType.SuperGatling;

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_cone,
            ZombieType.Zombie_bucket,
            ZombieType.Zombie_ironcone,
            ZombieType.Zombie_polevaulter_super
        };

        public override void OnAnimUIOver(Board board)
        {
            InGameText.Instance?.ShowText("通关后解锁超级机枪射手：一轮发射6发豌豆", 5f, false, -400f);
        }
    }
}
