using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameLevel.Scene
{
    public static class SceneManager
    {
        private const string PrefabRoot = "background/prefab/";
        private const float DefaultColumnWidth = 1.35f;
        private const float DefaultRowHeight = 1.67f;
        private static readonly SceneType[] AllTypes = (SceneType[])Enum.GetValues(typeof(SceneType));

        public static readonly Dictionary<SceneType, GameScene> scenes = CreateScenes();

        private static Dictionary<SceneType, GameScene> CreateScenes()
        {
            var catalog = AllTypes.ToDictionary(type => type, type => (GameScene)new BackgroundScene(type));
            catalog[SceneType.ClassicTowerLawn] = new ClassicTowerLawn();
            catalog[SceneType.ClassicTowerLawn2] = new ClassicTowerLawn2();
            catalog[SceneType.NightWinter] = new NightWinter();
            return catalog;
        }

        public static bool TryGetScene(SceneType sceneType, out GameScene scene) => scenes.TryGetValue(sceneType, out scene);

        public static string GetBackgroundPath(SceneType type)
        {
            if (!scenes.ContainsKey(type)) return null;
            switch (type)
            {
                case SceneType.NightRoof: return PrefabRoot + "Travel_roof_night";
                case SceneType.AutoChess: return PrefabRoot + "Chess";
                default: return PrefabRoot + type;
            }
        }

        public static bool TryCreateBoard(SceneType type, out Board board, out string error)
        {
            board = null;
            string path = GetBackgroundPath(type);
            var asset = path == null ? null : Resources.Load<GameObject>(path);
            if (asset == null)
            {
                error = $"场景 {(int)type} 的背景资源不可用。";
                return false;
            }

            var previousBoard = Board.Instance;
            var previousObject = GameAPP.board;
            GameObject stage = new GameObject("Scene loading");
            stage.SetActive(false);
            GameObject background = null;
            try
            {
                background = Object.Instantiate(asset, stage.transform, false);
                background.name = asset.name;
                if (!TryGetScene(type, out var scene)) throw new InvalidOperationException($"Undefined scene {type}.");
                if (!background.TryGetComponent<Board>(out board))
                    board = background.AddComponent<Board>();
                scene.SceneSetting(board);
                PrepareFloorOrder(background.transform, board.SceneLayout);
                Board.Instance = board;
                GameAPP.board = background;
                background.SetActive(true);
                background.transform.SetParent(null, true);
                if (type == SceneType.BilliardBallDay || type == SceneType.BilliardBallMidDay)
                {
                    var rod = background.GetComponentInChildren<BilliardRod>(true);
                    if (rod != null && rod.line != null) rod.line.sortingLayerName = "up";
                }
                if (type == SceneType.LavaBeach) PlaceBeachLava(board);
                BindWeather(board);
                var camera = Camera.main;
                if (camera != null)
                    BoardViewportController.Attach(board, camera, board.SceneLayout.HorizontalPan);
                if (previousObject != null && previousObject != background)
                {
                    previousObject.SetActive(false);
                    DisposeObject(previousObject);
                }
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                if (background != null) DisposeObject(background);
                Board.Instance = previousBoard;
                GameAPP.board = previousObject;
                board = null;
                error = $"背景 {path} 装载失败：{ex.Message}";
                return false;
            }
            finally
            {
                DisposeObject(stage);
            }
        }

        public static BoardSceneLayout CreateLayout(SceneType type, GameObject background)
        {
            if (background == null) throw new ArgumentNullException(nameof(background));
            if (!scenes.ContainsKey(type)) throw new ArgumentOutOfRangeException(nameof(type));

            var floors = background.GetComponentsInChildren<FloorMgr>(true);
            bool midMap = type == SceneType.MidMap || type == SceneType.BilliardBallMidDay;
            int rows = midMap ? 8 : Mathf.Clamp(floors.Length == 0 ? 5 : floors.Max(floor => floor.theFloorRow) + 1, 1, 32);
            float width = DefaultColumnWidth;
            float height = rows == 6 ? 1.45f : DefaultRowHeight;
            var corners = background.GetComponentsInChildren<Corner>(true).Where(corner => corner.HasLayoutCell).ToArray();
            bool broad = type == SceneType.LongMap || type == SceneType.LongMap_rhy
                || type == SceneType.SuperDay || type == SceneType.SuperPool
                || type == SceneType.ClassicTowerLawn || type == SceneType.ClassicTowerLawn2;
            int columns = midMap ? 17 : broad ? 24 : rows > 6 ? 12 : 10;
            if (!midMap)
            {
                if (corners.Length > 0)
                    columns = Mathf.Max(columns, corners.Max(corner => corner.LayoutColumn) + 1);
                foreach (var block in background.GetComponentsInChildren<FogBlock>(true))
                    columns = Mathf.Max(columns, block.fogColumn + 1);
            }

            Vector3 origin = background.transform.position;
            float firstX = midMap ? -4.8f : origin.x + 5.2f;
            float firstY = midMap ? 2.3f : origin.y - (rows > 6 ? 2.2f : 2.7f);
            if (!midMap && corners.Length > 0)
            {
                var anchor = corners[0];
                firstX = anchor.transform.position.x - anchor.LayoutColumn * width;
                firstY = anchor.transform.position.y + anchor.LayoutRow * height;
            }

            float[] rowCenters = new float[rows];
            for (int row = 0; row < rows; row++)
                rowCenters[row] = firstY - row * height;

            bool roof = type == SceneType.Roof || type == SceneType.NightRoof || type == SceneType.Travel_roof
                || type == SceneType.Travel_roof_dusk || type == SceneType.Travel_roof_night
                || type == SceneType.Roof_Pool || type == SceneType.RoofPool_dusk || type == SceneType.RoofPool_night;
            bool night = type == SceneType.Night || type == SceneType.Night_6 || type == SceneType.NightPool
                || type == SceneType.NightRoof || type == SceneType.Travel_roof_night
                || type == SceneType.NightSnow || type == SceneType.NightWinter
                || type == SceneType.RoofPool_night || type == SceneType.SnowPool_night;
            bool snow = type == SceneType.Snow || type == SceneType.Snow_6 || type == SceneType.NightSnow
                || type == SceneType.NightWinter || type == SceneType.SnowPool || type == SceneType.SnowPool_night;
            bool fog = type == SceneType.NightPool || background.GetComponentInChildren<FogMgr>(true) != null;
            bool pan = !midMap && (broad || type == SceneType.BigPool || rows > 6);

            float roofPivot = firstX;
            float slope = 0f;
            foreach (var floor in floors)
            {
                var incline = floor.transform.Find("floor_roof");
                if (!roof || incline == null) continue;
                Vector3 right = incline.right;
                if (Mathf.Abs(right.x) < 0.01f) continue;
                slope = right.y / right.x;
                roofPivot = incline.position.x;
                break;
            }

            var terrain = new BoxType[columns, rows];
            for (int col = 0; col < columns; col++)
                for (int row = 0; row < rows; row++)
                    terrain[col, row] = ResolveTile(type, row, rows, roof);
            foreach (var river in background.GetComponentsInChildren<RiverWater>(true))
                for (int col = 0; col < columns; col++)
                    for (int row = 0; row < rows; row++)
                        if (river.ContainsCell(col, row)) terrain[col, row] = BoxType.River;

            return new BoardSceneLayout(type, terrain, rowCenters, firstX, width, height,
                roofPivot, slope, roof, night, fog, snow, pan);
        }

        private static BoxType ResolveTile(SceneType type, int row, int rows, bool roof)
        {
            bool central = row == (rows - 1) / 2 || row == rows / 2;
            switch (type)
            {
                case SceneType.BigPool:
                    if (row > 0 && row < rows - 1) return BoxType.Water;
                    break;
                case SceneType.ReversalPool:
                    if (!central) return BoxType.Water;
                    break;
                case SceneType.ClassicTowerLawn2:
                case SceneType.SuperPool:
                    if (row >= rows / 3 && row < rows * 2 / 3) return BoxType.Water;
                    break;
                case SceneType.NightPool:
                case SceneType.Pool:
                case SceneType.Roof_Pool:
                case SceneType.RoofPool_dusk:
                case SceneType.RoofPool_night:
                case SceneType.SnowPool:
                case SceneType.SnowPool_night:
                    if (central) return BoxType.Water;
                    break;
                case SceneType.LavaPool:
                    return central ? BoxType.Water : BoxType.Roof;
            }
            return roof ? BoxType.Roof : BoxType.Grass;
        }

        private static void PlaceBeachLava(Board board)
        {
            var cells = new List<Vector2Int>();
            for (int c = 0; c < board.columnNum; c++)
                for (int r = 0; r < board.roadNum; r++)
                    cells.Add(new Vector2Int(c, r));

            for (int i = 0; i < 10 && cells.Count > 0; i++)
            {
                int index = UnityEngine.Random.Range(0, cells.Count);
                var cell = cells[index];
                cells.RemoveAt(index);
                var tile = GridItem.SetGridItem(cell.x, cell.y, (GridItemType)25);
                if (tile != null)
                    tile.transform.position = board.SceneLayout.CellToWorld(cell.x, cell.y) + Vector2.up * 0.5f;
            }
        }

        private static void PrepareFloorOrder(Transform board, BoardSceneLayout layout)
        {
            var existing = board.GetComponentsInChildren<FloorMgr>(true);
            var byRow = new FloorMgr[layout.Rows];
            foreach (var floor in existing)
                if (floor.theFloorRow >= 0 && floor.theFloorRow < byRow.Length && byRow[floor.theFloorRow] == null)
                    byRow[floor.theFloorRow] = floor;
            // Older impact particles resolve row planes by child index starting at two.
            if (board.childCount - byRow.Count(floor => floor != null && floor.transform.parent == board) < 2)
            {
                var anchor = new GameObject("Scene anchor").transform;
                anchor.SetParent(board, false);
                anchor.SetAsFirstSibling();
            }
            if (board.childCount - byRow.Count(floor => floor != null && floor.transform.parent == board) < 2)
            {
                var anchor = new GameObject("Scene visuals").transform;
                anchor.SetParent(board, false);
                anchor.SetAsFirstSibling();
            }
            for (int row = 0; row < layout.Rows; row++)
            {
                var floor = byRow[row];
                if (floor == null)
                {
                    floor = new GameObject("floor" + row).AddComponent<FloorMgr>();
                    floor.theFloorRow = row;
                    byRow[row] = floor;
                    floor.transform.SetParent(board, false);
                }
                else if (floor.transform.parent != board)
                    floor.transform.SetParent(board, true);
                floor.transform.SetAsLastSibling();
            }
            for (int row = 0; row < layout.Rows; row++)
            {
                var floor = byRow[row];
                floor.Configure(layout);
                floor.transform.SetSiblingIndex(row + 2);
            }
        }

        private static void BindWeather(Board board)
        {
            var layout = board.SceneLayout;
            var fog = board.GetComponentInChildren<FogMgr>(true);
            if (fog != null) fog.Bind(board);
            EvolutionModeDirector.SetFogEnabled(layout.HasFog);
            EvolutionModeDirector.SetSnowEnvironmentActive(layout.HasSnow);
            var snow = board.GetComponentInChildren<SnowMap>(true);
            if (snow != null) snow.Bind(board);
            foreach (var daylight in board.GetComponentsInChildren<Solar>(true))
                daylight.gameObject.SetActive(!layout.IsNight);
            foreach (var moon in board.GetComponentsInChildren<Lunar>(true))
                moon.gameObject.SetActive(layout.IsNight);
        }

        private static void DisposeObject(GameObject instance)
        {
            if (Application.isPlaying) Object.Destroy(instance);
            else Object.DestroyImmediate(instance);
        }

        private sealed class BackgroundScene : GameScene
        {
            private readonly SceneType type;
            public BackgroundScene(SceneType type) => this.type = type;
            public override string Name => type.ToString();
            public override SceneType SceneType => type;
            public override ZombieType SceneLeader => (ZombieType)0;
            public override MusicType MusicType
            {
                get
                {
                    switch (type)
                    {
                        case SceneType.Night: case SceneType.Night_6: return MusicType.Night;
                        case SceneType.NightPool: return MusicType.Fog;
                        case SceneType.Pool: case SceneType.BigPool: case SceneType.SuperPool: return MusicType.Pool;
                        case SceneType.Roof: case SceneType.NightRoof: case SceneType.Travel_roof:
                        case SceneType.Travel_roof_dusk: case SceneType.Travel_roof_night: return MusicType.Roof;
                        case SceneType.Roof_Pool: case SceneType.RoofPool_night:
                        case SceneType.RoofPool_dusk: return MusicType.RoofPool;
                        case SceneType.Snow: case SceneType.Snow_6: case SceneType.SnowPool: return MusicType.Snow;
                        case SceneType.NightWinter: case SceneType.NightSnow: case SceneType.SnowPool_night: return MusicType.NightSnow;
                        case SceneType.IZDay: return MusicType.IZ;
                        default: return MusicType.Day;
                    }
                }
            }
            public override void SceneSetting(Board board)
            {
                board.ApplySceneLayout(CreateLayout(type, board.gameObject));
                if (type != SceneType.LavaPool) return;
                board.theSun = 300;
                board.boardTag.disableMower = true;
                foreach (var grid in board.EnsureGridSystem().viewable)
                    grid.lavaWater = grid.boxType == BoxType.Water;
                if (!board.TryGetComponent<LavaPoolEnvironment>(out _))
                    board.gameObject.AddComponent<LavaPoolEnvironment>();
            }
        }
    }

    internal sealed class LavaPoolEnvironment : MonoBehaviour
    {
        private const float EruptionInterval = 60f;
        private Board board;
        private float damageTimer;
        private float eruptionTimer = EruptionInterval;
        private Coroutine eruption;

        private void Awake() => board = GetComponent<Board>();
        private void OnEnable() => EventManager.AddListener(GameEvent.OnIceShroom, CancelEruption, this);
        private void OnDisable()
        {
            EventManager.RemoveListener(GameEvent.OnIceShroom, CancelEruption);
            CancelEruption();
        }

        private void CancelEruption()
        {
            if (eruption == null) return;
            StopCoroutine(eruption);
            eruption = null;
            eruptionTimer = EruptionInterval;
        }

        private bool ActiveLawn => board != null && board == Board.Instance && !board.over
            && board.SceneLayout?.Type == SceneType.LavaPool;

        private void Update()
        {
            if (!ActiveLawn || GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame || Time.deltaTime <= 0f) return;
            damageTimer -= Time.deltaTime;
            if (damageTimer <= 0f)
            {
                damageTimer += 1f;
                foreach (var plant in Lawnf.GetAllPlants(board))
                    if (board.gridSystem.GetGrid(plant.thePlantColumn, plant.thePlantRow)?.lavaWater == true)
                        DamagePlant(plant, 30);
                foreach (var zombie in Lawnf.GetAllZombies(board))
                    if (board.gridSystem.GetGrid(0, zombie.theZombieRow)?.lavaWater == true)
                        DamageZombie(zombie, 30);
            }
            eruptionTimer -= Time.deltaTime;
            if (eruptionTimer > 0f || eruption != null) return;
            eruptionTimer = EruptionInterval;
            var cells = board.gridSystem.viewable.Where(grid => grid.lavaWater).ToList();
            if (cells.Count != 0)
                eruption = StartCoroutine(Erupt(cells[UnityEngine.Random.Range(0, cells.Count)]));
        }

        private IEnumerator Erupt(BoardGrid cell)
        {
            Vector2 position = board.SceneLayout.CellToWorld(cell.theColumn, cell.theRow) + Vector2.up * 0.5f;
            ParticleManager.Instance?.SetParticle(ParticleType.LavaPreExplode, position);
            yield return new WaitForSeconds(9.2f);
            if (ActiveLawn)
            {
                GameAPP.PlaySound(39);
                yield return new WaitForSeconds(0.8f);
                if (ActiveLawn)
                {
                    GameAPP.PlaySound(40);
                    ScreenShake.TriggerShake(0.15f);
                    ParticleManager.Instance?.SetParticle(ParticleType.LavaBigExplosion, position);
                    foreach (var plant in Lawnf.Get3x3Plants(cell.theColumn, cell.theRow))
                        DamagePlant(plant, 1800);
                    var hits = new HashSet<Zombie>();
                    foreach (var hit in Physics2D.OverlapCircleAll(position, 2f, LayerMask.GetMask("Zombie", "Plant")))
                    {
                        var zombie = hit.GetComponentInParent<Zombie>();
                        if (zombie != null && zombie.board == board && hits.Add(zombie)) DamageZombie(zombie, 1800);
                    }
                }
            }
            eruption = null;
        }

        private static void DamagePlant(Plant plant, int damage)
        {
            if (plant == null || plant.isFly || TypeMgr.IsFirePlant((MixData.PlantType)plant.thePlantType)) return;
            plant.TakeDamage(damage);
            plant.FlashOnce();
        }

        private static void DamageZombie(Zombie zombie, int damage)
        {
            if (zombie == null || zombie.theStatus == (int)ZombieStatus.Flying || zombie.theStatus == (int)ZombieStatus.Dying) return;
            zombie.TakeDamage((int)DamageType.NormalAll, damage);
        }
    }
}
