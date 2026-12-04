using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day_superChomper : LevelData
    {
        public override string Name => "支线-超级大嘴花";
        public override Level Level => Level.Day_superChomper;
        public override Level? PrerequisiteLevel => Level.Day9;
        public override float ZombieCountMultiplier => 1.5f;
        public override PlantType? UnlockedReward => PlantType.SuperChomper;
        public override int MaxWave => 20;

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
            InGameText.Instance?.ShowText("通关后解锁超级大嘴花合成", 5f, false, -400f);
        }
    }
}
