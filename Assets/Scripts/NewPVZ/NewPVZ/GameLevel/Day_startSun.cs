using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day_startSun : LevelData
    {
        public override string Name => "支线-阳光升级";
        public override Level Level => Level.Day_startSun;
        public override Level? PrerequisiteLevel => Level.Day5;
        public override int MaxWave => 20;
        public override float ZombieCountMultiplier => 1.5f;

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_normal,
            ZombieType.Zombie_cone,
            ZombieType.Zombie_ironcone,
            ZombieType.Zombie_polevaulter_super
        };

        public override void OnAnimUIOver(Board board)
        {
            InGameText.Instance?.ShowText("通关后初始阳光永久+25", 5f, false, -400f);
        }
    }
}
