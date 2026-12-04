using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public class Day5 : LevelData
    {
        public override string Name => "1-5";
        public override Level Level => Level.Day5;
        public override Level? PrerequisiteLevel => Level.Day4;
        public override PlantType? UnlockedReward => PlantType.PotatoMine;
        public override (int offered, int pick) FusionReward => (3, 1);
        public override int MaxWave => 10;
        public override float ZombieCountMultiplier => 3f;
        public override bool DisableSelectCard => true;
        public override bool IsConveyBelt => true;
        public override int? PlantingColumnLimit => 3;
        internal override float ConveyInterval => 3f;
        public override float FirstWaveDelay => 5f;
        internal override MusicType LevelMusic => MusicType.Loon;

        internal override List<PlantType> ConveyPlants => new List<PlantType>
        {
            PlantType.LoonNut,
            PlantType.LoonNut,
            PlantType.LoonNut,
            PlantType.LoonNut,
            PlantType.LoonNut,
            PlantType.LoonNut_explode
        };

        public override List<ZombieType> ZombiesToSpawn => new List<ZombieType>
        {
            ZombieType.Zombie_normal,
            ZombieType.Zombie_cone,
            ZombieType.Zombie_polevaulter
        };
    }
}
