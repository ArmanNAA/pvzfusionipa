using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using UI;
using GodFruitNinja;

namespace GameLevel.RogueShooting
{
    public class ShootingManager : MonoBehaviour
    {
        internal const int TouchBoardType = 16;
        public static ShootingManager Instance;
        public static RandomZombieType randomType;
        private ShootingAlmanacDirectory unlockCatalog;
        private ShootingAlmanacUnlocks plantUnlocks;
        private RogueShootingData unlockData;
        public Board board;
        public int refreshCount;
        public int maxPlantCount;
        public int currentPlantCount;
        public int stage;
        public int maxStage;
        public int difficulty;
        public int debuffPoint;
        public bool endless;
        public bool superUpgrade;
        public bool cheatHard;
        public bool hellMode;
        public bool continuousMove;
        private bool maximumQualityDraw;
        private bool upgrading;
        public bool uncrashable;
        private bool canTab;
        private ShootingTrackHold trackHold;
        public float shieldHealth;
        private bool luckyShow;
        public float reviveTimer;
        public SceneType scene1;
        public SceneType scene2;
        public SceneType scene3;
        public float BaseHealthMulitpier;
        public float healthMultiplier1;
        public float healthMultiplier2;
        public float healthMultiplier3;
        public float BaseDamageMultiplier;
        public float damageMultiplier1;
        public float damageMultiplier2;
        public float damageMultiplier3;
        public float BaseSpeedMultiplier;
        public float speedMultiplier1;
        public float speedMultiplier2;
        public float speedMultiplier3;
        private int noDiamondCount;
        public int pityThreshold;
        public bool pityEnabled;
        public int totalPityTriggered;
        public float maxLucky;
        public float minLucky;
        [SerializeField]
        private float _lucky;
        public readonly Dictionary<PlantType, Dictionary<string, int>> plantBuffRecords = new Dictionary<PlantType, Dictionary<string, int>>();
        private readonly List<PlayerUnit> playerUnits = new List<PlayerUnit>();
        private readonly ConditionalWeakTable<Plant, PlantReinforcement> reinforcedPlants =
            new ConditionalWeakTable<Plant, PlantReinforcement>();
        public readonly Dictionary<ZombieType, List<ZombieType>> bossSpawnRule = BuildBossSpawnRule();
        private readonly ConditionalWeakTable<Plant, object> protectedPlants = new ConditionalWeakTable<Plant, object>();
        public List<ZombieType> zombieTypes1 = new List<ZombieType>();
        public List<ZombieType> zombieTypes2 = new List<ZombieType>();
        public List<ZombieType> zombieTypes3 = new List<ZombieType>();
        public List<ZombieType> leaders = new List<ZombieType>();
        public List<PlantType> YourPlants = new List<PlantType>();
        public List<PlantType> CurrentPlants = new List<PlantType>();
        public List<PlantType> RestPlants = new List<PlantType>();
        public List<PlantType> AllPlants = new List<PlantType>();
        public List<PlantType> ExpertPlants = new List<PlantType>();
        private long totalLike;
        private readonly Dictionary<string, ValueTuple<int, int>> Spawns = new Dictionary<string, ValueTuple<int, int>>();
        public ShootingRecord DuoPartnerRecord { get; private set; }
        private DuoUnit duoMain;
        private DuoUnit duoSupport;
        private Plant duoBuffTarget;
        private bool applyingDuoBuff;
        private float duoStartTime;
        private int duoMoveIndex;
        private int duoBuffIndex;
        private int duoUpgradeIndex;
        private List<BaseBuff> duoFormOptions;
        private GodFruitNinjaController fruitNinja;
        public ShootingRecord CurrentRecord { get; private set; }
        private PlayerUnit recordedUnit;
        private float recordStartTime;
        private bool recordFinished;
        private bool recordSaved;
        private ShootingRecordArchive recordArchive;
        private float startingRouteShield;
        private const float RevivalProtectionSeconds = 1f;
        private readonly Dictionary<RandomZombieType, ZombieType> showTypes = new Dictionary<RandomZombieType, ZombieType>
        {
            { RandomZombieType.Default, (ZombieType)0 },
            { RandomZombieType.Machine, (ZombieType)40 },
            { RandomZombieType.Animal, (ZombieType)68 },
            { RandomZombieType.Pea, (ZombieType)100 },
            { RandomZombieType.Snow, (ZombieType)49 },
            { RandomZombieType.Air, (ZombieType)25 },
        };

        private sealed class PlantReinforcement
        {
            public float configurationSpeedBonus;
        }

        private sealed class PlayerUnit
        {
            public PlantType type;
            public Plant plant;
            public bool reviving;
        }

        private sealed class DuoUnit
        {
            public PlantType type;
            public Plant plant;
            public int column;
            public int row;
            public float reviveAt = -1f;
            public readonly List<BaseBuff> restoreBuffs = new List<BaseBuff>();
        }
        private ShootingGodCoinRewardLedger godCoinRewards;
        private RogueShootingData rewardData;
        private string rewardPlayerName;
        private string rewardSavePath;
        private AtomicJsonSaveStore rewardStore;
        private const string WalletFile = "god-shooting-wallet.json";

        [Serializable]
        private sealed class Wallet
        {
            public Wallet() { }
            public int godCoins;
            public bool hasUnlockData;
            public List<PlantType> unlockedPlants;
            public List<string> unlockedRoutes;
            public List<string> unlockedTacticMaxEntries;
            public int unlockVersion;
            public bool hasPurchasedAlmanacUnlock;
        }

        public static int ReadSavedGodCoins() =>
            EvolutionSaveProfiles.Current.LegacySaves().Load<Wallet>(WalletFile).godCoins;

        internal static void RestoreShootingWallet(AtomicJsonSaveStore store, RogueShootingData data)
        {
            if (store == null || data == null) return;
            var wallet = store.Load<Wallet>(WalletFile, out var source);
            if (source != JsonSaveSource.Primary && source != JsonSaveSource.Backup) return;
            data.godCoins = Mathf.Max(0, wallet.godCoins);
            if (!wallet.hasUnlockData) return;
            data.unlockedPlants = wallet.unlockedPlants ?? new List<PlantType>();
            data.unlockedRoutes = wallet.unlockedRoutes ?? new List<string>();
            data.unlockedTacticMaxEntries = wallet.unlockedTacticMaxEntries ?? new List<string>();
            data.unlockVersion = wallet.unlockVersion;
            data.hasPurchasedAlmanacUnlock = wallet.hasPurchasedAlmanacUnlock;
        }

        internal static bool TrySaveShootingWallet(AtomicJsonSaveStore store, RogueShootingData data)
        {
            return store != null && data != null && store.TrySave(WalletFile, new Wallet
            {
                godCoins = data.godCoins,
                hasUnlockData = true,
                unlockedPlants = data.unlockedPlants,
                unlockedRoutes = data.unlockedRoutes,
                unlockedTacticMaxEntries = data.unlockedTacticMaxEntries,
                unlockVersion = data.unlockVersion,
                hasPurchasedAlmanacUnlock = data.hasPurchasedAlmanacUnlock
            });
        }
        private bool godCoinSettlementReported;
        private readonly Queue<Action> pendingGodCoinRewards;
        private bool retryingGodCoinRewards;
        private RogueShootingTouch touchControls;
        private Player shootingPlayer;
        private PlayerShootingMenu choiceMenu;
        private GameObject spawnedHud;
        private readonly List<GameObject> hiddenMenus = new List<GameObject>();
        private Action onReturn;
        private Transform menuCanvas;
        private (int status, int boardType, int level) previousGame;
        private Camera previousCamera;
        private Vector3 previousCameraPosition;
        private float previousCameraSize;
        private bool closingTouchSession;
        private int spawnedBossStage;
        private GameObject stageBackground;
        private List<int> waveSpawnRows;
        private bool[] originalSpawnMask;
        private bool[] filteredSpawnMask;
        private MultipleChoiceMenu activeBuffMenu;
        private float? buffMenuTimeScale;
        private bool selectionHintInitialized;
        private static readonly RandomZombieType[] InitialRoutes = {
            RandomZombieType.Default, RandomZombieType.Machine, RandomZombieType.Animal,
            RandomZombieType.Pea, RandomZombieType.Snow, RandomZombieType.Air
        };

        private static readonly int ProjectileSortingLayer = SortingLayer.NameToID("up");
        private static readonly int AimSortingLayer = SortingLayer.NameToID("up1");

        public RogueShootingTouch TouchControls => touchControls;
        public Player ShootingPlayer => shootingPlayer;

        public static bool TryBeginTouchSession(Transform menuCanvas, Action onReturn,
            out ShootingManager session, out string error)
        {
            session = null;
            error = null;

            var prevGame = (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel);
            Camera cam = Camera.main;
            Vector3 prevCamPos = cam != null ? cam.transform.position : Vector3.zero;
            float prevCamSize = cam != null ? cam.orthographicSize : 5f;

            Board activeBoard = Board.Instance;
            if (activeBoard == null || activeBoard.SceneLayout == null)
            {
                if (!GameLevel.Scene.SceneManager.TryCreateBoard(SceneType.Day, out activeBoard, out string boardError) || activeBoard == null)
                {
                    (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel) = prevGame;
                    error = string.IsNullOrEmpty(boardError) ? "Failed to initialize Board for ShootingManager." : boardError;
                    return false;
                }
            }

            if (!activeBoard.TryGetComponent<ShootingManager>(out session) || session == null)
                session = activeBoard.gameObject.AddComponent<ShootingManager>();

            session.board = activeBoard;
            session.menuCanvas = menuCanvas;
            session.onReturn = onReturn;
            session.closingTouchSession = false;
            session.previousGame = prevGame;
            session.previousCamera = cam;
            session.previousCameraPosition = prevCamPos;
            session.previousCameraSize = prevCamSize;

            GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
            GameAPP.theBoardType = TouchBoardType;
            session.HideActiveMenus(menuCanvas);
            if (InGameUIMgr.Instance == null)
            {
                var hudRoot = GameAPP.canvasUp != null ? GameAPP.canvasUp.transform : menuCanvas;
                if (hudRoot != null)
                {
                    session.spawnedHud = InitBoard.MountLevelHud(activeBoard, hudRoot);
                    InGameUIMgr.Instance?.ShowBattleHud();
                }
            }
            if (session.maxPlantCount <= 0) session.maxPlantCount = 6;
            if (session.maxStage <= 0) session.maxStage = 10;

            Player existingPlayer = activeBoard.GetComponentInChildren<Player>(true);
            if (existingPlayer == null)
            {
                existingPlayer = UnityEngine.Object.FindObjectOfType<Player>();
            }
            if (existingPlayer == null)
            {
                GameObject playerPrefab = Resources.Load<GameObject>("playerprefabs/Player")
                    ?? Resources.Load<GameObject>("playerprefabs/ShootingPlayer");
                if (playerPrefab != null)
                {
                    GameObject playerGo = UnityEngine.Object.Instantiate(playerPrefab, activeBoard.transform);
                    existingPlayer = playerGo.GetComponent<Player>();
                    if (existingPlayer == null)
                    {
                        existingPlayer = playerGo.AddComponent<Player>();
                    }
                }
                else
                {
                    GameObject playerGo = new GameObject("ShootingPlayer", typeof(Player));
                    playerGo.transform.SetParent(activeBoard.transform, false);
                    existingPlayer = playerGo.GetComponent<Player>();
                }
            }

            if (activeBoard.SceneLayout != null)
            {
                Vector2 spawn = activeBoard.SceneLayout.CellToWorld(1, activeBoard.SceneLayout.Rows / 2);
                existingPlayer.transform.position = new Vector3(spawn.x, spawn.y, existingPlayer.transform.position.z);
            }

            existingPlayer.gameObject.SetActive(true);
            if (existingPlayer.maxHealth <= 0) existingPlayer.maxHealth = 300;
            if (existingPlayer.currentHealth <= 0) existingPlayer.currentHealth = existingPlayer.maxHealth;
            if (existingPlayer.moveSpeed <= 0f) existingPlayer.moveSpeed = 4.5f;
            if (existingPlayer.basicDamage <= 0f) existingPlayer.basicDamage = 1f;
            session.shootingPlayer = existingPlayer;

            var localSession = session;
            session.touchControls = RogueShootingTouch.Create(
                activeBoard,
                existingPlayer,
                () => localSession.CloseTouchSession(true),
                () => localSession.OpenLoadout()
            );
            existingPlayer.BindTouchControls(session.touchControls);
            Instance = session;
            return true;
        }

        public void OpenLoadout()
        {
            if (touchControls == null || !touchControls.CanOperate || choiceMenu != null || menuCanvas == null) return;
            var prefab = Resources.Load<GameObject>("ui/prefabs/PlayerShootingMenu");
            if (prefab == null || !prefab.TryGetComponent<PlayerShootingMenu>(out _)) return;
            choiceMenu = Instantiate(prefab, menuCanvas, false).GetComponent<PlayerShootingMenu>();
            choiceMenu.gameObject.SetActive(true);
        }

        public void CloseTouchSession(bool returnToMenu = true)
        {
            if (closingTouchSession || board == null) return;
            closingTouchSession = true;
            DisposeTouchViews();
            if (Board.Instance == board)
            {
                (GameAPP.theGameStatus, GameAPP.theBoardType, GameAPP.theBoardLevel) = previousGame;
                if (previousCamera != null)
                {
                    previousCamera.transform.position = previousCameraPosition;
                    previousCamera.orthographicSize = previousCameraSize;
                }
                Board.Instance = null;
                if (board != null && GameAPP.board == board.gameObject) GameAPP.board = null;
            }
            if (Instance == this) Instance = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
            if (returnToMenu)
            {
                for (int i = 0; i < hiddenMenus.Count; i++)
                    if (hiddenMenus[i] != null) hiddenMenus[i].SetActive(true);
            }
            hiddenMenus.Clear();
            if (returnToMenu) onReturn?.Invoke();
            onReturn = null;
        }

        private void HideActiveMenus(Transform primaryRoot)
        {
            hiddenMenus.Clear();
            var roots = new Transform[]
            {
                primaryRoot,
                GameAPP.canvas != null ? GameAPP.canvas.transform : null,
                GameAPP.canvasUp != null ? GameAPP.canvasUp.transform : null
            };
            foreach (var root in roots)
            {
                if (root == null) continue;
                foreach (var menu in root.GetComponentsInChildren<BaseMenu>(false))
                {
                    if (menu == null || menu is InGameUI || menu is InGameUI_IZ) continue;
                    var go = menu.gameObject;
                    if (!go.activeSelf || hiddenMenus.Contains(go)) continue;
                    go.SetActive(false);
                    hiddenMenus.Add(go);
                }
            }
        }

        private void DisposeTouchViews()
        {
            if (trackHold != null)
            {
                trackHold.gameObject.SetActive(false);
                Destroy(trackHold.gameObject);
                trackHold = null;
            }
            if (choiceMenu != null)
            {
                choiceMenu.gameObject.SetActive(false);
                Destroy(choiceMenu.gameObject);
            }
            if (touchControls != null)
            {
                touchControls.gameObject.SetActive(false);
                Destroy(touchControls.gameObject);
            }
            if (spawnedHud != null)
            {
                spawnedHud.SetActive(false);
                Destroy(spawnedHud);
            }
            choiceMenu = null;
            touchControls = null;
            spawnedHud = null;
        }

        private void OnDestroy()
        {
            EventManager.RemoveListener(GameEvent.OnPlantDeath, OnPlantDeath);
            EventManager.RemoveOwner(this);
            RestoreWaveSpawnRows();
            FinishRecord();
            DisposeTouchViews();
            if (activeBuffMenu != null) activeBuffMenu.PopMenu();
            RestoreBuffMenuTimeScale();
            if (Instance == this) Instance = null;
        }

        private void OnDisable()
        {
            if (trackHold != null) trackHold.Cancel();
            RestoreWaveSpawnRows();
            if (touchControls != null) touchControls.CancelAll();
            if (activeBuffMenu != null) activeBuffMenu.PopMenu();
            RestoreBuffMenuTimeScale();
        }

        private float BasicDamage => Damage * BaseDamageMultiplier;
        private bool CanSpawn => board != null && !board.droppedAwardOrOver && GameAPP.theGameStatus == 0;
        public static float Damage
        {
            get
            {
                if (Instance == null || Instance.board == null) return 1f;
                var b = Instance.board;
                float t = b.time > 0f ? Mathf.Clamp01(b.time / Mathf.Max(1f, b.theMaxWave * 30f)) : 0f;
                return Mathf.Sqrt(Mathf.Max(1, b.theWave)) * (1f + 49f * t);
            }
        }
        public static RogueShootingData Data => GameAPP.config != null ? GameAPP.config.shootingData : null;
        public string GodCoinRewardDescription { get; private set; }
        public static BLiveConfig LiveConfig => GameAPP.config != null ? GameAPP.config.liveConfig : null;
        private ZombieType LiveSpawn => GetZombieType(board != null ? board.theWave : 1, 5);
        public float Lucky
        {
            get => _lucky;
            set => _lucky = luckyShow ? value : Mathf.Clamp(value, minLucky, maxLucky);
        }
        public float LuckyMultiplier => 1f + _lucky * 0.3f;
        public string LuckyString => $"{Mathf.RoundToInt(_lucky * 100f)}";
        private ShootingAlmanacUnlocks PlantUnlocks
        {
            get
            {
                var data = Data;
                if (data == null)
                {
                    if (GameAPP.config == null) GameAPP.config = new GameConfig();
                    if (GameAPP.config.shootingData == null) GameAPP.config.shootingData = new RogueShootingData();
                    data = GameAPP.config.shootingData;
                }
                if (plantUnlocks == null || unlockData != data)
                {
                    if (unlockCatalog == null) unlockCatalog = ShootingAlmanacCatalog.Build();
                    unlockData = data;
                    plantUnlocks = new ShootingAlmanacUnlocks(data, unlockCatalog, () => { });
                }
                return plantUnlocks;
            }
        }
        private int RandomRow => UnityEngine.Random.Range(0, board != null ? Mathf.Max(1, board.roadNum) : 5);
        public static int ShieldHealth => Instance != null ? Mathf.RoundToInt(Instance.shieldHealth) : 5000;
        private bool SuperQualitative => superUpgrade;

        public ShootingManager()
        {
            maxPlantCount = 5;
            stage = 1;
            maxStage = 1;
            reviveTimer = 3000f;
            scene2 = SceneType.Night;
            scene3 = SceneType.ShootingDay;
            BaseHealthMulitpier = 1f;
            healthMultiplier1 = 1f;
            healthMultiplier2 = 4f;
            healthMultiplier3 = 28f;
            BaseDamageMultiplier = 1f;
            damageMultiplier1 = 1f;
            damageMultiplier2 = 2f;
            damageMultiplier3 = 4f;
            BaseSpeedMultiplier = 1f;
            speedMultiplier1 = 1f;
            speedMultiplier2 = 1.2f;
            speedMultiplier3 = 1.5f;
            pityThreshold = 50;
            pityEnabled = true;
            maxLucky = 2.5f;
            minLucky = -2.5f;
            AllPlants = new List<PlantType>
            {
                (PlantType)0, (PlantType)3, (PlantType)4, (PlantType)5, (PlantType)6,
                (PlantType)7, (PlantType)9, (PlantType)13, (PlantType)8, (PlantType)16, (PlantType)25,
                (PlantType)14, (PlantType)17, (PlantType)21, (PlantType)23, (PlantType)26,
                (PlantType)32, (PlantType)28, (PlantType)30, (PlantType)39, (PlantType)36,
            };
            ExpertPlants = new List<PlantType>
            {
                (PlantType)301, (PlantType)920, (PlantType)916, (PlantType)948,
                (PlantType)309, (PlantType)999, (PlantType)313,
            };
            leaders = new List<ZombieType>
            {
                (ZombieType)218, (ZombieType)234, (ZombieType)223, (ZombieType)229, (ZombieType)222, (ZombieType)224,
            };
            Spawns = new Dictionary<string, (int, int)>
            {
                { "人气票", (1, 5) },
                { "粉丝团灯牌", (2, 5) },
                { "小花花", (3, 5) },
                { "牛哇牛哇", (4, 5) },
            };
            pendingGodCoinRewards = new Queue<Action>();
        }
        public void AsBoss(Zombie zombie)
        {
            if (zombie == null) return;
            zombie.theMaxHealth = Mathf.Max(zombie.theMaxHealth, 50000);
            zombie.theHealth = zombie.theMaxHealth;
        }
        private void Awake()
        {
            Instance = this;
            board = GetComponent<Board>() ?? Board.Instance;
            fruitNinja = GetComponent<GodFruitNinjaController>();
            if (maxPlantCount <= 0) maxPlantCount = 5;
            if (!FruitNinjaMode)
            {
                InitializeGodCoinRewards();
                RestPlants = new List<PlantType>(AllPlants);
                RandomSettings();
                canTab = Data != null && Data.victoryTimes >= 20;
            }
            else
            {
                board = GetComponent<Board>() ?? Board.Instance;
                RandomSettings();
            }
        }
        private void AwardEndlessRound(int completedRound, int wave)
        {
            BoardStatistics stats = board != null ? board.boardStatistics : null;
            QueueGodCoinReward(() =>
            {
                if (godCoinRewards == null) InitializeGodCoinRewards();
                int coins = godCoinRewards.CompleteEndlessRound(completedRound, wave);
                if (coins > 0)
                    GodCoinRewardDescription = $"无尽第{completedRound}轮奖励{coins}神币";
            }, stats);
        }
        public void BossSpawn(ZombieBoss boss)
        {
            if (!CanSpawn || CreateZombie.Instance == null) return;
            int row = RandomRow;
            var go = CreateZombie.Instance.SetZombie(9, row, 235, transform.position.x, false);
            if (go != null && go.TryGetComponent<Zombie>(out var z))
            {
                AsBoss(z);
                Lawnf.SetZombieHealth(z, Mathf.Max(1f, BaseHealthMulitpier));
            }
            GameAPP.PlaySound(30);
        }
        public bool CanSelectPlant(PlantType plantType)
        {
            if (DuoPartnerRecord != null && DuoPartnerRecord.basicPlant == plantType) return false;
            if (AllPlants != null && !AllPlants.Contains(plantType)) return false;
            return PlantUnlocks == null || PlantUnlocks.IsRootUnlocked(plantType);
        }
        public void CheatHard()
        {
            cheatHard = true;
            hellMode = true;
            difficulty = Mathf.Max(difficulty, 3);
        }
        public void DanmakuSpawn(int level, string msg)
        {
            if (!CanSpawn || CreateZombie.Instance == null) return;
            int wave = board != null ? board.theWave : 1;
            int spawnCount = Mathf.Clamp(level, 1, 5);
            for (int i = 0; i < spawnCount; i++)
                CreateZombie.Instance.SetZombie(9, RandomRow, (int)GetZombieType(wave), 9.5f + i * 0.25f, false);
            if (!string.IsNullOrEmpty(msg))
                OnSc("弹幕", msg);
        }
        private void EnterNextRound(object obj)
        {
            UpdateRoundData();
            if (endless)
                InGameUI.Instance?.SetLevelName($"诸神进化：无尽，第{Mathf.Max(1, stage)}轮");
        }
        public int GetBuffChoiceCount(PlantType plantType, string buffTitle)
        {
            if (plantBuffRecords.TryGetValue(plantType, out var map) && map.TryGetValue(buffTitle ?? "", out var cnt))
                return cnt;
            return 0;
        }
        public void GetNewPlant(PlantType thePlantType)
        {
            if (TryAddDuoCompanion(thePlantType)) return;
            if (!CanRecruitPlant(thePlantType)) return;
            Plant spawned = SpawnPlayerPlant(thePlantType, 0, 0);
            if (spawned == null) return;

            var unit = new PlayerUnit { type = thePlantType, plant = spawned };
            playerUnits.Add(unit);
            YourPlants.Add(thePlantType);
            RestPlants.Remove(thePlantType);
            CurrentPlants.Add(thePlantType);
            currentPlantCount = playerUnits.Count;
            if (currentPlantCount == 1)
            {
                if (!FruitNinjaMode) BeginRecord(unit);
                StartDuoPartner();
            }
        }

        internal bool SpawnStarter(PlantType preferred)
        {
            if (currentPlantCount > 0) return true;
            if (CanSelectPlant(preferred)) GetNewPlant(preferred);
            foreach (PlantType alternative in AllPlants)
            {
                if (currentPlantCount > 0) break;
                if (alternative != preferred && CanSelectPlant(alternative))
                    GetNewPlant(alternative);
            }
            return currentPlantCount > 0;
        }

        private Plant SpawnPlayerPlant(PlantType type, int column, int row)
        {
            var factory = CreatePlant.Instance;
            if (board == null || board != Board.Instance || factory == null || GameAPP.plantPrefab == null ||
                !GameAPP.plantPrefab.TryGetValue((int)type, out var prefab) || prefab == null)
                return null;
            var instance = factory.SetPlant(column, row, (int)type, isFreeSet: true);
            return instance != null ? instance.GetComponent<Plant>() : null;
        }
        public int GetPlantBuffsCount(PlantType plantType)
        {
            if (!plantBuffRecords.TryGetValue(plantType, out var map)) return 0;
            return map.Values.Sum();
        }
        public float GetQualityValue(float baseValue, Quality quality)
        {
            if (superUpgrade && quality == Quality.diamond) return baseValue * 25f;
            float mult = quality switch
            {
                Quality.silver => 2f,
                Quality.gold => 3f,
                Quality.diamond => 5f,
                Quality.iridescent => 10f,
                _ => 1f,
            };
            float res = baseValue * mult;
            bool highQ = (int)quality > 1;
            if (Lawnf.TravelDebuff(TravelDebuff.Shooting_高贵审美))
                res *= highQ ? 1.1f : 0.7f;
            if (Lawnf.TravelDebuff(TravelDebuff.Shooting_廉价审美))
                res *= highQ ? 0.7f : 1.1f;
            return res;
        }
        public int GetQualityValue(int baseValue, Quality quality)
        {
            if (superUpgrade && quality == Quality.diamond) return baseValue * 25;
            int mult = quality switch
            {
                Quality.silver => 2,
                Quality.gold => 3,
                Quality.diamond => 5,
                Quality.Default => 1,
                _ => 0,
            };
            int res = baseValue * mult;
            bool highQ = (int)quality > 1;
            if (Lawnf.TravelDebuff(TravelDebuff.Shooting_高贵审美))
                res = Lawnf.Multiply(res, highQ ? 1.25f : 0.85f);
            if (Lawnf.TravelDebuff(TravelDebuff.Shooting_廉价审美))
                res = Lawnf.Multiply(res, highQ ? 0.75f : 1.05f);
            return res;
        }
        public Quality GetRandomQuality(bool checkInGuaranteedMinimum = true, bool canIridescent = false)
        {
            if (maximumQualityDraw)
                return canIridescent ? Quality.iridescent : Quality.diamond;
            if (superUpgrade) return Quality.diamond;
            if (checkInGuaranteedMinimum && pityEnabled && noDiamondCount * LuckyMultiplier >= pityThreshold)
            {
                noDiamondCount = 0;
                totalPityTriggered++;
                if (InGameText.Instance != null)
                {
                    int curThres = (int)(pityThreshold / LuckyMultiplier);
                    InGameText.Instance.ShowText($"出保底了，当前保底阈值：{curThres}", 3f, -400f);
                }
                GameAPP.PlaySound(125, 0.5f, 1f);
                return Quality.diamond;
            }

            float normalWeight = 65f * Mathf.Pow(1.15f, Lucky);
            float silverWeight = 23f * Mathf.Pow(1.25f, Lucky);
            float goldWeight = 10f * Mathf.Pow(1.35f, Lucky);
            float diamondWeight = 2f * Mathf.Pow(1.75f, Lucky);
            float total = normalWeight + silverWeight + goldWeight + diamondWeight;
            float roll = UnityEngine.Random.value * total;
            Quality picked = Quality.Default;
            if (roll >= normalWeight && roll < total)
            {
                if (roll < normalWeight + silverWeight) picked = Quality.silver;
                else if (roll < normalWeight + silverWeight + goldWeight) picked = Quality.gold;
                else picked = Quality.diamond;
            }

            if (checkInGuaranteedMinimum)
            {
                if (picked != Quality.diamond) noDiamondCount++;
                else noDiamondCount = 0;
            }
            if (Lawnf.TravelDebuff(TravelDebuff.Shooting_点钻成金) && picked == Quality.diamond)
                picked = Quality.gold;
            if (Lawnf.TravelDebuff(TravelDebuff.Shooting_白银时代))
            {
                if (Lawnf.TravelDebuff(TravelDebuff.Shooting_点钻成金))
                    picked = (picked == Quality.diamond || picked == Quality.gold) ? Quality.Default : Quality.silver;
                else
                    picked = Quality.silver;
            }
            if (canIridescent && Lawnf.TravelAdvanced(AdvBuff.Shooting_两极分化))
            {
                if ((int)picked <= 2) return Quality.Default;
                if (picked == Quality.diamond) picked = Quality.iridescent;
            }
            return picked;
        }
        private static readonly (int stepLimit, int[] pool)[] WavePoolSchedule =
        {
            (1, new[] { 0 }),
            (2, new[] { 0, 2, 5 }),
            (3, new[] { 0, 2, 4, 5, 8, 3 }),
            (4, new[] { 2, 4, 5, 82, 6, 3 }),
            (5, new[] { 2, 4, 82, 81, 10, 6, 16, 9, 35 }),
            (6, new[] { 2, 4, 82, 81, 10, 6, 16, 9, 66, 35 }),
            (7, new[] { 4, 21, 81, 10, 16, 66, 35, 32 }),
            (8, new[] { 4, 21, 15, 10, 40, 109, 36, 34, 66 }),
            (9, new[] { 21, 15, 10, 40, 303, 36, 34, 256 }),
            (10, new[] { 21, 15, 10, 321, 303, 36, 34, 256 }),
            (11, new[] { 21, 15, 10, 321, 303, 36, 34, 30, 256 }),
            (12, new[] { 21, 15, 307, 321, 303, 36, 34, 30 }),
            (13, new[] { 21, 15, 307, 321, 303, 43, 34, 30 }),
            (14, new[] { 21, 15, 307, 321, 304, 43, 324 }),
            (15, new[] { 21, 307, 322, 304, 43, 324 }),
            (17, new[] { 127, 308, 322, 304, 233, 325 }),
            (18, new[] { 127, 308, 322, 305, 233, 326, 325 }),
            (19, new[] { 127, 308, 323, 305, 233, 326, 325 }),
        };

        private static readonly int[] TerminalWavePool = { 127, 309, 323, 305, 241, 325, 326 };

        private static readonly Dictionary<RandomZombieType, (int from, int to)[]> RouteReplacements =
            new Dictionary<RandomZombieType, (int from, int to)[]>
            {
                [RandomZombieType.Machine] = new[]
                {
                    (35, 38), (36, 39), (307, 69), (308, 251), (309, 255),
                    (16, 40), (321, 210), (3, 33), (6, 72), (303, 48),
                },
                [RandomZombieType.Animal] = new[]
                {
                    (35, 88), (36, 88), (43, 336), (233, 337), (241, 338),
                    (307, 77), (308, 251), (309, 226), (16, 83), (321, 86),
                    (3, 24), (6, 30), (325, 253), (326, 253),
                },
                [RandomZombieType.Pea] = new[]
                {
                    (16, 31), (2, 100), (4, 101), (5, 104), (8, 130),
                    (303, 118), (304, 225), (305, 306), (308, 301), (309, 302),
                    (321, 112), (322, 334), (323, 335), (325, 317), (324, 317), (326, 317),
                },
                [RandomZombieType.Snow] = new[]
                {
                    (3, 62), (16, 56), (2, 55), (4, 85), (8, 50),
                    (303, 226), (308, 49), (309, 57), (321, 238), (322, 334),
                    (323, 335), (325, 51), (324, 317), (326, 317),
                },
                [RandomZombieType.Air] = new[]
                {
                    (3, 25), (6, 29), (10, 119), (16, 26), (40, 26),
                    (321, 327), (322, 328), (323, 329), (9, 53), (233, 236),
                    (43, 245), (9, 45), (66, 63),
                },
            };

        private static void ReplacePoolType(List<ZombieType> pool, int from, int to)
        {
            var fromType = (ZombieType)from;
            var toType = (ZombieType)to;
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i] == fromType) pool[i] = toType;
            }
        }

        public static List<ZombieType> GetZombiePool(int wave, RandomZombieType route, int waveToAdd = 5)
        {
            int step = Mathf.Max(1, waveToAdd);
            int[] raw = TerminalWavePool;
            foreach (var tier in WavePoolSchedule)
            {
                if (wave < tier.stepLimit * step)
                {
                    raw = tier.pool;
                    break;
                }
            }

            var list = new List<ZombieType>(raw.Length);
            foreach (int id in raw) list.Add((ZombieType)id);

            if (route == RandomZombieType.Random)
                route = InitialRoutes[UnityEngine.Random.Range(0, InitialRoutes.Length)];

            if (RouteReplacements.TryGetValue(route, out var replacements))
            {
                foreach (var (from, to) in replacements)
                    ReplacePoolType(list, from, to);
            }
            return list;
        }
        public static ZombieType GetZombieType(int wave, int waveToAdd = 5)
        {
            if (Instance != null && Instance.endless)
                waveToAdd = 4;
            if (Lawnf.TravelDebuff(TravelDebuff.Shooting_步步紧逼))
                waveToAdd -= 1;

            var pool = GetZombiePool(wave, randomType, waveToAdd);
            if (pool == null || pool.Count == 0) return (ZombieType)0;

            if (GameAPP.zombiePrefab != null)
            {
                var ready = new List<ZombieType>(pool.Count);
                foreach (var entry in pool)
                {
                    int id = (int)entry;
                    if (id >= 0 && GameAPP.zombiePrefab.TryGetValue(id, out var prefab) && prefab != null)
                        ready.Add(entry);
                }
                if (ready.Count > 0) return ready[UnityEngine.Random.Range(0, ready.Count)];
                if (GameAPP.zombiePrefab.TryGetValue(0, out var basicPrefab) && basicPrefab != null)
                    return (ZombieType)0;
            }
            return pool[UnityEngine.Random.Range(0, pool.Count)];
        }
        public void GiftSpawn(long count, string giftName)
        {
            if (!CanSpawn || CreateZombie.Instance == null) return;
            int wave = board != null ? board.theWave : 1;
            int spawnNum = (int)Mathf.Clamp(count, 1L, 10L);
            for (int i = 0; i < spawnNum; i++)
                CreateZombie.Instance.SetZombie(9, RandomRow, (int)GetZombieType(wave), 9.5f + i * 0.2f, false);
            if (!string.IsNullOrEmpty(giftName))
                InGameText.Instance?.ShowText($"收到礼物 {giftName} x{count}", 3f, -400f);
        }
        private void GoNewScene(bool selectedSettings = false)
        {
            if (stage == 2)
                ApplyStageScene(scene2);
            else if (stage == 3)
                ApplyStageScene(scene3);

            if (!selectedSettings && endless && stage >= 3)
                randomType = InitialRoutes[UnityEngine.Random.Range(0, InitialRoutes.Length)];
        }

        private void ApplyStageScene(SceneType target)
        {
            SceneType previous = board.SceneLayout?.Type ?? board.sceneType;
            board.sceneType = target;
            if (board.SceneLayout?.Type != target)
            {
                var prefab = Resources.Load<GameObject>(GameLevel.Scene.SceneManager.GetBackgroundPath(target));
                var background = prefab != null
                    ? Instantiate(prefab, prefab.transform.position, prefab.transform.rotation, board.transform)
                    : null;
                var layout = GameLevel.Scene.SceneManager.CreateLayout(target,
                    background != null ? background : board.gameObject);
                int sun = board.theSun;
                var mowers = board.mowerArray;
                board.ApplySceneLayout(layout);
                if (mowers != null) Array.Copy(mowers, board.mowerArray, Mathf.Min(mowers.Length, layout.Rows));
                if (stage > 1) board.theSun = sun;
                if (background != null)
                {
                    ReplaceStageBackground(previous, background);
                    if (!background.TryGetComponent<SortingGroup>(out var sortingGroup))
                        sortingGroup = background.AddComponent<SortingGroup>();
                    sortingGroup.sortingOrder = -200;
                    board.ChangeMap(background);
                    if (background.GetComponentInChildren<FogMgr>(true) is FogMgr fog)
                        fog.Bind(board);
                    if (background.GetComponentInChildren<SnowMap>(true) is SnowMap snow)
                        snow.Bind(board);
                }
                else
                {
                    board.EnsureGridSystem();
                }
                EvolutionModeDirector.SetSnowEnvironmentActive(layout.HasSnow);
                EvolutionModeDirector.SetFogEnabled(layout.HasFog);
                foreach (var floor in board.GetComponentsInChildren<FloorMgr>(true))
                    if (floor.transform.parent == board.transform) floor.Configure(layout);
            }
            GameAPP.ChangeMusic(target.GetMusicType());
        }

        private void ReplaceStageBackground(SceneType previous, GameObject next)
        {
            if (stageBackground != null)
            {
                stageBackground.SetActive(false);
                Destroy(stageBackground);
            }
            else
            {
                string previousPath = GameLevel.Scene.SceneManager.GetBackgroundPath(previous);
                var original = previousPath != null ? Resources.Load<GameObject>(previousPath) : null;
                if (original != null)
                {
                    var scenery = new HashSet<string>();
                    foreach (Transform child in original.transform)
                        if (!child.TryGetComponent<FloorMgr>(out _)) scenery.Add(child.name);
                    foreach (Transform child in board.transform)
                        if (scenery.Contains(child.name)) child.gameObject.SetActive(false);
                }
            }
            stageBackground = next;
        }
        private void InitializeGodCoinRewards()
        {
            if (GameAPP.config == null) GameAPP.config = new GameConfig();
            if (GameAPP.config.shootingData == null) GameAPP.config.shootingData = new RogueShootingData();
            rewardData = GameAPP.config.shootingData;
            rewardPlayerName = GameAPP.playerName ?? string.Empty;
            rewardStore = EvolutionSaveProfiles.Current.LegacySaves();
            rewardSavePath = rewardStore.DirectoryPath;
            var wallet = rewardStore.Load<Wallet>(WalletFile, out var source);
            if (source == JsonSaveSource.Primary || source == JsonSaveSource.Backup)
                rewardData.godCoins = Mathf.Max(0, wallet.godCoins);
            godCoinRewards = new ShootingGodCoinRewardLedger(rewardData, SaveGodCoinRewards, ResolveGodCoinRewardData);
        }
        public bool IsTacticMaxUnlocked(AdvBuff buff)
        {
            return PlantUnlocks != null && PlantUnlocks.IsTacticMaxUnlocked($"Tactics:{buff}");
        }
        private void JacksonDriverBoss()
        {
            if (CreateZombie.Instance != null) CreateZombie.Instance.SetZombie(9, 2, 234, 9.5f, false);
        }
        public void LikeSpawn(long msg)
        {
            if (!CanSpawn || CreateZombie.Instance == null) return;
            totalLike += Math.Max(0L, msg);
            if (totalLike >= 100 && LiveConfig != null)
            {
                totalLike -= 100;
                int wave = board != null ? board.theWave : 1;
                CreateZombie.Instance.SetZombie(9, RandomRow, (int)GetZombieType(wave), 9.5f, false);
            }
        }
        private void OnPlantDeath(object value)
        {
            if (value is Plant plant) LosePlant(plant);
        }

        public async void LosePlant(Plant plant)
        {
            if (plant == null || !isActiveAndEnabled || board == null || board != Board.Instance ||
                plant.board != board || board.droppedAwardOrOver)
                return;
            PlayerUnit unit = playerUnits.Find(candidate => ReferenceEquals(candidate.plant, plant));
            if (unit == null || unit.reviving) return;
            PlantType pt = unit.type;
            float delay = reviveTimer;
            if (pt == (PlantType)251 || pt == (PlantType)1025 || pt == (PlantType)1054 || pt == (PlantType)217
                || (pt == (PlantType)13 && plantBuffRecords.ContainsKey(pt)))
                return;
            if (Lawnf.TravelDebuff(TravelDebuff.Shooting_神魂不稳))
                delay *= 1.5f;
            delay = Mathf.Max(1f, delay);
            if (InGameText.Instance != null)
                InGameText.Instance.ShowText($"{Lawnf.GetName(pt)}将在{delay / 1000f:F2}秒后复活", delay / 1000f, -400f);
            unit.reviving = true;
            unit.plant = null;
            try
            {
                var token = this.GetCancellationTokenOnDestroy();
                await UniTask.Delay((int)delay, false, PlayerLoopTiming.Update, token);
                if (!isActiveAndEnabled || board == null || board.droppedAwardOrOver) return;
                var revived = SpawnPlayerPlant(unit.type, 0, 0);
                if (revived == null) return;
                unit.plant = revived;
                ProtectRevivedPlant(revived);
                if (ReferenceEquals(unit, recordedUnit)) SampleRecord();
                if (Lawnf.TravelDebuff(TravelDebuff.Shooting_积重难返))
                    reviveTimer += 500f;
            }
            catch (OperationCanceledException) { }
            finally
            {
                unit.reviving = false;
            }
        }

        private static void ProtectRevivedPlant(Plant plant)
        {
            if (Lawnf.TravelDebuff(TravelDebuff.Shooting_冷冻冬眠))
                plant.TryBeDisable(3f, true);
            plant.damageProtectionUntil = Mathf.Max(plant.damageProtectionUntil, Time.time + RevivalProtectionSeconds);
            plant.Timers[(int)PlantTimer.IronCurtain] = Mathf.Max(plant.Timers[(int)PlantTimer.IronCurtain], RevivalProtectionSeconds);
            FlashRevivedPlant(plant).Forget();
        }

        private static async UniTask FlashRevivedPlant(Plant plant)
        {
            var token = plant.GetCancellationTokenOnDestroy();
            for (int flash = 0; flash < 3 && plant != null; flash++)
            {
                plant.FlashOnce();
                if (await UniTask.Delay(330, cancellationToken: token).SuppressCancellationThrow()) return;
            }
        }
        private bool LuckySc(string name, string msg)
        {
            if (string.IsNullOrEmpty(msg)) return false;
            var m = System.Text.RegularExpressions.Regex.Match(msg, @"(加|扣)(\d+\.?\d*)(幸运)");
            if (!m.Success) return false;
            if (!float.TryParse(m.Groups[2].Value, out float val)) return false;
            val = Mathf.Min(val, 1000f);
            bool add = m.Groups[1].Value == "加";
            if (InGameText.Instance != null)
                InGameText.Instance.ShowText(add ? $"{name}给你加了{val}幸运" : $"{name}给你扣了{val}幸运", 5f, -400f);
            float delta = val / 100f;
            maxLucky += add ? delta : -delta;
            Lucky += add ? delta : -delta;
            return true;
        }
        public void LuckyShow(float value)
        {
            if (!CanOpenBuffMenu) return;
            luckyShow = true;
            Lucky += value;
            try
            {
                ShowBuff(luckyDraw: true);
            }
            finally
            {
                // A draw can independently change lasting luck through 命运无常.
                Lucky -= value;
                luckyShow = false;
            }
        }
        public bool OnSc(string name, string msg) => LuckySc(name, msg) || SpawnSc(name, msg);
        public void PrintBuffRecords()
        {
            if (plantBuffRecords.Count == 0) { Debug.Log("[Shooting] No buff records"); return; }
            foreach (var kv in plantBuffRecords)
            {
                string summary = string.Join(", ", kv.Value.Select(p => p.Key + "=" + p.Value));
                Debug.Log($"[Shooting] {kv.Key}: {summary}");
            }
        }
        private void ProgressEnd()
        {
            upgrading = false;
            var lp = LevelProgress.Instance;
            if (lp == null) return;
            lp.useValue = false;
            lp.flagCount = 0;
            lp.value = () =>
            {
                if (board == null || board.maxSun <= 0) return 0f;
                return (float)board.theSun / board.maxSun;
            };
            if (lp.head != null) lp.head.gameObject.SetActive(true);
            if (lp.flags != null)
            {
                foreach (var entry in lp.flags)
                {
                    if (entry.Item1 != null) entry.Item1.SetActive(true);
                }
            }
        }
        private void ProgressStart(Zombie zombie)
        {
            var lp = LevelProgress.Instance;
            if (lp == null) return;
            lp.useValue = true;
            lp.value = () =>
            {
                if (zombie == null || zombie.TotalAllHealth <= 0) return 1f;
                return 1f - (float)zombie.CurrentAllHealth / zombie.TotalAllHealth;
            };
            if (lp.head != null) lp.head.gameObject.SetActive(false);
            if (lp.flags != null)
            {
                foreach (var entry in lp.flags)
                {
                    if (entry.Item1 != null) entry.Item1.SetActive(false);
                }
            }
        }
        private void QueueGodCoinReward(Action award, BoardStatistics statistics)
        {
            if (award == null)
            {
                UpdateGodCoinStatistics(statistics);
                return;
            }
            if (pendingGodCoinRewards.Count == 0)
            {
                try
                {
                    award();
                    UpdateGodCoinStatistics(statistics);
                    return;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[ShootingManager] Deferring God Coin reward save: {ex.Message}");
                }
            }
            pendingGodCoinRewards.Enqueue(award);
            GodCoinRewardDescription = "诸神币暂未保存，正在等待重试。";
            UpdateGodCoinStatistics(statistics);
            EnsureGodCoinRewardRetry();
        }

        private void EnsureGodCoinRewardRetry()
        {
            var host = GameAPP.Instance;
            if (retryingGodCoinRewards || pendingGodCoinRewards.Count == 0 || host == null || !host.isActiveAndEnabled)
                return;
            retryingGodCoinRewards = true;
            host.StartCoroutine(RetryGodCoinRewards());
        }

        public void QuickShowBuff() => ShowBuff();
        public void RandomSettings()
        {
            randomType = InitialRoutes[UnityEngine.Random.Range(0, InitialRoutes.Length)];
            for (int round = 1; round <= 3; round++)
            {
                var scenes = GetRoundScenes(round);
                SetRoundScene(round, scenes[UnityEngine.Random.Range(0, scenes.Count)]);
            }
            if (maxPlantCount <= 0) maxPlantCount = 5;
            if (BaseHealthMulitpier <= 0f) BaseHealthMulitpier = 1f;
            if (BaseDamageMultiplier <= 0f) BaseDamageMultiplier = 1f;
            if (BaseSpeedMultiplier <= 0f) BaseSpeedMultiplier = 1f;
        }
        public void RecordBuffChoice(PlantType plantType, string buffTitle)
        {
            if (!plantBuffRecords.TryGetValue(plantType, out var map))
            {
                map = new Dictionary<string, int>();
                plantBuffRecords[plantType] = map;
            }
            map[buffTitle ?? ""] = map.TryGetValue(buffTitle ?? "", out var n) ? n + 1 : 1;
        }
        private void RefisterMissionBuff(MultipleChoiceMenu menu)
        {
            if (menu == null || TravelMgr.Instance == null || UnityEngine.Random.value >= 0.1f * LuckyMultiplier)
                return;
            var pool = TravelMgr.AdvBuffData.Values.OfType<BaseCurse>()
                .Where(curse => curse.CanAppear).ToList();
            if (pool.Count == 0) return;

            var choice = pool[UnityEngine.Random.Range(0, pool.Count)];
            string title = "试炼：" + (Lawnf.Before(choice.Description, "：") ?? choice.BuffType.ToString());
            string desc = Lawnf.After(choice.Description, "：") ?? choice.Description;
            menu.RegisterOption(title, desc, () =>
            {
                if (choice.CanAppear) TravelMgr.Instance?.GetNormalBuff(choice.BuffType);
            }, frameType: Quality.curse);
        }
        private void RegisterCoreBuff(MultipleChoiceMenu menu)
        {
            if (menu == null) return;
            var unlocks = PlantUnlocks;
            var report = board?.damageReporter;
            foreach (PlantType pt in CurrentPlants)
            {
                if (!Config.configs.TryGetValue(pt, out var config)) continue;
                int totalChoices = GetPlantBuffsCount(pt);
                float damageShare = report == null ? 0f : 100f * report.GetDamage(pt) / Math.Max(1L, report.totalDamage);
                bool hasTransformation = plantBuffRecords.TryGetValue(pt, out var choices)
                    && choices.Keys.Any(title => title.Contains("质变"));
                foreach (var buff in config.Buffs)
                {
                    if (buff == null || (buff is UpgradeBuff && !unlocks.IsUpgradeUnlocked(pt, buff.ShowType))) continue;
                    string title = buff.Title;
                    int count = GetBuffChoiceCount(pt, title);
                    if (count >= buff.MaxCount || !buff.CanAppear
                        || (buff.ShowType != (PlantType)5009 && hasTransformation && title.Contains("质变")))
                        continue;
                    float appearance = buff.AppearWeight;
                    if (appearance < 1f && UnityEngine.Random.value > LuckyMultiplier * appearance) continue;

                    string description = buff.Description;
                    if (count > 0) description += $"\n已选了{count}次";
                    if (buff is UpgradeBuff && Config.configs.TryGetValue(buff.ShowType, out var targetConfig))
                        description += $"\n\n定位：{targetConfig.Role}";
                    else if (buff is GeneralBuff)
                        description += $"\n\n伤害占比：{damageShare:F2}%\n总词条数：{totalChoices}";
                    var capturedBuff = buff;
                    menu.RegisterOption(title, description, () =>
                    {
                        capturedBuff.OnGet();
                        RecordBuffChoice(pt, title);
                        RecordSelectedBuff(capturedBuff, title, capturedBuff.Rarity);
                    }, buff.ShowType, frameType: buff.Rarity);
                }
            }
        }
        private void RegisterExpertBuff(MultipleChoiceMenu menu)
        {
            if (menu == null || !RollOffer(0.01f) || ExpertPlants == null || !ExpertPlants.Any(CanRecruitPlant)) return;
            menu.RegisterOption("专家邀请", "从多个选项中自选一株专家植物", () =>
            {
                menu.actionOnExit += ShowExpertBuffMenu;
            }, (PlantType)5002, frameType: Quality.diamond);
        }

        private void RegisterGetPlantBuff(MultipleChoiceMenu baseMenu)
        {
            if (baseMenu == null || currentPlantCount >= maxPlantCount || RestPlants == null) return;
            var eligible = RestPlants.Where(type => CanRecruitPlant(type) && CanSelectPlant(type)).ToList();
            if (eligible.Count == 0) return;
            baseMenu.RegisterOption("获得新植物", "从已购买的植物中选择一株", () =>
            {
                baseMenu.actionOnExit += () => ShowRecruitMenu(eligible, expert: false);
            }, (PlantType)1410, frameType: Quality.silver);
        }

        private bool CanRecruitPlant(PlantType type)
        {
            return (DuoPartnerRecord == null || DuoPartnerRecord.basicPlant != type)
                && (YourPlants == null || !YourPlants.Contains(type))
                && (CurrentPlants == null || !CurrentPlants.Contains(type));
        }

        private bool RollOffer(float chance) => UnityEngine.Random.value < chance * LuckyMultiplier;

        private void RegisterOtherBuff(MultipleChoiceMenu menu)
        {
            if (menu == null) return;
            if (RollOffer(0.15f) && Lucky < maxLucky)
            {
                Quality luckyQuality = GetRandomQuality();
                float luckyGain = GetQualityValue(0.25f, luckyQuality);
                menu.RegisterOption("幸运", $"幸运提高{luckyGain * 100f:F0}\n当前幸运值：{LuckyString}/{maxLucky * 100f:F0}",
                    () => Lucky += luckyGain, (PlantType)229, frameType: luckyQuality);
            }
            if (RollOffer(0.15f))
            {
                Quality quality = GetRandomQuality();
                float bonus = GetQualityValue(0.1f, quality);
                menu.RegisterOption("伤害增幅", $"全体植物获得{bonus * 100f:F0}%伤害增幅", () =>
                {
                    if (TravelMgr.Instance != null) TravelMgr.Instance.damageAmplification += bonus;
                }, frameType: quality);
            }
            if (RollOffer(0.15f))
            {
                Quality refreshQuality = GetRandomQuality();
                int refreshGain = Mathf.Max(1, GetQualityValue(1, refreshQuality));
                menu.RegisterOption("合理投资", $"获得{refreshGain}次词条刷新的机会", () => refreshCount += refreshGain,
                    frameType: refreshQuality);
            }
            if (RollOffer(0.15f))
            {
                Quality quality = GetRandomQuality();
                int amount = GetQualityValue(5000, quality);
                if (randomType == RandomZombieType.Pea || randomType == RandomZombieType.Random)
                    amount *= 10;
                menu.RegisterOption("保护", $"全体植物获得{amount}护盾，复活后依然生效",
                    () => GrantPersistentProtection(amount), frameType: quality);
            }
            if (RollOffer(0.15f))
            {
                Quality quality = superUpgrade ? Quality.diamond : GetRandomQuality();
                float reduction = superUpgrade ? 0.99f : GetQualityValue(0.1f, quality);
                menu.RegisterOption("复活", $"复活时间降低{reduction * 100f:F0}%", () =>
                {
                    reviveTimer = superUpgrade ? 1f : reviveTimer * (1f - reduction);
                }, frameType: quality);
            }
            if (RollOffer(0.1f) && !uncrashable)
            {
                menu.RegisterOption("碾压保护", "全体植物抵御碾压并立即获得3000护盾", () =>
                {
                    uncrashable = true;
                    GrantPersistentProtection(3000f);
                }, zombieType: (ZombieType)35, frameType: Quality.silver);
            }
            if (RollOffer(0.1f) && !Lawnf.TravelAdvanced(AdvBuff.Shooting_爆炸保护))
            {
                menu.RegisterOption("爆炸保护", "小丑爆炸伤害降低至1000，并立即获得3000护盾", () =>
                {
                    TravelMgr.Instance?.GetNormalBuff(AdvBuff.Shooting_爆炸保护);
                    GrantShield(3000f);
                }, zombieType: (ZombieType)24, frameType: Quality.silver);
            }
            if (RollOffer(0.1f) && !Lawnf.TravelAdvanced(AdvBuff.Shooting_护盾保护))
            {
                menu.RegisterOption("护盾保护", "全体植物获得6000护盾，持有护盾的植物每秒回复0.1%护盾量的生命值", () =>
                {
                    TravelMgr.Instance?.GetNormalBuff(AdvBuff.Shooting_护盾保护);
                    GrantShield(6000f);
                }, frameType: Quality.silver);
            }
            ShootingGroupBuff.RegisterGeneralBuff(menu, this);
            if (UnityEngine.Random.value < 0.0001f)
                RegisterSuperBuff(menu);
        }

        private void RegisterSuperBuff(MultipleChoiceMenu menu)
        {
            switch (UnityEngine.Random.Range(0, 4))
            {
                case 0:
                    menu.RegisterOption("超质变：腐化", "获得词条：腐化",
                        () => TravelMgr.Instance?.GetNormalBuff(AdvBuff.腐化), frameType: Quality.iridescent);
                    break;
                case 1:
                    menu.RegisterOption("超质变：步步高升", "所有词条一定是最高品质，且钻石词条的加成x5",
                        () => superUpgrade = true, frameType: Quality.iridescent);
                    break;
                case 2:
                    var first = (PlantType)969;
                    var second = (PlantType)953;
                    menu.RegisterOption("超质变：力量会给予希望",
                        $"获得词条：力量会给予希望\n{Lawnf.GetName(first)}与{Lawnf.GetName(second)}获得600%攻击力加成",
                        () =>
                        {
                            TravelMgr.Instance?.GetNormalBuff(AdvBuff.力量会给予希望);
                            GetNewPlant(first);
                            GetNewPlant(second);
                            var data = TravelMgr.Instance?.data;
                            data?.AddDamage(first, 6f);
                            data?.AddDamage(second, 6f);
                        }, first, frameType: Quality.iridescent);
                    break;
                case 3:
                    menu.RegisterOption("超质变：神秘大炮", "获得一个神秘大炮", () =>
                    {
                        var cannon = Resources.Load<GameObject>("items/boardgame/nutshooting/Cannon");
                        if (cannon != null) Instantiate(cannon, board.transform);
                    }, (PlantType)3, frameType: Quality.iridescent);
                    break;
            }
        }

        private void GrantShield(float amount)
        {
            foreach (var plant in Lawnf.GetAllPlants(board))
                if (plant != null) plant.GetShield(amount);
        }

        private void GrantPersistentProtection(float amount)
        {
            shieldHealth += amount;
            foreach (var plant in Lawnf.GetAllPlants(board))
            {
                if (plant == null) continue;
                protectedPlants.GetOrCreateValue(plant);
                if (uncrashable) plant.uncrashable = true;
                plant.GetShield(amount);
            }
        }

        private void ProtectNewPlant(object value)
        {
            if (!isActiveAndEnabled || Board.Instance != board || value is not Plant plant || plant == null
                || plant.board != board || (shieldHealth <= 0f && !uncrashable) || protectedPlants.TryGetValue(plant, out _))
                return;
            // The plant-create event also fires when the glove puts an existing plant down.
            protectedPlants.GetOrCreateValue(plant);
            if (uncrashable) plant.uncrashable = true;
            if (shieldHealth > 0f) plant.GetShield(shieldHealth);
        }
        internal bool TryBeginPlantReinforcement(Plant plant, out float configurationSpeedBonus)
        {
            if (reinforcedPlants.TryGetValue(plant, out var reinforcement))
            {
                configurationSpeedBonus = reinforcement.configurationSpeedBonus;
                return false;
            }
            reinforcedPlants.Add(plant, new PlantReinforcement());
            configurationSpeedBonus = 0f;
            return true;
        }

        public void ReinforcePlant(Plant plant)
        {
            if (plant == null || !Config.configs.TryGetValue((PlantType)plant.thePlantType, out var config)) return;
            float initialSpeed = plant.thePlantSpeed;
            config.ReinforcePlant(plant);
            reinforcedPlants.GetValue(plant, _ => new PlantReinforcement()).configurationSpeedBonus =
                plant.thePlantSpeed - initialSpeed;
        }
        private RogueShootingData ResolveGodCoinRewardData()
        {
            if (!string.Equals(GameAPP.playerName ?? string.Empty, rewardPlayerName ?? string.Empty, StringComparison.Ordinal)
                || !string.Equals(EvolutionSaveProfiles.Current.LegacySaves().DirectoryPath, rewardSavePath, StringComparison.Ordinal))
                throw new InvalidOperationException("Active player profile changed before persisting God Coins.");
            if (GameAPP.config == null)
                throw new InvalidOperationException("GameAPP.config is unavailable.");
            if (GameAPP.config.shootingData == null)
                GameAPP.config.shootingData = new RogueShootingData();
            rewardData = GameAPP.config.shootingData;
            return rewardData;
        }
        private IEnumerator RetryGodCoinRewards()
        {
            retryingGodCoinRewards = true;
            try
            {
                while (pendingGodCoinRewards.Count > 0)
                {
                    var act = pendingGodCoinRewards.Peek();
                    bool ok = false;
                    try
                    {
                        act?.Invoke();
                        pendingGodCoinRewards.Dequeue();
                        UpdateGodCoinStatistics(board != null ? board.boardStatistics : null);
                        ok = true;
                    }
                    catch
                    {
                        ok = false;
                    }
                    if (!ok)
                        yield return new WaitForSecondsRealtime(0.5f);
                }
            }
            finally
            {
                retryingGodCoinRewards = false;
            }
        }
        private void SaveGodCoinRewards()
        {
            var data = ResolveGodCoinRewardData();
            if (data == null)
                throw new InvalidOperationException("RogueShootingData is null.");
            if (!TrySaveShootingWallet(rewardStore, data))
                throw new IOException("Could not persist the shooting wallet.");
        }
        public int SettleGodCoins(GameResult result)
        {
            if (!godCoinSettlementReported && result != GameResult.None)
            {
                int capturedStage = stage;
                int capturedMaxStage = maxStage;
                int capturedWave = board != null ? board.theWave : 0;
                bool capturedHell = hellMode;
                bool capturedEndless = endless;
                BoardStatistics stats = board != null ? board.boardStatistics : null;
                godCoinSettlementReported = true;
                if (result == GameResult.Victory) Data?.OnBoardWin(this);
                QueueGodCoinReward(() =>
                {
                    if (godCoinRewards == null) InitializeGodCoinRewards();
                    int coins = godCoinRewards.Settle(result, capturedMaxStage, capturedHell, capturedEndless, capturedStage, capturedWave);
                    GodCoinRewardDescription = $"获得{coins}神币";
                }, stats);
            }
            return godCoinRewards != null ? godCoinRewards.TotalAwarded : 0;
        }
        private bool CanOpenBuffMenu => isActiveAndEnabled && activeBuffMenu == null
            && board != null && Board.Instance == board;

        internal bool IsActiveBuffMenu(MultipleChoiceMenu menu)
        {
            return isActiveAndEnabled && board != null && Board.Instance == board && activeBuffMenu == menu;
        }

        internal bool TryOpenBuffMenu(out MultipleChoiceMenu menu)
        {
            menu = null;
            if (!CanOpenBuffMenu || UIResourcesLoader.Push<MultipleChoiceMenu>(UIType.MultipleChoiceMenu, out menu) == null)
                return false;
            RestoreBuffMenuTimeScale();
            var opened = menu;
            activeBuffMenu = opened;
            buffMenuTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            opened.actionOnExit += () =>
            {
                if (activeBuffMenu != opened) return;
                activeBuffMenu = null;
                RestoreBuffMenuTimeScale();
            };
            return true;
        }

        private void RestoreBuffMenuTimeScale()
        {
            if (!buffMenuTimeScale.HasValue) return;
            if (Time.timeScale == 0f) Time.timeScale = buffMenuTimeScale.Value;
            buffMenuTimeScale = null;
        }

        internal void ShowBuff(bool luckyDraw = false)
        {
            if (!TryOpenBuffMenu(out var menu)) return;
            bool maxTransaction = Lawnf.TravelAdvanced(AdvBuff.Shooting_交易Max);
            maximumQualityDraw = !endless && Lawnf.TravelAdvanced(AdvBuff.Shooting_系统1) && RollOffer(0.01f);
            try
            {
                if (maximumQualityDraw)
                {
                    GameAPP.PlaySound(125, 0.5f, 1f);
                    InGameText.Instance?.DelayShow("词条大爆发！");
                }
                if (Lawnf.TravelDebuff(TravelDebuff.Shooting_命运无常))
                {
                    int adjustment = UnityEngine.Random.Range(-27, 24);
                    Lucky += adjustment / 100f;
                    InGameText.Instance?.DelayShow($"命运无常：获得了{adjustment}幸运");
                }

                RegisterCoreBuff(menu);
                RegisterOtherBuff(menu);
                if (hellMode) RefisterMissionBuff(menu);
                RegisterExpertBuff(menu);
                RegisterGetPlantBuff(menu);
            }
            finally
            {
                maximumQualityDraw = false;
            }

            if (maxTransaction)
            {
                refreshCount = Mathf.Max(0, Mathf.RoundToInt(Lucky * 2f) - 1);
                menu.optionDatas.RemoveAll(option => option.title == "幸运" || option.title == "合理投资");
            }
            menu.SetCancelable(false);
            menu.KeySelect = true;
            menu.SetRefreshable(true, luckyDraw ? 0 : refreshCount,
                interactable: !luckyDraw && refreshCount > 0, enableTurnPage: true);
            if (!luckyDraw)
            {
                bool unreasonableInvestment = Lawnf.TravelDebuff(TravelDebuff.Shooting_无理投资);
                menu.actionOnRefresh += () =>
                {
                    if (!IsActiveBuffMenu(menu) || refreshCount <= 0) return;
                    refreshCount--;
                    menu.PopMenu();
                    ShowBuff();
                    if (unreasonableInvestment) Lucky -= 0.25f;
                    if (maxTransaction) Lucky -= 0.5f;
                };
            }

            if (menu.OptionCount == 0)
                menu.RegisterOption("什么都没有", "当前没有可选词条，可继续战斗\n更多植物和路线可前往「图鉴 → 诸神图鉴」购买解锁", null);
            foreach (var option in menu.optionDatas)
            {
                UnityAction apply = option.call;
                option.call = () =>
                {
                    if (!IsActiveBuffMenu(menu)) return;
                    apply?.Invoke();
                    if (maxTransaction && apply != null)
                    {
                        float cost = option.quality switch
                        {
                            Quality.Default => 0.25f,
                            Quality.silver => 0.5f,
                            Quality.gold or Quality.random => 0.4f,
                            Quality.diamond or Quality.curse or Quality.iridescent => 1f,
                            _ => 0f,
                        };
                        if (cost > 0f) Lucky -= cost;
                    }
                    menu.PopMenu();
                };
            }
            menu.RegisterWindow(Mathf.Min(menu.OptionCount, 5));
        }

        private void ShowWaveBuff()
        {
            if (!CanSpawn || board != Board.Instance || currentPlantCount == 0 || activeBuffMenu != null) return;
            int wave = board.theWave;
            if (wave <= 0 || wave > board.theMaxWave) return;
            if (wave % 4 == 0)
            {
                if (Lawnf.TravelAdvanced(AdvBuff.Shooting_交易Max))
                {
                    Lucky += Mathf.Min(1f, Lucky * 0.2f);
                    Lucky += 0.25f;
                }
                ShowBuff();
            }
            else if (hellMode && stage == 1 && (wave == 10 || wave == 50 || wave == 90))
            {
                LuckyShow(debuffPoint * 0.01f);
            }
        }
        private void ShowExpertBuffMenu()
        {
            if (ExpertPlants == null) return;
            var eligible = ExpertPlants.Where(CanRecruitPlant).Distinct().ToList();
            var choices = new List<PlantType>();
            while (eligible.Count > 0 && choices.Count < 3)
            {
                int index = UnityEngine.Random.Range(0, eligible.Count);
                choices.Add(eligible[index]);
                eligible.RemoveAt(index);
            }
            ShowRecruitMenu(choices, expert: true);
        }

        private void ShowRecruitMenu(List<PlantType> eligible, bool expert)
        {
            if (eligible.Count == 0 || !TryOpenBuffMenu(out var menu)) return;
            foreach (PlantType type in eligible)
            {
                string name = Lawnf.GetName(type);
                var data = Data;
                int wins = data != null ? data.GetValue(data.plant, type) : 0;
                string description = expert ? $"获得新植物：{name}"
                    : wins == 0 ? "获得新植物\n\n还没有使用该植物通关过" : $"获得新植物\n\n已使用该植物通关了{wins}次";
                if (!expert && Config.configs.TryGetValue(type, out var config))
                    description += $"\n\n定位：{config.Role}";
                menu.RegisterOption(expert ? "专家邀请" : name, description, () =>
                {
                    if (!IsActiveBuffMenu(menu)) return;
                    menu.PopMenu();
                    if (CanRecruitPlant(type)) GetNewPlant(type);
                }, type, frameType: Quality.Default);
            }
            menu.SetCancelable(false);
            menu.KeySelect = true;
            menu.RegisterWindow(Mathf.Min(eligible.Count, expert ? 3 : 5));
            menu.SetRefreshable(true, expert ? refreshCount : 0, interactable: expert && refreshCount > 0,
                enableTurnPage: !expert);
            if (expert)
            {
                menu.actionOnRefresh += () =>
                {
                    if (!IsActiveBuffMenu(menu) || refreshCount <= 0) return;
                    refreshCount--;
                    menu.PopMenu();
                    ShowExpertBuffMenu();
                };
            }
        }
        private void SnowBoss()
        {
            var spawn = CreateZombie.Instance;
            if (spawn == null) return;
            var unit = spawn.SetZombie(9, 2, (int)ZombieType.UltimateSnowZombie, 9.9f);
            if (unit == null || !unit.TryGetComponent<UltimateSnowZombie>(out var snowBoss)) return;

            snowBoss.boss = true;
            RegisterStageBoss(snowBoss, 70f, MusicType.Snow_boss);
        }

        private void RegisterStageBoss(Zombie boss, float health, MusicType music)
        {
            spawnedBossStage = stage;
            Lawnf.SetZombieHealth(boss, health);
            if (Lawnf.TravelDebuff(10033)) Lawnf.SetZombieHealth(boss, 1.3f);
            GameAPP.ChangeMusic(music);
            ProgressStart(boss);
            int completedStage = stage;
            boss.onDeath += defeated => OnStageBossDeath(defeated, completedStage);
        }

        private void OnStageBossDeath(Zombie defeated, int completedStage)
        {
            if (!CanSpawn || board != Board.Instance || stage != completedStage) return;
            if (completedStage != maxStage)
            {
                CompleteRound(completedStage);
                return;
            }
            ProgressEnd();
        }
        public bool SpawnSc(string name, string msg)
        {
            if (!CanSpawn || string.IsNullOrEmpty(msg)) return false;
            SpawnZombie(1, RandomRow, 1);
            return true;
        }
        private void SpawnZombie(int level, int row, int count)
        {
            if (CreateZombie.Instance == null) return;
            for (int i = 0; i < count; i++)
                CreateZombie.Instance.SetZombie(9, row, (int)GetZombieType(board != null ? board.theWave : 1), 9.5f + i * 0.4f, false);
        }
        private void Start()
        {
            if (board == null) board = Board.Instance;
            if (FruitNinjaMode)
            {
                InitializeFruitNinjaProgression();
                return;
            }
            EventManager.AddListener(GameEvent.BoardWaveAdd, UpdateDuoPartner, this);
            EventManager.AddListener(GameEvent.SpawnOver, RestoreWaveSpawnRows, this);
            EventManager.AddListener(GameEvent.SpawnOver, SummonBoss, this);
            EventManager.AddListener_obj(GameEvent.ZombieDeath, EnterNextRound, this);
            EventManager.AddListener(GameEvent.OnBoardWin, FinishRecord, this);
            if (board != null && board.boardTag.rogueShooting)
            {
                EventManager.AddListener(GameEvent.BoardWaveAdd, ApplyWaveSpawnRows, this);
                EventManager.AddListener(GameEvent.BoardWaveAdd, ShowWaveBuff, this);
                EventManager.AddListener_obj(GameEvent.OnPlantCreate, ProtectNewPlant, this);
                EventManager.AddListener_obj(GameEvent.OnPlantDeath, OnPlantDeath, this);
                ApplyStageScene(scene1);
            }
            UpdateStartingRouteShield();
            UpdateRoundData();
        }

        private void ApplyWaveSpawnRows()
        {
            RestoreWaveSpawnRows();
            if (board == null || board != Board.Instance || board.roadNum <= 0) return;

            var rows = new List<int>(board.roadNum);
            bool[] originalMask = board.disAllowSetZombie;
            for (int row = 0; row < board.roadNum; row++)
            {
                if (originalMask == null || row >= originalMask.Length || !originalMask[row])
                    rows.Add(row);
            }
            int available = rows.Count;
            Shooting_慎行Max.FilterSpawnRows(rows);
            if (rows.Count == available) return;

            // BoardSpawner reads this mask while it builds the wave, including terrain rerouting.
            originalSpawnMask = originalMask;
            waveSpawnRows = rows;
            filteredSpawnMask = new bool[board.roadNum];
            for (int row = 0; row < filteredSpawnMask.Length; row++)
                filteredSpawnMask[row] = !rows.Contains(row);
            board.disAllowSetZombie = filteredSpawnMask;
        }

        internal void ApplyWaveSpawnRow(Zombie zombie)
        {
            if (waveSpawnRows == null || zombie == null || zombie.board != board ||
                zombie.isMindControlled || TypeMgr.IsBossZombie(zombie.theZombieType) ||
                waveSpawnRows.Contains(zombie.theZombieRow))
                return;

            // Some special zombie types override the row after BoardSpawner chooses it.
            int oldRow = zombie.theZombieRow;
            int newRow = waveSpawnRows[UnityEngine.Random.Range(0, waveSpawnRows.Count)];
            float x = zombie.transform.position.x;
            float yOffset = board.SceneLayout != null
                ? board.SceneLayout.HeightAtX(newRow, x) - board.SceneLayout.HeightAtX(oldRow, x)
                : (oldRow - newRow) * (board.roadNum == 5 ? 1.67f : 1.45f);
            zombie.theZombieRow = newRow;
            zombie.transform.position += Vector3.up * yOffset;
            CreateZombie.Instance?.SetLayer(newRow, zombie.gameObject);
        }

        private void RestoreWaveSpawnRows()
        {
            if (filteredSpawnMask == null) return;
            if (board != null && ReferenceEquals(board.disAllowSetZombie, filteredSpawnMask))
                board.disAllowSetZombie = originalSpawnMask;
            filteredSpawnMask = null;
            originalSpawnMask = null;
            waveSpawnRows = null;
        }

        private void SummonBoss()
        {
            if (!CanSpawn || board != Board.Instance || !board.boardTag.rogueShooting
                || maxStage == 0 || stage == spawnedBossStage
                || board.theWave != board.theMaxWave || CreateZombie.Instance == null)
                return;

            if (board.sceneType == SceneType.NightWinter)
            {
                SnowBoss();
                return;
            }

            (int row, float health, MusicType music) = board.sceneType switch
            {
                SceneType.Day or SceneType.NormalBeach => (2, 100f, MusicType.HorseBoss),
                SceneType.Swamp => (2, 100f, MusicType.SeaBoss),
                SceneType.Night => (0, 50f, MusicType.Boss),
                SceneType.ShootingDay => (0, 50f, MusicType.Boss2),
                SceneType.Desert => (2, 50f, MusicType.Boss2),
                _ => (-1, 0f, default(MusicType))
            };
            if (row < 0) return;

            var unit = CreateZombie.Instance.SetZombie(9, row, (int)GetSceneBoss(board.sceneType), 9.9f,
                isIdle: false, ignoreTerrain: true);
            if (unit == null || !unit.TryGetComponent<Zombie>(out var boss)) return;
            if (boss is HorseBoss horse) horse.spawnCountPerRow = 10;
            RegisterStageBoss(boss, health, music);
        }
        public bool TryGetPlant(PlantType thePlantType, out Plant plant)
        {
            if (applyingDuoBuff)
                return TryGetDuoBuffTarget(thePlantType, out plant);
            if (board != null && board.boardTag.rogueShooting && !FruitNinjaMode)
            {
                plant = playerUnits.Find(unit => unit.type == thePlantType && unit.plant != null && unit.plant.theStatus != 1)?.plant;
                return plant != null;
            }
            foreach (var p in Lawnf.GetAllPlants(board))
            {
                if (p != null && !IsDuoPartner(p) && (PlantType)p.thePlantType == thePlantType)
                {
                    plant = p;
                    return true;
                }
            }
            plant = null;
            return false;
        }

        internal bool IsPlayerPlant(Plant plant) =>
            playerUnits.Any(unit => ReferenceEquals(unit.plant, plant));

        private void Update()
        {
            if (activeBuffMenu == null) RestoreBuffMenuTimeScale();
            if (board == null) board = Board.Instance;
            // Host creation and failed writes can straddle a victory or pause.
            EnsureGodCoinRewardRetry();
            if (!selectionHintInitialized && board != null && Board.Instance == board && board.boardTag.rogueShooting
                && GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting && InGameUI.Instance != null)
            {
                selectionHintInitialized = true;
                ShootingAlmanacSelectionHint.Create(InGameUI.Instance);
            }
            if (FruitNinjaMode || board == null || board != Board.Instance || !M16WorldPointer.CanPlay || TouchSkillRouter.ModalOpen)
            {
                if (trackHold != null) trackHold.Cancel();
                return;
            }
            if (canTab && (board.boardTag.rogueShooting || GameAPP.theBoardType == TouchBoardType)
                && trackHold == null && board.theInGameUI != null
                && board.theInGameUI.TryGetComponent<InGameUI>(out var hud))
            {
                var button = hud.CreateTrackingButton();
                if (button != null) trackHold = button.gameObject.AddComponent<ShootingTrackHold>();
            }
            UpdateDuoPartner();
            var plants = Lawnf.GetAllPlants(board);
            if (plants != null)
                plants.RemoveAll(IsDuoPartner);
            if (canTab && ((trackHold != null && trackHold.IsHeld) || Input.GetKey(KeyCode.Tab))
                && plants != null && plants.Count == 1)
            {
                var solo = plants[0];
                var zombies = Lawnf.GetAllZombies(board);
                if (solo != null && zombies != null)
                {
                    var target = zombies.Where(z => z != null && z.theStatus != 1 && !z.isMindControlled)
                        .OrderBy(z => z.transform.position.x)
                        .FirstOrDefault();
                    if (target != null && solo.thePlantRow != target.theZombieRow && CreatePlant.Instance != null)
                    {
                        CreatePlant.Instance.SetPlant(0, target.theZombieRow, solo.thePlantType, solo.gameObject);
                    }
                }
            }
            if (Input.GetKeyDown(KeyCode.CapsLock))
            {
                continuousMove = !continuousMove;
                InGameText.Instance?.ShowText($"连续移动模式已{(continuousMove ? "开启" : "关闭")}", 3f, -400f);
            }
        }
        private void LateUpdate()
        {
            RestoreWaveSpawnRows();
            SampleRecord();
            SortProjectiles(board);
        }

        internal static void SortProjectiles(Board field)
        {
            if (field == null || field != Board.Instance || field.bulletArray == null) return;
            foreach (var bullet in field.bulletArray)
            {
                if (bullet != null) SortProjectile(bullet.gameObject);
            }
        }

        internal static void SortProjectile(GameObject projectile)
        {
            SetForegroundLayer(projectile, ProjectileSortingLayer);
        }

        internal static void SortWeaponEffect(Renderer effect)
        {
            SetForegroundLayer(effect.gameObject, AimSortingLayer);
            effect.sortingLayerID = AimSortingLayer;
        }

        private static void SetForegroundLayer(GameObject visual, int layer)
        {
            if (!visual.TryGetComponent<SortingGroup>(out var group))
                group = visual.AddComponent<SortingGroup>();
            // The lane factory can re-sort individual renderers when the projectile changes rows.
            // A root group keeps the whole visual above the units while retaining internal draw order.
            if (group.sortingLayerID != layer) group.sortingLayerID = layer;
            if (!group.sortAtRoot) group.sortAtRoot = true;
        }

        private void UpdateGodCoinStatistics(BoardStatistics statistics)
        {
            if (statistics == null || godCoinRewards == null) return;
            statistics.hasGodCoinReward = godCoinRewards.TotalAwarded > 0;
            statistics.godCoinsEarned = godCoinRewards.TotalAwarded;
            statistics.godCoinRewardDescription = GodCoinRewardDescription ?? string.Empty;
        }
        public void UpdateRoundData()
        {
            BaseHealthMulitpier = stage <= 1 ? healthMultiplier1 : stage == 2 ? healthMultiplier2 : healthMultiplier3;
            if (FruitNinjaMode || board == null || !board.boardTag.rogueShooting || board.config == null) return;
            board.config.zombieHealthMultiplier = BaseHealthMulitpier;
            board.config.zombieDamageMultiplier = stage <= 1 ? damageMultiplier1 : stage == 2 ? damageMultiplier2 : damageMultiplier3;
            board.config.zombieSpeedMultiplier = stage <= 1 ? speedMultiplier1 : stage == 2 ? speedMultiplier2 : speedMultiplier3;
        }
        public void UpgradePlant(PlantType from, PlantType to)
        {
            if (applyingDuoBuff || from == to || !CurrentPlants.Contains(from)) return;
            if (GameAPP.plantPrefab == null || !GameAPP.plantPrefab.TryGetValue((int)to, out var prefab) || prefab == null)
                return;

            SampleRecord();
            bool evolved = false;
            foreach (PlayerUnit unit in playerUnits)
            {
                if (unit.type != from) continue;
                Plant previous = unit.plant;
                if (!unit.reviving)
                {
                    if (previous == null) continue;
                    Plant replacement = SpawnPlayerPlant(to, previous.thePlantColumn, previous.thePlantRow);
                    if (replacement == null) continue;
                    unit.plant = replacement;
                    previous.Die();
                }
                unit.type = to;
                RecordEvolution(unit, from);
                evolved = true;
            }
            if (!evolved) return;
            if (!playerUnits.Any(unit => unit.type == from)) CurrentPlants.Remove(from);
            if (!CurrentPlants.Contains(to)) CurrentPlants.Add(to);
        }
        private void ZombieBoss()
        {
            if (CreateZombie.Instance != null) CreateZombie.Instance.SetZombie(9, 2, 44, 9.5f, false);
        }
        private void ZombieBoss2()
        {
            if (CreateZombie.Instance != null) CreateZombie.Instance.SetZombie(9, 2, 46, 9.5f, false);
        }

        private void DrownBoss()
        {
            var spawn = CreateZombie.Instance;
            if (spawn == null) return;
            var unit = spawn.SetZombie(9, 2, 339, 9.9f);
            if (unit == null || !unit.TryGetComponent<Zombie>(out var boss)) return;
            RegisterStageBoss(boss, 100f, MusicType.SeaBoss);
        }

        public bool FruitNinjaMode => fruitNinja != null;
        public bool IsDuoMode => GameAPP.theBoardType == 1 && GameAPP.theBoardLevel == 203;

        private void InitializeFruitNinjaProgression()
        {
            if (board == null) return;
            BaseHealthMulitpier = healthMultiplier1;
            BaseDamageMultiplier = damageMultiplier1;
            BaseSpeedMultiplier = speedMultiplier1;
            EventManager.AddListener(GameEvent.SpawnOver, SummonBoss, this);
            EventManager.AddListener_obj(GameEvent.ZombieDeath, EnterNextRound, this);
            UpdateRoundData();
            if (scene1 != default)
                ApplyStageScene(scene1);
            if (fruitNinja != null) fruitNinja.OnEvolutionSceneChanged();
        }

        private bool CanChooseRoundSettings
        {
            get
            {
                if (FruitNinjaMode) return false;
                return LevelCompletionData.IsCompleted((LevelType)GameAPP.theBoardType, GameAPP.theBoardLevel);
            }
        }

        public async UniTask SelectFirstRoundSettings()
        {
            if (!CanChooseRoundSettings)
            {
                RefreshRoundSpawns();
                return;
            }
            var tcs = new UniTaskCompletionSource();
            var token = this.GetCancellationTokenOnDestroy();
            ShowRoundChoices(1, () =>
            {
                if (board == null || board != Board.Instance) return;
                ApplyStageScene(scene1);
                RefreshRoundSpawns();
                UpdateStartingRouteShield();
                GameAPP.theGameStatus = (int)GameAPP.GameStatus.InInterlude;
                Time.timeScale = GameSpeedMgr.Normalize(GameAPP.gameSpeed);
                tcs.TrySetResult();
            });
            await tcs.Task.AttachExternalCancellation(token);
        }

        private MultipleChoiceMenu OpenRoundChoice()
        {
            if (UIResourcesLoader.Push<MultipleChoiceMenu>(UIType.MultipleChoiceMenu2, out var menu) == null)
                return null;
            menu.confirmMode = true;
            menu.SetCancelable(false, true);
            Time.timeScale = 0f;
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.Pause;
            return menu;
        }

        private static List<SceneType> GetRoundScenes(int round)
        {
            if (round == 1) return new List<SceneType> { SceneType.NormalBeach, SceneType.Day, SceneType.Swamp };
            if (round == 2) return new List<SceneType> { SceneType.NightWinter, SceneType.Night };
            return new List<SceneType> { SceneType.Desert, SceneType.ShootingDay };
        }

        private static ZombieType GetSceneBoss(SceneType scene)
        {
            return scene switch
            {
                SceneType.Night => (ZombieType)44,
                SceneType.NormalBeach => (ZombieType)260,
                SceneType.ShootingDay => (ZombieType)46,
                SceneType.NightWinter => (ZombieType)228,
                SceneType.Desert => (ZombieType)261,
                SceneType.Swamp => (ZombieType)339,
                _ => (ZombieType)231,
            };
        }

        private void SetRoundScene(int round, SceneType scene)
        {
            if (round == 1) scene1 = scene;
            else if (round == 2) scene2 = scene;
            else scene3 = scene;
        }

        private static string GetRouteName(RandomZombieType route)
        {
            return route switch
            {
                RandomZombieType.Machine => "机械",
                RandomZombieType.Animal => "动物",
                RandomZombieType.Pea => "豌豆",
                RandomZombieType.Snow => "雪原",
                RandomZombieType.Air => "空军",
                _ => "默认",
            };
        }

        private static string GetZombieNames(IEnumerable<ZombieType> pool)
        {
            if (pool == null) return string.Empty;
            return string.Join("、", pool.Distinct().Select(z => Lawnf.GetName(z)));
        }

        private string GetRouteZombieNames(RandomZombieType route)
        {
            int waveToAdd = endless ? 4 : 5;
            if (Lawnf.TravelDebuff(TravelDebuff.Shooting_步步紧逼)) waveToAdd--;
            var all = new List<ZombieType>();
            int maxW = board != null ? board.theMaxWave : 20;
            for (int w = 1; w <= maxW; w++)
            {
                all.AddRange(GetZombiePool(w, route, waveToAdd));
                if (w % 10 == 0 && leaders != null && leaders.Count > 0)
                    all.Add(leaders[0]);
            }
            return GetZombieNames(all);
        }

        private async void ShowRoundChoices(int round, Action onComplete)
        {
            var menu = OpenRoundChoice();
            if (menu == null)
            {
                onComplete?.Invoke();
                return;
            }
            menu.RegisterOption("随机", "确认后随机选择本轮的出怪路线", () =>
            {
                randomType = InitialRoutes[UnityEngine.Random.Range(0, InitialRoutes.Length)];
            }, zombieType: (ZombieType)105);

            if (round == 2 || round == 3)
            {
                RandomZombieType current = randomType;
                ZombieType zt = showTypes.TryGetValue(current, out var mapped) ? mapped : (ZombieType)0;
                menu.RegisterOption("保持当前出怪", $"继续使用{GetRouteName(current)}路线", () =>
                {
                    randomType = current;
                }, zombieType: zt);
            }

            foreach (var route in InitialRoutes)
            {
                RandomZombieType picked = route;
                ZombieType zt = showTypes.TryGetValue(picked, out var mapped) ? mapped : (ZombieType)0;
                menu.RegisterOption($"{GetRouteName(picked)}路线", "选择这条路线", () =>
                {
                    randomType = picked;
                }, zombieType: zt);
            }

            menu.RegisterWindow(Mathf.Min(menu.OptionCount, 5));
            menu.SetRefreshable(false, 0, enableTurnPage: true);
            menu.actionOnExit += () => ShowRoundBossChoices(round, onComplete);
            InGameText.Instance?.ShowText($"请选择第{round}轮回的出怪路线", 5f, 400f);
            await UniTask.Yield();
            if (menu != null) menu.transform.SetAsLastSibling();
        }

        private void ShowRoundBossChoices(int round, Action onComplete)
        {
            var menu = OpenRoundChoice();
            if (menu == null)
            {
                onComplete?.Invoke();
                return;
            }
            var scenes = GetRoundScenes(round);
            menu.RegisterOption("随机", "确认后随机选择本轮的Boss", () =>
            {
                if (scenes.Count > 0)
                    SetRoundScene(round, scenes[UnityEngine.Random.Range(0, scenes.Count)]);
            }, zombieType: (ZombieType)105);

            foreach (var scene in scenes)
            {
                SceneType picked = scene;
                ZombieType bossType = GetSceneBoss(picked);
                var pool = bossSpawnRule.TryGetValue(bossType, out var list)
                    ? new List<ZombieType>(list)
                    : new List<ZombieType>();
                if (bossType == (ZombieType)46 && leaders != null)
                    pool.AddRange(leaders);
                string title = Lawnf.GetName(bossType);
                string desc = "boss刷怪池：" + GetZombieNames(pool);
                menu.RegisterOption(title, desc, () => SetRoundScene(round, picked),
                    zombieType: bossType == (ZombieType)46 ? (ZombieType)0 : bossType);
            }

            menu.RegisterWindow(menu.OptionCount);
            menu.SetRefreshable(false, 0, enableTurnPage: true);
            menu.actionOnExit += onComplete;
            InGameText.Instance?.ShowText($"请选择第{round}轮回的Boss", 5f, 400f);
        }

        private void UpdateStartingRouteShield()
        {
            float target = randomType == RandomZombieType.Pea ? 15000f : 0f;
            shieldHealth += target - startingRouteShield;
            startingRouteShield = target;
        }

        private void RefreshRoundSpawns()
        {
            if (board == null || FruitNinjaMode) return;
            InitZombieList.InitZombie(GameAPP.theBoardType, GameAPP.theBoardLevel);
        }

        private void CompleteRound(int completedRound)
        {
            if (endless && board != null)
                AwardEndlessRound(completedRound, board.theWave);
            if (completedRound < 3 && CanChooseRoundSettings)
            {
                ProgressEnd();
                ShowRoundChoices(completedRound + 1, () => StartNextRound(true));
            }
            else
            {
                StartNextRound(false);
            }
        }

        private void StartNextRound(bool selectedSettings)
        {
            if (board == null) return;
            // Reset wave before clearing remaining zombies, which can check board victory on death.
            board.theWave = 1;
            board.holdOnTime = 0f;
            board.newZombieWaveCountDown = 0.5f;
            stage++;
            if (fruitNinja != null) fruitNinja.OnEvolutionRoundChanging();
            foreach (Zombie zombie in Lawnf.GetAllZombies(board))
            {
                if (zombie != null && zombie.theStatus != 1)
                    zombie.Die(1);
            }
            GoNewScene(selectedSettings);
            UpdateRoundData();
            RefreshRoundSpawns();
            if (fruitNinja != null) fruitNinja.OnEvolutionSceneChanged();
            ProgressEnd();
        }

        public IReadOnlyList<ShootingRecord> DuoRecords
        {
            get
            {
                try { return RecordArchive.Records; }
                catch (Exception ex)
                {
                    Debug.LogWarning("[ShootingManager] Failed to load duo records: " + ex.Message);
                    return Array.Empty<ShootingRecord>();
                }
            }
        }

        private ShootingRecordArchive RecordArchive
        {
            get
            {
                if (recordArchive == null)
                    recordArchive = new ShootingRecordArchive(
                        rewardSavePath ?? EvolutionSaveProfiles.Current.LegacySaves().DirectoryPath,
                        rewardPlayerName ?? GameAPP.playerName);
                return recordArchive;
            }
        }

        public bool DeleteDuoRecord(ShootingRecord record)
        {
            try { return RecordArchive.Delete(record); }
            catch (Exception ex)
            {
                Debug.LogWarning("[ShootingManager] Failed to delete duo record: " + ex.Message);
                return false;
            }
        }

        private int RecordWave => board != null ? ShootingGodCoinRewards.GetProgressWaves(stage, board.theWave) : 1;
        private int NextRecordOrder => CurrentRecord != null
            ? 1 + (CurrentRecord.buffs?.Count ?? 0) + (CurrentRecord.recordUpgrades?.Count ?? 0)
            : 1;

        public bool SelectDuoRecord(ShootingRecord record)
        {
            if (!IsDuoMode || duoMain != null || (CurrentPlants != null && CurrentPlants.Count > 0))
                return false;
            if (record != null)
            {
                if (!DuoRecords.Contains(record) || !AllPlants.Contains(record.basicPlant))
                    return false;
            }
            DuoPartnerRecord = record;
            return true;
        }

        public bool IsDuoPartner(Plant plant)
        {
            if (plant == null) return false;
            if (duoMain != null && duoMain.plant == plant) return true;
            return duoSupport != null && duoSupport.plant == plant;
        }

        private bool TryGetDuoBuffTarget(PlantType type, out Plant plant)
        {
            plant = duoBuffTarget;
            return plant != null && plant.theStatus != 1 && (PlantType)plant.thePlantType == type;
        }

        private void StartDuoPartner()
        {
            if (DuoPartnerRecord == null || duoMain != null || board == null) return;
            duoStartTime = board.time;
            duoMain = new DuoUnit { type = DuoPartnerRecord.basicPlant };
            ReadDuoMoves(0f);
            SpawnDuoUnit(duoMain);
            UpdateDuoPartner();
        }

        private void UpdateDuoPartner()
        {
            if (duoMain == null || board == null || board.droppedAwardOrOver || GameAPP.theGameStatus != 0)
                return;
            float elapsed = board.time - duoStartTime;
            ReadDuoMoves(elapsed);
            ApplyDuoGrowth(RecordWave);
            UpdateDuoRevival(duoMain, elapsed);
            if (duoSupport != null)
                UpdateDuoRevival(duoSupport, elapsed);
        }

        private void ReadDuoMoves(float elapsed)
        {
            var moves = DuoPartnerRecord?.movings;
            if (moves == null || board == null || duoMain == null) return;
            while (duoMoveIndex < moves.Count && moves[duoMoveIndex].time <= elapsed)
            {
                var move = moves[duoMoveIndex++];
                if (move.theColumn < 0 || move.theColumn >= board.columnNum || move.theRow < 0 || move.theRow >= board.roadNum)
                    continue;
                duoMain.column = move.theColumn;
                duoMain.row = move.theRow;
                var partner = duoMain.plant;
                if (partner != null && partner.theStatus != 1 && (partner.thePlantColumn != move.theColumn || partner.thePlantRow != move.theRow))
                    CreatePlant.Instance?.SetPlant(move.theColumn, move.theRow, partner.thePlantType, partner.gameObject,
                        isFreeSet: true);
            }
        }

        private void ApplyDuoGrowth(int wave)
        {
            if (DuoPartnerRecord == null) return;
            var buffs = DuoPartnerRecord.buffs;
            var upgrades = DuoPartnerRecord.recordUpgrades;
            while (true)
            {
                RecordBuff nextBuff = buffs != null && duoBuffIndex < buffs.Count ? buffs[duoBuffIndex] : null;
                RecordUpgrade nextUpgrade = upgrades != null && duoUpgradeIndex < upgrades.Count ? upgrades[duoUpgradeIndex] : null;
                bool canBuff = nextBuff != null && nextBuff.wave <= wave;
                bool canUpgrade = nextUpgrade != null && nextUpgrade.wave <= wave;
                if (!canBuff && !canUpgrade) break;
                if (canBuff && (!canUpgrade || BuffComesFirst(nextBuff, nextUpgrade)))
                {
                    duoBuffIndex++;
                    GrantDuoBuff(nextBuff);
                }
                else
                {
                    duoUpgradeIndex++;
                    EvolveDuoPartner(nextUpgrade);
                }
            }
        }

        private bool BuffComesFirst(RecordBuff buff, RecordUpgrade upgrade)
        {
            if (buff == null || upgrade == null) return false;
            if (buff.wave != upgrade.wave) return buff.wave < upgrade.wave;
            if (buff.order > 0 && upgrade.order > 0) return buff.order < upgrade.order;
            return FindDuoBuff(buff.name) != null;
        }

        private List<BaseBuff> GetDuoFormOptions()
        {
            if (duoFormOptions == null)
            {
                var prevState = UnityEngine.Random.state;
                int prevNoDiamond = noDiamondCount;
                try
                {
                    duoFormOptions = duoMain != null && Config.configs.TryGetValue(duoMain.type, out var cfg) && cfg?.Buffs != null
                        ? new List<BaseBuff>(cfg.Buffs)
                        : new List<BaseBuff>();
                }
                finally
                {
                    UnityEngine.Random.state = prevState;
                    noDiamondCount = prevNoDiamond;
                }
            }
            return duoFormOptions;
        }

        private BaseBuff FindDuoBuff(string name)
        {
            return GetDuoFormOptions().Find(b => b != null && b.Title == name);
        }

        private void GrantDuoBuff(RecordBuff entry)
        {
            if (entry == null || duoMain == null) return;
            BaseBuff buff = FindDuoBuff(entry.name);
            if (buff == null) return;
            if (buff is GeneralBuff gb)
            {
                gb.ForceSetQuality(entry.quality);
                if (entry.amount > 0f && !float.IsInfinity(entry.amount))
                {
                    if (buff is DamageBuff)
                    {
                        TravelMgr.Instance?.data?.AddDamage(duoMain.type, entry.amount);
                        if (duoMain.plant != null && duoMain.plant.theStatus != 1)
                            duoMain.plant.ModifyDamage(PlantDamageAdder.Shooting, entry.amount, true);
                    }
                    else if (buff is SpeedBuff)
                    {
                        TravelMgr.Instance?.data?.AddSpeed(duoMain.type, entry.amount);
                        if (duoMain.plant != null && duoMain.plant.theStatus != 1)
                            duoMain.plant.AddSpeed(entry.amount);
                    }
                    return;
                }
            }
            if (!buff.Passive)
                duoMain.restoreBuffs.Add(buff);
            if (!buff.Passive && (duoMain.plant == null || duoMain.plant.theStatus == 1))
                return;
            ApplyDuoEffect(buff, duoMain.plant);
        }

        private void ApplyDuoEffect(BaseBuff buff, Plant target)
        {
            if (buff == null) return;
            applyingDuoBuff = true;
            duoBuffTarget = target;
            try
            {
                buff.OnGet();
            }
            finally
            {
                duoBuffTarget = null;
                applyingDuoBuff = false;
            }
        }

        private void EvolveDuoPartner(RecordUpgrade upgrade)
        {
            if (upgrade == null || duoMain == null || upgrade.sorceType != duoMain.type) return;
            if (GetDuoFormOptions().Find(b => b is UpgradeBuff && b.ShowType == upgrade.targetType) == null) return;
            bool respawn = duoMain.plant != null && duoMain.plant.theStatus != 1;
            if (respawn)
            {
                duoMain.column = duoMain.plant.thePlantColumn;
                duoMain.row = duoMain.plant.thePlantRow;
                duoMain.plant.Die();
            }
            duoMain.type = upgrade.targetType;
            duoMain.plant = null;
            duoMain.restoreBuffs.Clear();
            duoFormOptions = null;
            if (respawn) SpawnDuoUnit(duoMain);
        }

        private bool TryAddDuoCompanion(PlantType type)
        {
            if (!applyingDuoBuff) return false;
            if (duoSupport == null)
            {
                duoSupport = new DuoUnit { type = type };
                SpawnDuoUnit(duoSupport);
            }
            return true;
        }

        private void UpdateDuoRevival(DuoUnit unit, float elapsed)
        {
            if (unit == null) return;
            if (unit.plant != null && unit.plant.theStatus != 1) return;
            if (unit.reviveAt < 0f)
            {
                float delay = reviveTimer * (Lawnf.TravelDebuff(TravelDebuff.Shooting_神魂不稳) ? 1.5f : 1f);
                unit.reviveAt = elapsed + Mathf.Max(1f, delay) / 1000f;
            }
            if (elapsed < unit.reviveAt) return;
            SpawnDuoUnit(unit);
            if (unit.plant != null && Lawnf.TravelDebuff(TravelDebuff.Shooting_冷冻冬眠))
                unit.plant.TryBeDisable(3f, true);
        }

        private void SpawnDuoUnit(DuoUnit unit)
        {
            if (unit == null || CreatePlant.Instance == null) return;
            unit.reviveAt = -1f;
            var go = CreatePlant.Instance.SetPlant(unit.column, unit.row, (int)unit.type, isFreeSet: true);
            Plant spawned = go != null ? go.GetComponent<Plant>() : null;
            unit.plant = spawned;
            if (spawned == null) return;
            foreach (var b in unit.restoreBuffs)
                ApplyDuoEffect(b, spawned);
            if (spawned.GetComponent<DuoPlantOpacity>() == null)
                spawned.gameObject.AddComponent<DuoPlantOpacity>();
            spawned.GetComponentInChildren<HealthSlider>(true)?.RegisterText(new Color(0f, 1f, 1f, 1f), () => "协战");
        }

        private void BeginRecord(PlayerUnit unit)
        {
            if (DuoPartnerRecord != null || CurrentRecord != null || unit.plant == null || board == null) return;
            recordedUnit = unit;
            recordStartTime = board.time;
            CurrentRecord = new ShootingRecord
            {
                basicPlant = unit.type,
                movings = new List<RecordMoving>(),
                buffs = new List<RecordBuff>(),
                recordUpgrades = new List<RecordUpgrade>(),
            };
            SampleRecord();
        }

        private void RecordEvolution(PlayerUnit unit, PlantType from)
        {
            if (CurrentRecord == null || recordFinished || !ReferenceEquals(unit, recordedUnit)) return;
            CurrentRecord.recordUpgrades.Add(new RecordUpgrade
            {
                wave = RecordWave,
                order = NextRecordOrder,
                sorceType = from,
                targetType = unit.type,
            });
            SampleRecord();
        }

        private void RecordSelectedBuff(BaseBuff buff, string title, Quality quality)
        {
            if (buff == null || CurrentRecord == null || recordFinished || buff.ShowType != recordedUnit.type) return;
            if (buff is UpgradeBuff || buff is StarUpBuff || buff is CurseBuff) return;
            CurrentRecord.buffs.Add(new RecordBuff
            {
                wave = RecordWave,
                order = NextRecordOrder,
                name = title,
                quality = quality,
                amount = buff is GeneralBuff gb ? gb.GrantedAmount : 0f,
            });
        }

        public void RecordPlantMove(Plant plant)
        {
            if (recordedUnit != null && ReferenceEquals(plant, recordedUnit.plant)) SampleRecord();
        }

        private void SampleRecord()
        {
            if (CurrentRecord == null || recordFinished || board == null) return;
            CurrentRecord.recordDuring = board.time - recordStartTime;
            Plant recordedPlant = recordedUnit.plant;
            if (recordedPlant == null || recordedPlant.theStatus == 1) return;
            var moves = CurrentRecord.movings;
            int col = recordedPlant.thePlantColumn;
            int row = recordedPlant.thePlantRow;
            if (moves.Count > 0 && moves[moves.Count - 1].theColumn == col && moves[moves.Count - 1].theRow == row)
                return;
            moves.Add(new RecordMoving
            {
                time = CurrentRecord.recordDuring,
                theColumn = col,
                theRow = row,
            });
        }

        private void FinishRecord()
        {
            if (CurrentRecord == null || recordSaved) return;
            SampleRecord();
            recordFinished = true;
            try
            {
                recordSaved = RecordArchive.Add(CurrentRecord);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ShootingManager] Failed to save shooting record: " + ex.Message);
            }
        }

        private static Dictionary<ZombieType, List<ZombieType>> BuildBossSpawnRule()
        {
            return new Dictionary<ZombieType, List<ZombieType>>
            {
                { (ZombieType)231, new List<ZombieType> { (ZombieType)304, (ZombieType)256, (ZombieType)305, (ZombieType)251, (ZombieType)257, (ZombieType)338, (ZombieType)253, (ZombieType)255, (ZombieType)306 } },
                { (ZombieType)260, new List<ZombieType> { (ZombieType)303, (ZombieType)304, (ZombieType)256, (ZombieType)305, (ZombieType)127, (ZombieType)257, (ZombieType)323, (ZombieType)233, (ZombieType)241 } },
                { (ZombieType)339, new List<ZombieType> { (ZombieType)305, (ZombieType)335, (ZombieType)317, (ZombieType)323, (ZombieType)127, (ZombieType)43, (ZombieType)241, (ZombieType)233, (ZombieType)309, (ZombieType)320 } },
                { (ZombieType)44, new List<ZombieType> { (ZombieType)233, (ZombieType)241, (ZombieType)320, (ZombieType)305, (ZombieType)323, (ZombieType)127, (ZombieType)252, (ZombieType)257, (ZombieType)338, (ZombieType)326 } },
                { (ZombieType)228, new List<ZombieType> { (ZombieType)49, (ZombieType)50, (ZombieType)238, (ZombieType)62, (ZombieType)305, (ZombieType)323, (ZombieType)233, (ZombieType)241, (ZombieType)257, (ZombieType)326 } },
                { (ZombieType)46, new List<ZombieType> { (ZombieType)233, (ZombieType)241, (ZombieType)320, (ZombieType)305, (ZombieType)323, (ZombieType)127, (ZombieType)252, (ZombieType)257, (ZombieType)338, (ZombieType)326 } },
                { (ZombieType)261, new List<ZombieType> { (ZombieType)338, (ZombieType)323, (ZombieType)326, (ZombieType)305, (ZombieType)233, (ZombieType)241, (ZombieType)320, (ZombieType)302, (ZombieType)301, (ZombieType)300 } },
            };
        }
    }

    internal sealed class ShootingTrackHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerExitHandler, ICancelHandler
    {
        private int? contact;

        internal bool IsHeld
        {
            get
            {
                if (!contact.HasValue) return false;
                if (!M16WorldPointer.CanPlay || TouchSkillRouter.ModalOpen
                    || !M16WorldPointer.TryRead(contact.Value, out var screen, out var phase)
                    || phase == TouchPhase.Ended || phase == TouchPhase.Canceled
                    || Camera.main == null || !Camera.main.pixelRect.Contains(screen))
                    Cancel();
                return contact.HasValue;
            }
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (!contact.HasValue && data.button == PointerEventData.InputButton.Left
                && M16WorldPointer.CanPlay && !TouchSkillRouter.ModalOpen && UIModalInput.CanReceive(this))
                contact = data.pointerId;
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (contact == data.pointerId) Cancel();
        }

        public void OnPointerExit(PointerEventData data) => OnPointerUp(data);
        public void OnCancel(BaseEventData data) => Cancel();
        internal void Cancel() => contact = null;

        private void OnEnable() => UIModalInput.WorldInputBlocked += Cancel;

        private void OnDisable()
        {
            UIModalInput.WorldInputBlocked -= Cancel;
            Cancel();
        }
    }
}
