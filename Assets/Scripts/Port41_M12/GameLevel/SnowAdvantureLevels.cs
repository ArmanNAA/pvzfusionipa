using System.Collections.Generic;
using UnityEngine;

namespace GameLevel
{
    public abstract class SnowAdvantureLevelData : LevelData
    {
        public override LevelType LevelType => LevelType.NewAdvanture;
        internal static int ArrivedStage
        {
            get
            {
                var progress = GameAPP.config?.levelComplete;
                if (progress != null)
                    for (int stage = 9; stage >= 1; stage--)
                        if (progress.TryGetClearanceRate(LevelType.NewAdvanture, stage, out float rate) && rate > 0f)
                            return stage + 1;
                return 1;
            }
        }

        public override bool Passed
        {
            get
            {
                var progress = GameAPP.config?.levelComplete;
                return GameAPP.developerMode
                    || (progress != null && progress.TryGetClearanceRate(LevelType, LevelNumber, out float rate) && rate > 0f);
            }
        }
        public override int MaxWave => LevelNumber <= 2 ? 10 : LevelNumber <= 4 ? 20 : LevelNumber <= 6 ? 30 : 40;
        public override SceneType SceneType => LevelNumber >= 7 ? SceneType.Snow_6 : SceneType.Snow;
        public override string Name => $"雪原：第{LevelNumber}关";

        protected SnowAdvantureLevelData() { }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            foreach (var particles in board.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                if (particles.TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var group))
                    group.sortingLayerName = "up";
                particles.sortingLayerName = "up";
            }
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board == null) return;
            SnowMap.QuickSnow();
            if (LevelNumber >= 5) SnowMap.BigSnow();
            board.theSun = Mathf.Max(board.theSun, 150);
        }
    }

    public sealed class SnowAdvanture1 : SnowAdvantureLevelData { public override int LevelNumber => 1; public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)55 }; public SnowAdvanture1() { } }
    public sealed class SnowAdvanture2 : SnowAdvantureLevelData { public override int LevelNumber => 2; public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)55, (ZombieType)50, (ZombieType)8, (ZombieType)5 }; public SnowAdvanture2() { } }
    public sealed class SnowAdvanture3 : SnowAdvantureLevelData { public override int LevelNumber => 3; public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)55, (ZombieType)50, (ZombieType)51, (ZombieType)3 }; public SnowAdvanture3() { } }
    public sealed class SnowAdvanture4 : SnowAdvantureLevelData { public override int LevelNumber => 4; public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)55, (ZombieType)49, (ZombieType)50, (ZombieType)4, (ZombieType)16 }; public SnowAdvanture4() { } }
    public sealed class SnowAdvanture5 : SnowAdvantureLevelData { public override int LevelNumber => 5; public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)55, (ZombieType)49, (ZombieType)50, (ZombieType)111, (ZombieType)51, (ZombieType)9, (ZombieType)47 }; public SnowAdvanture5() { } }
    public sealed class SnowAdvanture6 : SnowAdvantureLevelData { public override int LevelNumber => 6; public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)55, (ZombieType)49, (ZombieType)50, (ZombieType)62, (ZombieType)47 }; public SnowAdvanture6() { } }
    public sealed class SnowAdvanture7 : SnowAdvantureLevelData { public override int LevelNumber => 7; public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)55, (ZombieType)3, (ZombieType)50, (ZombieType)5, (ZombieType)47 }; public SnowAdvanture7() { } }
    public sealed class SnowAdvanture8 : SnowAdvantureLevelData { public override int LevelNumber => 8; public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)55, (ZombieType)50, (ZombieType)57, (ZombieType)47, (ZombieType)62 }; public SnowAdvanture8() { } }
    public sealed class SnowAdvanture9 : SnowAdvantureLevelData { public override int LevelNumber => 9; public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)55, (ZombieType)111, (ZombieType)49, (ZombieType)51, (ZombieType)50, (ZombieType)62, (ZombieType)57, (ZombieType)47 }; public SnowAdvanture9() { } }
}
