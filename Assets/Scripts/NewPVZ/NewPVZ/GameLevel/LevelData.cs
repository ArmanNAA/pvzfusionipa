using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public abstract class LevelData
    {
        internal const float defaultFirstWaveDelay = 15f;
        internal const float defaultWaveInterval = 30f;
        internal const float defaultHugeWaveDelay = 5f;

        public abstract string Name { get; }
        public string LevelName => Name;

        public abstract Level Level { get; }
        public Level TheLevel => Level;
        public Level theLevel => Level;

        public abstract int MaxWave { get; }
        public abstract List<ZombieType> ZombiesToSpawn { get; }
        public virtual float ZombieCountMultiplier => 1f;
        public virtual int StartSun => 50;
        public virtual int ColumNum => 10;
        public int MaxColumn => ColumNum;
        public virtual int? PlantingColumnLimit => null;
        public int? MaxPlantColumn => PlantingColumnLimit;
        public virtual int RowNum => 5;
        public virtual bool IsNight => false;
        public virtual bool DisableSelectCard => false;
        public virtual bool IgnorePlot => false;
        public virtual bool isZombieMode => false;
        public virtual float SkySunInterval => IsNight ? 0f : 7.5f;
        public virtual float FirstWaveDelay => defaultFirstWaveDelay;
        public virtual float WaveInterval => defaultWaveInterval;
        public virtual float HugeWaveDelay => defaultHugeWaveDelay;
        public virtual (int offered, int pick) FusionReward => (0, 0);
        public virtual PlantType? UnlockedReward => null;
        public virtual Level? PrerequisiteLevel => null;
        public virtual bool IsEndless => false;
        internal virtual SurvivalLevelData SurvivalRules => this as SurvivalLevelData;

        public virtual bool IsConveyBelt => false;
        internal virtual List<PlantType> ConveyPlants => null;
        internal virtual float ConveyInterval => 3.5f;
        internal virtual MusicType LevelMusic => MusicType.Day;

        public virtual GridType GetGridType(int column, int row) => GridType.Grass;

        internal virtual bool TryGetWaveOverride(int wave, out List<ZombieSpawnData> zombies)
        {
            zombies = null;
            return false;
        }

        public virtual void OnBoardAwake(Board board) { }
        public virtual void OnBoardStart(Board board) { }
        public virtual void OnBoardUpdate(float dt) { }
        public virtual void OnBoardWin(Board board) { }
        public virtual void OnBoardLose(Board board) { }
        public virtual void OnBoardExit(Board board) { }
        public virtual void OnAnimUIOver(Board board) { }

        internal virtual void ApplyToBoard(Board board)
        {
            if (board == null) return;
            if (board.savedLevelData == null)
            {
                board.theSun = StartSun;
                board.RefreshSun();
            }
        }
    }
}
