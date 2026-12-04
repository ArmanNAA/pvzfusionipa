using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day_gatlingSuperUpgrade : LevelData
    {
        public override string Name => "支线-机枪超进化";
        public override Level Level => Level.Day_gatlingSuperUpgrade;
        public override Level? PrerequisiteLevel => Level.Day_gatlingUpgrade;
        public override int MaxWave => 20;
        public override float ZombieCountMultiplier => 2f;

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_cone,
            ZombieType.Zombie_bucket,
            ZombieType.Zombie_ironcone,
            ZombieType.Zombie_polevaulter_bucket,
            ZombieType.Zombie_polevaulter_super
        };

        public override void OnAnimUIOver(Board board)
        {
            InGameText.Instance?.ShowText("通关后超级机枪射手射击时有概率释放大招", 5f, false, -400f);
        }
    }
}
