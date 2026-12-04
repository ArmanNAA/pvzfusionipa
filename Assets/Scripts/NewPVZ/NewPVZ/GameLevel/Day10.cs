using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day10 : LevelData
    {
        public override string Name => "1-10";
        public override Level Level => Level.Day10;
        public override Level? PrerequisiteLevel => Level.Day9;
        public override (int offered, int pick) FusionReward => (0, 0);
        public override int MaxWave => 20;
        public override float FirstWaveDelay => 3f;
        public override float ZombieCountMultiplier => 2f;
        public override bool DisableSelectCard => true;
        public override bool IsConveyBelt => true;
        internal override float ConveyInterval => 5f;
        internal override MusicType LevelMusic => MusicType.UltimateBattle;

        internal override List<PlantType> ConveyPlants => new List<PlantType>
        {
            PlantType.Peashooter,
            PlantType.Peashooter,
            PlantType.Peashooter,
            PlantType.PotatoMine,
            PlantType.Chomper,
            PlantType.Wallnut,
            PlantType.CherryBomb
        };

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_normal,
            ZombieType.Zombie_cone,
            ZombieType.Zombie_polevaulter,
            ZombieType.Zombie_bucket,
            ZombieType.Zombie_ironcone
        };
    }
}
