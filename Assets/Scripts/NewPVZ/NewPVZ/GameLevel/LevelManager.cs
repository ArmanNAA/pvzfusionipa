using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace NewPVZ.GameLevel
{
    public class LevelManager
    {
        private const int finalWavePoints = 20;

        public static LevelManager Instance => GameAPP.levelManager;
        internal Board CurrentBoard => Board.Instance;

        private readonly Dictionary<Level, LevelData> levelDatas;
        private DaytimeProgress progress;
        private SurvivalSave survivalSave;
        private string activeSaveDir;

        private void EnsureProfileDirectory()
        {
            string dir = NewPlayerSave.GetPlayerSaveDirectory();
            if (!string.Equals(activeSaveDir, dir, StringComparison.Ordinal))
            {
                activeSaveDir = dir;
                progress = null;
                survivalSave = null;
            }
        }

        public DaytimeProgress Progress
        {
            get
            {
                EnsureProfileDirectory();
                if (progress == null)
                    progress = new DaytimeProgress(activeSaveDir, levelDatas.Values);
                return progress;
            }
        }

        private SurvivalSave SurvivalSaves
        {
            get
            {
                EnsureProfileDirectory();
                if (survivalSave == null)
                    survivalSave = new SurvivalSave(activeSaveDir);
                return survivalSave;
            }
        }

        public LevelManager()
        {
            levelDatas = CreateLevelData();
        }

        internal static Dictionary<Level, LevelData> CreateLevelData()
        {
            Dictionary<Level, LevelData> dict = new Dictionary<Level, LevelData>();
            Type baseType = typeof(LevelData);
            Type[] types = baseType.Assembly.GetTypes();
            for (int i = 0; i < types.Length; i++)
            {
                Type t = types[i];
                if (t == null || t.IsAbstract || !baseType.IsAssignableFrom(t) || t == typeof(ConfiguredLevelData))
                    continue;
                ConstructorInfo ctor = t.GetConstructor(Type.EmptyTypes);
                if (ctor == null) continue;
                if (Activator.CreateInstance(t) is LevelData instance)
                    dict[instance.Level] = instance;
            }
            return dict;
        }

        internal LevelData GetAdventureLevelData(Level level) => levelDatas[level];

        public LevelData GetLevelData(Level level)
        {
            if (!levelDatas.TryGetValue(level, out LevelData builtIn))
                throw new KeyNotFoundException("未登记关卡：" + level);

            string path = string.Format("{0}/{1}", LevelDefinition.resourceFolder, level);
            TextAsset asset = Resources.Load<TextAsset>(path);
            if (asset == null)
                return builtIn;

            try
            {
                LevelDefinition def = LevelDefinition.Parse(asset.text);
                if (!string.Equals(def.levelId, level.ToString(), StringComparison.Ordinal))
                    throw new FormatException($"关卡编号 {def.levelId} 与目标关卡 {level} 不一致。");
                return new ConfiguredLevelData(builtIn, def);
            }
            catch (Exception ex)
            {
                Debug.LogWarning(string.Format("加载关卡配置 {0} 失败：{1}", path, ex.Message), asset);
                return builtIn;
            }
        }

        public UniTask EnterLevel(Level level) => EnterLevel(GetLevelData(level), null);

        public UniTask EnterLevelFromMenu(Level level)
        {
            LevelData data = GetLevelData(level);
            if (data.SurvivalRules != null)
            {
                SavedLevelData saved = SurvivalSaves.Read(level);
                if (saved != null)
                {
                    if (saved.level == level && IsSavedLevelValid(saved))
                        return EnterSavedLevel(saved);
                    Debug.LogWarning("生存模式存档数据无效：" + SurvivalSaves.GetFilePath(level));
                }
            }
            return EnterLevel(data, null);
        }

        public UniTask EnterSavedLevel(SavedLevelData levelData)
        {
            if (!IsSavedLevelValid(levelData))
                throw new ArgumentException("无效的生存模式存档数据。", nameof(levelData));
            return EnterLevel(GetLevelData(levelData.level), levelData);
        }

        private async UniTask EnterLevel(LevelData levelData, SavedLevelData saved = null)
        {
            if (levelData == null)
                throw new ArgumentNullException(nameof(levelData));

            try
            {
                GameAPP.UIManager?.PopAll();
                GameAPP.cursorManager?.SetCursor(CursorType.Default);

                Board board = new GameObject("Board").AddComponent<Board>();
                board.levelData = levelData;
                board.savedLevelData = saved;
                board.currentSurvivalRound = saved != null ? saved.currentSurvivalRound : 1;

                if (board.boardSpawner != null)
                {
                    board.boardSpawner.firstWaveTimer = levelData.FirstWaveDelay;
                    board.boardSpawner.waveInterval = levelData.WaveInterval;
                    board.boardSpawner.hugeWaveTimer = levelData.HugeWaveDelay;
                    board.boardSpawner.maxWave = levelData.MaxWave;
                }

                levelData.OnBoardAwake(board);
                InitBoardGrids(board);
                InitZombieList(board);

                InGameUI ui = GameAPP.UIManager?.Push<InGameUI>(MenuType.InGameUI);
                if (ui != null)
                {
                    ui.board = board;
                    board.inGameUI = ui;
                }

                await LevelStart(board);
            }
            catch (Exception ex)
            {
                throw new Exception("进入关卡失败。", ex);
            }
        }

        private async UniTask LevelStart(Board board)
        {
            if (board == null || board.levelData == null) return;

            LevelData data = board.levelData;
            CameraControl cam = CameraControl.Instance;
            InGameUI ui = board.inGameUI;
            AudioManager audio = GameAPP.audioManager;
            CancellationToken ct = board.GetCancellationTokenOnDestroy();

            board.theStatus = BoardStatus.Cutscene;
            cam?.ResetAnim(board);

            if (PlotManager.Instance != null)
            {
                await PlotManager.Instance.StartPlot(data, false, ct);
                if (board == null) return;
            }

            if (!data.DisableSelectCard)
            {
                board.theStatus = BoardStatus.Selecting;
                audio?.PlayMusic(MusicType.SelectCard, null);
                ui?.ShowZombiePreviews();
                ui?.ShowOpeningLevelName(data.Name);
                if (cam != null)
                    await cam.Selecting();
                ui?.FadeOpeningLevelName();
                if (ui != null)
                    await UniTask.WhenAll(ui.ShowSeedBank(), ui.SeletingCards());
                ui?.HideOpeningLevelName();
                if (cam != null)
                    await cam.Idle();
                ui?.HideZombiePreviews();
            }
            else if (ui != null && !data.IsConveyBelt)
            {
                await ui.ShowSeedBank();
            }

            if (board == null) return;
            if (ui != null && !data.IsConveyBelt)
                await ui.ShowBottom();
            if (ui != null)
                await ui.PlayReadySetPlant(ct);
            if (board == null) return;

            if (ui != null && data.IsConveyBelt)
                StartConveyor(ui, data);

            board.SpawnMowers();
            board.theStatus = BoardStatus.InGame;
            board.boardSpawner?.OnBoardStart();
            ui?.ShowBattleLevelName();
            ui?.ApplyCurrentSpeed();
            audio?.PlayMusic(data.LevelMusic, board);
            data.OnAnimUIOver(board);
            data.OnBoardStart(board);
        }

        private static void StartConveyor(InGameUI ui, LevelData data)
        {
            ui.beltPlantPool = data.ConveyPlants;
            ui.beltInterval = data.ConveyInterval;
            if (ui.seedChooser != null)
                ui.seedChooser.SetActive(false);
            if (ui.ConveyBelt == null)
                return;

            ui.ConveyBelt.SetActive(true);
            if (ui.toolContainer != null)
            {
                // The tool container normally follows the seed bank's entrance animation.
                Vector2 offset = ui.toolContainer.anchoredPosition;
                ui.toolContainer.SetParent(ui.ConveyBelt.transform, false);
                ui.toolContainer.anchoredPosition = offset;
            }
        }

        private void InitBoardGrids(Board board)
        {
            int cols = board.levelData.ColumNum;
            int rows = board.levelData.RowNum;
            board.grids = new Grid[cols, rows];
            if (GridManager.Instance != null)
                GridManager.Instance.gridSize = new Vector2Int(cols, rows);

            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    Grid grid = new Grid
                    {
                        board = board,
                        theColumn = c,
                        theRow = r,
                        gridType = board.levelData.GetGridType(c, r),
                        plants = new List<PlantEntity>()
                    };
                    board.grids[c, r] = grid;
                }
            }

            GridManager.Instance?.SetTerrain(board.grids);
        }

        public void InitZombieList(Board board)
        {
            if (board == null || board.levelData == null || board.boardSpawner == null)
                return;

            EntityManager em = EntityManager.Instance;
            if (em == null || !em.zombieDatas.TryGetValue(ZombieType.Zombie_normal, out ZombieDataAsset normalData) || normalData == null)
                throw new InvalidOperationException("缺少基础僵尸数值 Zombie_normal。");
            if (!em.zombiePrefabs.ContainsKey(ZombieType.Zombie_normal))
                throw new InvalidOperationException("缺少基础僵尸预制体 Zombie_normal。");

            LevelData data = board.levelData;
            SurvivalLevelData survival = data.SurvivalRules;
            List<ZombieType> poolTypes = data is ConfiguredLevelData configured && configured.ZombiesToSpawn.Count > 0
                ? configured.ZombiesToSpawn
                : survival?.GetZombiesForRound(board.currentSurvivalRound) ?? data.ZombiesToSpawn;

            List<ZombieDataAsset> candidates = new List<ZombieDataAsset>();
            HashSet<ZombieType> seen = new HashSet<ZombieType>();
            if (poolTypes != null)
            {
                for (int i = 0; i < poolTypes.Count; i++)
                {
                    ZombieType zt = poolTypes[i];
                    if (!seen.Add(zt)) continue;
                    if (em.zombieDatas.TryGetValue(zt, out ZombieDataAsset asset) && asset != null && em.zombiePrefabs.ContainsKey(zt))
                        candidates.Add(asset);
                }
            }
            if (candidates.Count == 0)
                candidates.Add(normalData);

            board.boardSpawner.spawnDatas.Clear();
            board.boardSpawner.maxWave = data.MaxWave;

            float diffFactor = (GameAPP.config != null ? GameAPP.config.difficulty : 0) switch
            {
                1 => 0.75f,
                2 => 1.25f,
                3 => 2f,
                _ => 1f
            };
            int roundOffset = survival != null ? Math.Max(0, board.currentSurvivalRound - 1) * data.MaxWave : 0;
            for (int wave = 1; wave <= data.MaxWave; wave++)
            {
                SpawnData spawn = new SpawnData { wave = wave };
                if (data.TryGetWaveOverride(wave, out List<ZombieSpawnData> overrideZombies) && overrideZombies != null)
                {
                    spawn.zombies.AddRange(overrideZombies);
                    board.boardSpawner.spawnDatas.Add(spawn);
                    continue;
                }

                bool isHuge = wave % 10 == 0;
                int points = Mathf.Max(1, (int)((wave + roundOffset) * data.ZombieCountMultiplier * diffFactor));
                if (isHuge)
                    points *= 2;

                if (isHuge && em.zombiePrefabs.ContainsKey(ZombieType.Zombie_flag))
                {
                    spawn.zombies.Add(new ZombieSpawnData { zombieType = ZombieType.Zombie_flag, row = -1 });
                }

                int totalWeight = 0;
                for (int i = 0; i < candidates.Count; i++)
                    totalWeight += Math.Max(1, candidates[i].summonWeight);

                while (points > 0 && spawn.zombies.Count < LevelDefinition.maxZombiesPerWave)
                {
                    ZombieDataAsset picked = PickZombie(candidates, totalWeight, normalData);
                    if (picked != null && picked.summonLevel > points)
                        picked = normalData;
                    points = AddZombieToWave(spawn, picked, points);
                }

                if (wave == data.MaxWave)
                {
                    for (int i = 0; i < candidates.Count && spawn.zombies.Count < LevelDefinition.maxZombiesPerWave; i++)
                    {
                        AddZombieToWave(spawn, candidates[i], finalWavePoints);
                    }
                }

                board.boardSpawner.spawnDatas.Add(spawn);
            }
        }

        private static ZombieDataAsset PickZombie(List<ZombieDataAsset> candidates, int totalWeight, ZombieDataAsset normal)
        {
            if (candidates == null || candidates.Count == 0 || totalWeight <= 0)
                return normal;

            int roll = UnityEngine.Random.Range(0, totalWeight);
            int acc = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                acc += Math.Max(1, candidates[i].summonWeight);
                if (roll < acc)
                    return candidates[i];
            }
            return candidates[candidates.Count - 1];
        }

        private static int AddZombieToWave(SpawnData spawn, ZombieDataAsset zombie, int remainingPoints)
        {
            if (spawn == null || zombie == null) return 0;
            spawn.zombies.Add(new ZombieSpawnData { zombieType = zombie.theZombieType, row = -1 });
            return remainingPoints - Math.Max(1, zombie.summonLevel);
        }

        internal DaytimeProgress.Reward GetVictoryReward(LevelData level)
        {
            DaytimeProgress prog = Progress;
            if (prog == null || level == null) return null;
            prog.RecordCompletion(level);
            prog.PrepareReward(level);
            DaytimeProgress.Reward pending = prog.PendingReward;
            return pending != null && pending.Level == level.Level ? pending : null;
        }

        internal bool ShowAdventureRewards()
        {
            DaytimeProgress prog = Progress;
            if (prog == null) return false;
            while (prog.PendingReward == null && prog.TryGetNextRewardLevel(out Level next) && prog.PrepareReward(levelDatas[next]))
            {
            }
            if (prog.PendingReward == null)
                return false;

            MultipleChoiceMenu menu = GameAPP.UIManager?.Push<MultipleChoiceMenu>(MenuType.MultipleChoiceMenu);
            if (menu == null) return false;
            menu.Show(prog, prog.PendingReward, () => ShowAdventureRewards());
            return true;
        }

        internal void ShowReward(DaytimeProgress.Reward reward, Action onClaimed)
        {
            MultipleChoiceMenu menu = GameAPP.UIManager?.Push<MultipleChoiceMenu>(MenuType.MultipleChoiceMenu);
            menu?.Show(Progress, reward, onClaimed);
        }

        internal void CompleteVictory(Board board)
        {
            if (board == null) return;
            Progress?.RecordCompletion(board.levelData);
            board.LeaveLevel(true);
        }

        internal bool TrySaveSurvivalRound(Board board, out SavedLevelData saved)
        {
            saved = null;
            if (board == null || board.levelData == null) return false;

            SavedLevelData data = new SavedLevelData
            {
                level = board.levelData.Level,
                currentSurvivalRound = board.currentSurvivalRound,
                theSun = board.theSun,
                plantDatas = new List<SavedPlantData>()
            };

            if (board.plants != null)
            {
                for (int i = 0; i < board.plants.Count; i++)
                {
                    PlantEntity p = board.plants[i];
                    if (p == null || !p.isActiveAndEnabled) continue;
                    if (!p.TryGetEntityComponent<HealthComponent>(out _)) continue;
                    SavedPlantData spd = new SavedPlantData();
                    spd.SavePlant(p);
                    data.plantDatas.Add(spd);
                }
            }

            if (!IsSavedLevelValid(data))
                return false;

            saved = data;
            return NewPlayerSave.TryWriteFile(SurvivalSaves.GetFilePath(data.level), data);
        }

        internal bool TryDeleteSurvivalSave(Level level) => SurvivalSaves.TryDelete(level);

        public bool TryGetSavedLevel(Level level, out SavedLevelData saved)
        {
            saved = SurvivalSaves.Read(level);
            if (saved == null) return false;
            if (saved.level != level || !IsSavedLevelValid(saved))
            {
                Debug.LogWarning("生存模式存档数据无效：" + SurvivalSaves.GetFilePath(level));
                saved = null;
                return false;
            }
            return true;
        }

        private bool IsSavedLevelValid(SavedLevelData saved)
        {
            if (saved == null || !levelDatas.ContainsKey(saved.level))
                return false;

            LevelData data = GetLevelData(saved.level);
            SurvivalLevelData survival = data.SurvivalRules;
            if (survival == null)
                return false;
            if (saved.currentSurvivalRound < 2)
                return false;
            if (!survival.IsEndless && saved.currentSurvivalRound > survival.MaxRound)
                return false;
            if (saved.theSun < 0 || saved.plantDatas == null)
                return false;

            EntityManager em = EntityManager.Instance;
            if (em == null) return false;

            for (int i = 0; i < saved.plantDatas.Count; i++)
            {
                SavedPlantData p = saved.plantDatas[i];
                if (p == null) return false;
                if (p.theColumn < 0 || p.theColumn >= data.ColumNum) return false;
                if (p.theRow < 0 || p.theRow >= data.RowNum) return false;
                if (!em.HasPlantDefinition(p.thePlantType)) return false;
                if (float.IsNaN(p.theHealth) || float.IsInfinity(p.theHealth) || p.theHealth <= 0f) return false;
            }

            return true;
        }
    }
}
