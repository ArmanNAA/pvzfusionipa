using System;
using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    internal sealed class ConfiguredLevelData : LevelData
    {
        private readonly LevelData builtIn;
        private readonly GridType[,] terrain;
        private readonly Dictionary<int, List<ZombieSpawnData>> waveOverrides;

        internal LevelDefinition Definition { get; }

        public override string Name => Definition != null ? Definition.name : builtIn.Name;
        public override Level Level => builtIn != null ? builtIn.Level : (Level)Enum.Parse(typeof(Level), Definition.levelId);
        public override int MaxWave => Definition != null ? Definition.maxWave : builtIn.MaxWave;
        public override List<ZombieType> ZombiesToSpawn { get; }
        public override float ZombieCountMultiplier => Definition != null ? Definition.zombieCountMultiplier : builtIn.ZombieCountMultiplier;
        public override int StartSun => Definition != null ? Definition.startSun : builtIn.StartSun;
        public override int ColumNum => Definition != null ? Definition.columns : builtIn.ColumNum;
        public override int? PlantingColumnLimit => builtIn?.PlantingColumnLimit;
        public override int RowNum => Definition != null ? Definition.rows : builtIn.RowNum;
        public override bool IsNight => Definition != null ? Definition.isNight : builtIn.IsNight;
        public override bool DisableSelectCard => builtIn != null && builtIn.DisableSelectCard;
        public override float SkySunInterval => Definition != null ? Definition.skySunInterval : builtIn.SkySunInterval;
        public override float FirstWaveDelay => Definition != null ? Definition.firstWaveDelay : builtIn.FirstWaveDelay;
        public override float WaveInterval => Definition != null ? Definition.waveInterval : builtIn.WaveInterval;
        public override float HugeWaveDelay => Definition != null ? Definition.hugeWaveDelay : builtIn.HugeWaveDelay;
        public override (int offered, int pick) FusionReward => builtIn != null ? builtIn.FusionReward : (0, 0);
        public override PlantType? UnlockedReward => builtIn?.UnlockedReward;
        public override Level? PrerequisiteLevel => builtIn?.PrerequisiteLevel;
        internal override SurvivalLevelData SurvivalRules => builtIn?.SurvivalRules;
        public override bool IsConveyBelt => builtIn != null && builtIn.IsConveyBelt;
        internal override List<PlantType> ConveyPlants => builtIn?.ConveyPlants;
        internal override float ConveyInterval => builtIn != null ? builtIn.ConveyInterval : base.ConveyInterval;
        internal override MusicType LevelMusic => builtIn != null ? builtIn.LevelMusic : base.LevelMusic;

        internal ConfiguredLevelData(LevelData builtIn, LevelDefinition definition)
        {
            this.builtIn = builtIn;
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));

            ZombieType[] pool = Array.ConvertAll(
                definition.zombiePool ?? Array.Empty<string>(),
                s => (ZombieType)Enum.Parse(typeof(ZombieType), s));
            ZombiesToSpawn = new List<ZombieType>(pool);

            if (definition.terrain != null && definition.terrain.Length > 0)
            {
                int rCount = definition.terrain.Length;
                int cCount = definition.terrain[0] != null ? definition.terrain[0].Length : definition.columns;
                terrain = new GridType[cCount, rCount];
                for (int r = 0; r < rCount; r++)
                {
                    for (int c = 0; c < cCount; c++)
                        terrain[c, r] = (GridType)Enum.Parse(typeof(GridType), definition.terrain[r][c]);
                }
            }

            waveOverrides = new Dictionary<int, List<ZombieSpawnData>>();
            if (definition.waveOverrides != null)
            {
                for (int i = 0; i < definition.waveOverrides.Length; i++)
                {
                    LevelDefinition.Wave w = definition.waveOverrides[i];
                    if (w == null) continue;
                    List<ZombieSpawnData> list = new List<ZombieSpawnData>();
                    if (w.zombies != null)
                    {
                        for (int j = 0; j < w.zombies.Length; j++)
                        {
                            LevelDefinition.Spawn sp = w.zombies[j];
                            if (sp == null) continue;
                            ZombieType zt = (ZombieType)Enum.Parse(typeof(ZombieType), sp.type);
                            for (int k = 0; k < sp.count; k++)
                                list.Add(new ZombieSpawnData { zombieType = zt, row = sp.row });
                        }
                    }
                    waveOverrides[w.wave] = list;
                }
            }
        }

        public override GridType GetGridType(int column, int row)
        {
            if (terrain != null && column >= 0 && column < terrain.GetLength(0) && row >= 0 && row < terrain.GetLength(1))
                return terrain[column, row];
            return builtIn != null ? builtIn.GetGridType(column, row) : base.GetGridType(column, row);
        }

        internal override bool TryGetWaveOverride(int wave, out List<ZombieSpawnData> zombies)
        {
            if (waveOverrides != null && waveOverrides.TryGetValue(wave, out zombies))
                return true;
            if (builtIn != null)
                return builtIn.TryGetWaveOverride(wave, out zombies);
            zombies = null;
            return false;
        }

        public override void OnBoardAwake(Board board) => builtIn?.OnBoardAwake(board);
        public override void OnBoardStart(Board board) => builtIn?.OnBoardStart(board);
        public override void OnBoardUpdate(float dt) => builtIn?.OnBoardUpdate(dt);
        public override void OnBoardWin(Board board) => builtIn?.OnBoardWin(board);
        public override void OnBoardLose(Board board) => builtIn?.OnBoardLose(board);
        public override void OnBoardExit(Board board) => builtIn?.OnBoardExit(board);
        public override void OnAnimUIOver(Board board) => builtIn?.OnAnimUIOver(board);
    }
}
