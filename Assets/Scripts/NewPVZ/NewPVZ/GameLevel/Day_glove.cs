using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day_glove : LevelData
    {
        public override string Name => "支线-手套解锁";
        public override Level Level => Level.Day_glove;
        public override Level? PrerequisiteLevel => Level.Day3;
        public override int MaxWave => 20;
        public override float ZombieCountMultiplier => 1.5f;

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_normal,
            ZombieType.Zombie_cone,
            ZombieType.Zombie_bucket
        };

        public override void OnAnimUIOver(Board board)
        {
            InGameText.Instance?.ShowText("通关后解锁手套", 5f, false, -400f);
        }
    }
}
