using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NewPVZ.Game.BoardInput;
using NewPVZ.GameLevel;
using UnityEngine;

namespace NewPVZ
{
    public class Board : MonoBehaviour
    {
        public static Board Instance;

        [Header("网格")]
        public Grid[,] grids;

        [Header("种植规则")]
        public bool hasWallnutFirstAid;

        [Header("实体数据")]
        public List<PlantEntity> plants = new List<PlantEntity>();
        public List<ZombieEntity> zombies = new List<ZombieEntity>();
        public List<BulletEntity> bullets = new List<BulletEntity>();
        public List<Particle> particles = new List<Particle>();

        [Header("引用")]
        public InGameUI inGameUI;
        public BoardSpawner boardSpawner;
        public BoardInput boardInput;
        public BulletPoolManager bulletPoolManager;
        public ParticlePoolManager particlePoolManager;

        [Header("运行时修改")]
        public LevelData levelData;
        public BoardStatus theStatus;
        public int theSun = 50;
        public int showPlantHealth;
        public int currentSurvivalRound;
        public bool showZombieHealth;

        private float skySunTimer;
        private bool isExiting;
        private bool lastAltHeld;
        private LevelTrophy victoryTrophy;
        private BoardPlantingBoundary plantingBoundary;
        internal SavedLevelData savedLevelData;
        internal readonly List<LawnMower> mowers = new List<LawnMower>();
        private LawnMower[] mowersByRow;

        internal Camera SceneCamera { get; private set; }
        internal Camera boardCamera => SceneCamera;
        internal BoardHealthDisplay HealthDisplay { get; private set; }
        internal BoardHealthDisplay healthDisplay => HealthDisplay;
        public BoardStatus theBoardStatus => theStatus;
        public BoardStatus boardStatus => theStatus;
        public BoardSpawner spawner => boardSpawner;
        private BoardStatus lastSatus;

        public int ColumNum => grids != null ? grids.GetLength(0) : 0;
        public int RowNum => grids != null ? grids.GetLength(1) : 0;
        public int MaxWave => boardSpawner != null ? boardSpawner.maxWave : 0;
        internal bool IsVictory => victoryTrophy != null || theStatus == BoardStatus.Victory;
        public bool IsNight => levelData != null && levelData.IsNight;
        public bool AllowPlantRepair => hasWallnutFirstAid;

        internal bool ShowCardAvailability =>
            theStatus == BoardStatus.InGame || theStatus == BoardStatus.Pause;

        public Grid MouseGrid
        {
            get
            {
                if (InputManager.Instance == null || !InputManager.Instance.theMouseGrid.HasValue)
                    return null;
                Vector2Int pos = InputManager.Instance.theMouseGrid.Value;
                return TryGetGrid(pos.x, pos.y, out Grid grid) ? grid : null;
            }
        }

        private void Awake()
        {
            Instance = this;
            SceneCamera = Camera.main;
            boardInput = new BoardInput(this);
            boardSpawner = new BoardSpawner(this);
            bulletPoolManager = new BulletPoolManager(this);
            particlePoolManager = new ParticlePoolManager(this);
            HealthDisplay = new BoardHealthDisplay(this);
            skySunTimer = 5f;
        }

        private void Start()
        {
            plantingBoundary = new BoardPlantingBoundary(this);
            levelData?.ApplyToBoard(this);
            if (levelData != null)
                skySunTimer = levelData.SkySunInterval;
            inGameUI?.HideWaveNotices();

            if (levelData != null)
            {
                int diff = GameAPP.config != null ? GameAPP.config.difficulty : 2;
                if (diff == 1) theSun += 50;
                else if (diff == 2) theSun += 25;

                if (LevelManager.Instance != null && LevelManager.Instance.Progress != null &&
                    LevelManager.Instance.Progress.IsLevelCompleted(Level.Day_startSun))
                {
                    theSun += 25;
                }
                RefreshSun();
            }

            if (savedLevelData != null)
                savedLevelData.RestoreBoard(this);
        }

        internal void SpawnMowers()
        {
            LawnMower prefab = Resources.Load<GameObject>("gameentity/mower/LawnMower")?.GetComponent<LawnMower>();
            if (prefab == null)
                throw new InvalidOperationException("Missing prefab GameEntity/Mower/LawnMower");

            int rows = RowNum;
            mowersByRow = new LawnMower[rows];
            for (int r = 0; r < rows; r++)
            {
                LawnMower mower = Instantiate(prefab, transform);
                mower.Initialize(this, r);
                mowers.Add(mower);
                mowersByRow[r] = mower;
            }
        }

        public bool TryGetGrid(int column, int row, out Grid grid)
        {
            if (grids != null && column >= 0 && column < grids.GetLength(0) && row >= 0 && row < grids.GetLength(1))
            {
                grid = grids[column, row];
                return grid != null;
            }
            grid = null;
            return false;
        }

        public void RegisterPlant(PlantEntity plant)
        {
            if (plant == null) return;
            int span = PlantPlacementRules.GetColumnSpan(plant.thePlantType);
            for (int i = 0; i < span; i++)
            {
                if (TryGetGrid(plant.theColumn + i, plant.theRow, out Grid grid))
                {
                    if (!grid.plants.Contains(plant))
                        grid.plants.Add(plant);
                }
            }

            if (!plants.Contains(plant))
                plants.Add(plant);
            HealthDisplay?.Unregister(plant, true);
            plant.InitText();
        }

        public void UnregisterPlant(PlantEntity plant)
        {
            if (plant == null) return;
            plants.Remove(plant);
            if (grids != null)
            {
                int cols = grids.GetLength(0);
                int rows = grids.GetLength(1);
                for (int c = 0; c < cols; c++)
                {
                    for (int r = 0; r < rows; r++)
                    {
                        grids[c, r]?.plants.Remove(plant);
                    }
                }
            }
        }

        public void GetSun(int value)
        {
            theSun += value;
            RefreshSun();
        }

        public void UseSun(int value)
        {
            theSun = Mathf.Max(0, theSun - value);
            RefreshSun();
        }

        internal void RefreshSun()
        {
            inGameUI?.RefreshSun(theSun);
            if (inGameUI?.seedBankCards != null)
            {
                foreach (var slot in inGameUI.seedBankCards)
                {
                    if (slot?.cards == null) continue;
                    foreach (Card c in slot.cards)
                        c?.RefreshDisplay();
                }
            }
        }

        public void SetTime(float t)
        {
            Time.timeScale = t;
        }

        public void ShowPlantHealth()
        {
            showPlantHealth = (showPlantHealth + 1) % 3;
            HealthDisplay?.SetVisibility(true);
        }

        public void ShowZombieHealth()
        {
            showZombieHealth = !showZombieHealth;
            HealthDisplay?.SetVisibility(false);
        }

        public void Pause()
        {
            if (theStatus == BoardStatus.Pause || isExiting) return;
            if (GameAPP.UIManager != null && GameAPP.UIManager.Current is PauseMenu) return;

            lastSatus = theStatus;
            theStatus = BoardStatus.Pause;
            boardInput?.ChangeInputType(InputType.None);
            PauseMenu pauseMenu = GameAPP.UIManager?.Push<PauseMenu>(MenuType.PauseMenu);
            pauseMenu?.BindBoard(this);
            GameAPP.audioManager?.PlaySound(SoundType.Pause, 0.5f);
            GameAPP.audioManager?.PauseMusic();
            Time.timeScale = 0f;
        }

        public void UnPause()
        {
            if (GameAPP.UIManager != null && GameAPP.UIManager.Current is PauseMenu pauseMenu)
                pauseMenu.Pop();
            theStatus = lastSatus == BoardStatus.Pause ? BoardStatus.InGame : lastSatus;
            Time.timeScale = 1f;
            GameAPP.audioManager?.ResumeMusic();
            inGameUI?.ApplyCurrentSpeed();
        }

        public void PauseUpdate() { }

        private void Update()
        {
            if (isExiting) return;

            if (Input.GetKeyDown(KeyCode.Escape) && theStatus == BoardStatus.InGame)
            {
                Pause();
                return;
            }

            float dt = Time.deltaTime;
            if (theStatus == BoardStatus.Victory)
            {
                inGameUI?.OnUpdate(dt);
                UpdateZombies(dt);
                UpdateParticles(dt);
                return;
            }

            if (theStatus != BoardStatus.InGame)
                return;

            if (Input.GetKeyDown(KeyCode.Q))
                ShowPlantHealth();
            if (Input.GetKeyDown(KeyCode.W))
                ShowZombieHealth();

            bool altHeld = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            if (altHeld != lastAltHeld)
            {
                lastAltHeld = altHeld;
                HealthDisplay?.SetVisibility(true);
            }

            inGameUI?.OnUpdate(dt);
            boardInput?.OnUpdate();
            boardSpawner?.OnUpdate(dt);
            UpdateSkySun(dt);

            for (int i = plants.Count - 1; i >= 0; i--)
                plants[i]?.OnUpdate(dt);

            UpdateZombies(dt);
            UpdateParticles(dt);

            for (int i = bullets.Count - 1; i >= 0; i--)
                bullets[i]?.OnUpdate(dt);

            CheckVictory();
        }

        private void FixedUpdate()
        {
            if (isExiting || theStatus != BoardStatus.InGame)
                return;

            float dt = Time.fixedDeltaTime;
            for (int i = plants.Count - 1; i >= 0; i--)
                plants[i]?.OnFixedUpdate(dt);
            for (int i = zombies.Count - 1; i >= 0; i--)
                zombies[i]?.OnFixedUpdate(dt);
            for (int i = bullets.Count - 1; i >= 0; i--)
                bullets[i]?.OnFixedUpdate(dt);
        }

        private void LateUpdate()
        {
            HealthDisplay?.Flush();
        }

        private void UpdateZombies(float dt)
        {
            for (int i = zombies.Count - 1; i >= 0; i--)
                zombies[i]?.OnUpdate(dt);
        }

        private void UpdateParticles(float dt)
        {
            for (int i = particles.Count - 1; i >= 0; i--)
                particles[i]?.OnUpdate(dt);
        }

        private void UpdateSkySun(float dt)
        {
            float interval = levelData != null ? levelData.SkySunInterval : 7.5f;
            if (interval <= 0f || grids == null || ParticleManager.Instance == null)
                return;

            skySunTimer -= dt;
            if (skySunTimer > 0f) return;
            skySunTimer = interval;

            int col = UnityEngine.Random.Range(0, Mathf.Max(1, ColumNum));
            int row = UnityEngine.Random.Range(0, Mathf.Max(1, RowNum));
            Vector3 landing = GridManager.Instance != null ? GridManager.Instance.GetPositionFromGrid(col, row) : Vector3.zero;
            float topY = SceneCamera != null ? SceneCamera.ViewportToWorldPoint(new Vector3(0.5f, 1.05f, 0f)).y : landing.y + 6f;
            Vector3 startPos = new Vector3(landing.x, topY, 0f);

            Particle p = ParticleManager.Instance.CreateParticle(this, ParticleType.Sun, row, startPos);
            if (p is Sun sun)
                sun.BeginDrop(landing.y, 25, SceneCamera);
        }

        private void CheckVictory()
        {
            if (isExiting || theStatus != BoardStatus.InGame || IsVictory ||
                boardSpawner == null || boardSpawner.maxWave <= 0 || boardSpawner.currentWave < boardSpawner.maxWave)
                return;

            for (int i = 0; i < zombies.Count; i++)
            {
                if (zombies[i] != null && zombies[i].IsThreat)
                    return;
            }

            if (levelData?.SurvivalRules is SurvivalLevelData survival && SurvivalCheck(survival))
                return;

            theStatus = BoardStatus.Victory;
            boardInput?.ChangeInputType(InputType.None);
            inGameUI?.HideWaveNotices();

            for (int i = bullets.Count - 1; i >= 0; i--)
                bullets[i]?.Die();

            LevelTrophy prefab = Resources.Load<GameObject>("gameentity/award/LevelTrophy")?.GetComponent<LevelTrophy>();
            if (prefab == null)
                throw new InvalidOperationException("Missing prefab GameEntity/Award/LevelTrophy");

            Vector3 spawnPos = GridManager.Instance != null
                ? GridManager.Instance.GetPositionFromGrid(Mathf.Max(0, ColumNum / 2), Mathf.Max(0, RowNum / 2))
                : Vector3.zero;

            Transform trophyParent = inGameUI != null ? inGameUI.transform : transform;
            victoryTrophy = Instantiate(prefab, trophyParent, false);
            victoryTrophy.Initialize(this, spawnPos);

            levelData?.OnBoardWin(this);
            PlantType? unlockedPlant = LevelManager.Instance != null && LevelManager.Instance.Progress != null
                ? LevelManager.Instance.Progress.RecordVictory(levelData)
                : null;
            if (unlockedPlant.HasValue)
                victoryTrophy.ShowPlantCard(unlockedPlant.Value);
        }

        private bool SurvivalCheck(SurvivalLevelData data)
        {
            if (!data.IsEndless && currentSurvivalRound >= data.MaxRound)
            {
                if (LevelManager.Instance?.TryDeleteSurvivalSave(data.Level) == false)
                {
                    Pause();
                    InGameText.Instance?.ShowText("生存存档删除失败，恢复游戏后重试。", 2f);
                    return true;
                }
                return false;
            }

            theStatus = BoardStatus.Cutscene;
            boardInput?.ChangeInputType(InputType.None);
            inGameUI?.HideWaveNotices();
            GameAPP.audioManager?.PlaySound(SoundType.WinMusic, 0.5f);
            InGameText.Instance?.ShowText("第 " + currentSurvivalRound + " 轮完成！", 2f);
            ContinueSurvivalRound().Forget();
            return true;
        }

        private async UniTask ContinueSurvivalRound()
        {
            var token = this.GetCancellationTokenOnDestroy();
            bool canceled = await UniTask.Delay(2500, cancellationToken: token).SuppressCancellationThrow();
            if (canceled || isExiting) return;

            canceled = await UniTask.WaitUntil(() => theStatus != BoardStatus.Pause, cancellationToken: token).SuppressCancellationThrow();
            if (canceled || isExiting || theStatus != BoardStatus.Cutscene) return;

            LevelManager manager = LevelManager.Instance;
            currentSurvivalRound++;
            if (manager != null && manager.TrySaveSurvivalRound(this, out SavedLevelData saved))
            {
                Die();
                await manager.EnterSavedLevel(saved);
                return;
            }

            currentSurvivalRound--;
            theStatus = BoardStatus.InGame;
            Pause();
            InGameText.Instance?.ShowText("生存存档保存失败，恢复游戏后重试。", 2f);
        }

        internal bool TryLoseFromZombie(ZombieEntity zombie)
        {
            if (isExiting || theStatus != BoardStatus.InGame ||
                zombie == null || zombie.board != this || zombie.team != Team.AI || !zombie.IsThreat)
                return false;

            GridManager grid = GridManager.Instance;
            if (zombie.theRow < 0 || zombie.theRow >= RowNum || grid == null ||
                !zombie.TryGetComponent(out Rigidbody2D body) || grid.GetColumnFromX(body.position.x) >= -1)
                return false;

            if (TryTriggerMower(zombie, body))
                return false;

            theStatus = BoardStatus.Defeat;
            boardInput?.ChangeInputType(InputType.None);
            Time.timeScale = 0f;
            HealthDisplay?.Dispose();
            GameAPP.audioManager?.PauseMusic();
            levelData?.OnBoardLose(this);
            GameAPP.audioManager?.PlaySound(SoundType.LoseMusic, 0.5f);
            GameAPP.cursorManager?.SetCursor(CursorType.Default);

            GameAPP.UIManager?.PopAll();
            LoseMenu lose = GameAPP.UIManager?.Push<LoseMenu>(MenuType.LoseMenu);
            lose?.BindBoard(this);
            return true;
        }

        private bool TryTriggerMower(ZombieEntity zombie, Rigidbody2D body)
        {
            int row = zombie.theRow;
            if (mowersByRow == null || row >= mowersByRow.Length || boardSpawner?.HasMowerStarted(row) == true)
                return false;

            LawnMower mower = mowersByRow[row];
            Collider2D zombieCollider = zombie.DamageCollider;
            if (mower == null || !mower.isActiveAndEnabled ||
                !mower.TryGetComponent(out BoxCollider2D trigger) || !trigger.enabled ||
                zombieCollider == null || !zombieCollider.enabled)
                return false;

            // Restore contact if a movement step skipped past the mower's trigger.
            Vector2 position = body.position;
            position.x += trigger.bounds.center.x - zombieCollider.bounds.center.x;
            body.position = position;
            body.velocity = Vector2.zero;
            return true;
        }

        internal void RestartLevel()
        {
            Level level = levelData != null ? levelData.theLevel : Level.Day1;
            Die();
            LevelManager.Instance?.EnterLevel(level).Forget();
        }

        internal void LeaveLevel(bool victory = false)
        {
            if (isExiting) return;
            ReturnToMainMenu();
            if (victory)
                GameAPP.UIManager?.Push<AdventureMenu>(MenuType.AdventureMenu);
        }

        internal void ReturnToMainMenu()
        {
            Die();
            GameAPP.UIManager?.PopAll();
            GameAPP.UIManager?.Push<MainMenu>(MenuType.MainMenu);
            GameAPP.cursorManager?.SetCursor(CursorType.Default);
        }

        public void Die()
        {
            if (isExiting) return;
            isExiting = true;
            theStatus = BoardStatus.Cutscene;

            boardInput?.ChangeInputType(InputType.None);
            Time.timeScale = 1f;
            GameAPP.audioManager?.ResumeMusic();

            if (GameAPP.UIManager != null && GameAPP.UIManager.Current is PauseMenu pauseMenu)
                pauseMenu.Pop();

            HealthDisplay?.Dispose();
            plantingBoundary?.Dispose();
            particlePoolManager?.Dispose();

            if (Instance == this) Instance = null;
            if (gameObject != null) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            plantingBoundary?.Dispose();
            HealthDisplay?.Dispose();
            if (grids != null)
                GridManager.Instance?.ClearTerrain(grids);
            particlePoolManager?.Dispose();
            if (Instance == this) Instance = null;
        }
    }
}
