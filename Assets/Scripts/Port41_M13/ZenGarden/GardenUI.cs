using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using RouteConfig = PlantEvolution.PlantEvolutionConfigLoader.RouteConfig;
using StageConfig = PlantEvolution.PlantEvolutionConfigLoader.StageConfig;
using NumberField = GameLevel.EventNodes.EventDataEditorWindow.NumberField;
using AlmanacDataLoader = AlmanacData.AlmanacDataLoader;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using Core.RightMenu;
using RhythmGame;
using RhythmGameEditor;
using ZenGarden;
using OpenBLive.Runtime;
using AutoChess;
using UI;
using ButtonState = MainMenu.ButtonState;
using Product = HoverGardenPanel.Product;
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

namespace ZenGarden
{
    public class GardenUI : BaseMenu
    {
        private GardenPlant draggingPlant;
        private GardenPlant hoveredPlant;
        public static GardenUI Instance;
        private GardenTouchSession session;
        public int currentPage;
        public bool inStore;
        public bool inWorld;
        public GardenBackground background;
        public GardenTool toolOnMouse;
        public GardenPlant plantOnGlove;
        public GardenPlant plantOnWheel;
        public GameObject plantFollowMouse;
        public GameObject plantPreview;
        public List<GardenPlant> gardenPlants = new List<GardenPlant>();
        public List<GardenBox> gardenBoxes = new List<GardenBox>();
        public GardenBox currentBox;
        public GameObject storeButton;
        public GameObject exitStoreButton;
        public GameObject refreshStoreButton;
        public TextMeshProUGUI currentPageText;
        [Header("金币相关")]
        public TextMeshProUGUI coinText;
        public Transform coinTarget;
        public int coinCount;
        private readonly HashSet<PlantType> StorePlants = new HashSet<PlantType>();

        public static GardenUnifiedData Data => Instance?.session?.ZenProgress ?? GardenData.GetData();

        public GardenUI()
        {
        }
        protected override void Awake()
        {
            base.Awake();
            Instance = this;
            if (Application.isPlaying && Camera.main != null && session == null)
            {
                session = GardenTouchSession.Attach(this, GardenTouchScene.Zen);
                EnterPage(currentPage);
                if (coinText != null && session?.ZenProgress != null) coinText.text = session.ZenProgress.coinCount.ToString();
            }
        }
        public override void BackToMainMenu() => PopMenu();
public void ChangeScene()
        {
            if (background != null)
                background.SwitchToNextSceneAsync().Forget();
        }
                                        public void EnterLastPage()
        {
            if (inStore) ExitStore();
            EnterPage(currentPage - 1);
            GameAPP.PlaySound(19);
            LightPlant();
        }
        public void EnterPage(int page)
        {
            var data = session?.ZenProgress;
            if (data == null) return;
            session.CancelInput();
            currentPage = Mathf.Clamp(page, 0, Mathf.Max(0, data.totalPages - 1));
            if (currentPageText != null) currentPageText.text = $"{currentPage + 1} / {Mathf.Max(1, data.totalPages)}";
            session.SetZenPage(currentPage);
        }
                                        public void EnterStore()
        {
            if (toolOnMouse != null || plantOnGlove != null || plantOnWheel != null) return;
            if (PushPrefab(Resources.Load<GameObject>("ui/prefabs/GardenStoreMenu")) == null) return;
            inStore = true;
            if (storeButton != null) storeButton.SetActive(false);
            if (exitStoreButton != null) exitStoreButton.SetActive(true);
            GameAPP.PlaySound(19);
        }
        private Vector2 ActivePointerScreen()
        {
            if (Input.touchCount == 1) return Input.GetTouch(0).position;
            return Input.mousePosition;
        }

                                private void FixedUpdate()
        {
            if (!isActiveAndEnabled) return;
            if (session != null && session.IsDraggingTool) return;
            GetCurrentBox();
            LightPlant();
        }
        internal void BindWorld(GameObject world)
        {
            if (world == null) return;
            background = world.GetComponentInChildren<GardenBackground>(true);
            GetBoxes(world);
        }

        private void GetBoxes(GameObject obj)
        {
            gardenBoxes.Clear();
            if (obj == null) return;
            obj.GetComponentsInChildren(true, gardenBoxes);
        }
private void GetCurrentBox()
        {
            currentBox = null;
            if (Camera.main == null) return;
            Vector2 world = Camera.main.ScreenToWorldPoint(ActivePointerScreen());
            var hits = Physics2D.RaycastAll(world, Vector2.zero);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider != null && hits[i].collider.TryGetComponent<GardenBox>(out var box))
                {
                    currentBox = box;
                    return;
                }
            }
        }
private List<PlantType> GetStorePlants()
        {
            var result = new List<PlantType>();
            foreach (PlantType pt in Enum.GetValues(typeof(PlantType)))
            {
                if ((int)pt >= 0 && !TypeMgr.IsPot(pt) && Lawnf.IsBasicPlant((int)pt))
                    result.Add(pt);
            }
            if (result.Count == 0)
            {
                result.Add(PlantType.Peashooter);
                result.Add(PlantType.SunFlower);
            }
            return result;
        }
        public void Help() => PushMenuUp("GardenProtectionMenu");
        private void LeftClickWithNothing(Vector2 world)
        {
            var hits = Physics2D.RaycastAll(world, Vector2.zero);
            GardenPlant plant = null;
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null) continue;
                if (col.TryGetComponent<DroppedItem>(out var dropped) && dropped.onClick != null)
                {
                    dropped.OnPointerDown(null);
                    return;
                }
                if (plant == null && col.TryGetComponent<GardenPlant>(out var hitPlant))
                    plant = hitPlant;
            }
            if (plant != null) plant.EnableInfo();
        }
        private void LeftClickWithSomething(Vector2 world)
        {
            var hits = Physics2D.RaycastAll(world, Vector2.zero);
            GardenPlant hitPlant = null;
            GardenBox hitBox = null;
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null) continue;
                if (hitPlant == null) col.TryGetComponent(out hitPlant);
                if (hitBox == null) col.TryGetComponent(out hitBox);
            }
            if (toolOnMouse != null)
            {
                if (hitPlant != null) toolOnMouse.Use(hitPlant, world);
                else toolOnMouse.PutDown();
                return;
            }
            if (plantOnGlove != null)
            {
                if (hitPlant != null && hitPlant != plantOnGlove && hitPlant.data != null && plantOnGlove.data != null)
                    TryMixPlant(plantOnGlove, hitPlant, hitPlant.data.thePlantColumn, hitPlant.data.thePlantRow);
                else if (hitBox != null)
                    MovePlant(plantOnGlove, hitBox);
                else
                    RightClick();
                return;
            }
            if (plantOnWheel != null)
            {
                if (hitBox != null && hitPlant == null) MovePlant(plantOnWheel, hitBox);
                else RightClick();
            }
        }
private void LightPlant()
        {
            if (Camera.main == null) return;
            Vector2 world = Camera.main.ScreenToWorldPoint(ActivePointerScreen());
            var hits = Physics2D.RaycastAll(world, Vector2.zero);
            GardenPlant found = null;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider != null && hits[i].collider.TryGetComponent<GardenPlant>(out found)) break;
            }
            if (hoveredPlant != null && hoveredPlant != found)
                hoveredPlant.SetBrightness(1f);
            hoveredPlant = found;
            if (hoveredPlant != null)
                hoveredPlant.SetBrightness(1.35f);
        }
private void MouseToolUpdate()
        {
            if (Camera.main == null) return;
            if (plantFollowMouse != null)
            {
                Vector3 wp = Camera.main.ScreenToWorldPoint(ActivePointerScreen());
                wp.z = 0f;
                plantFollowMouse.transform.position = wp;
            }
        }
        internal void ConfirmSale(GardenPlant plant)
        {
            if (plant == null || plant.data == null) return;
            var prefab = Resources.Load<GameObject>("ui/prefabs/ConfirmMenu");
            if (!(PushPrefab(prefab) is ConfirmMenu menu) || menu.activeButton == null) return;
            bool matured = plant.data.growthProgress >= 100;
            menu.SetTitle(matured ? "出售植物并获得一枚火红莲币？" : "出售植物并获得金币？");
            menu.activeButton.clickEvent ??= new UnityEvent();
            menu.activeButton.clickEvent.AddListener(() =>
            {
                if (plant != null && plant.data != null && gardenPlants.Contains(plant))
                {
                    if (matured)
                        DropLotusCoin(plant.transform.position);
                    else
                    {
                        int stage = Mathf.Clamp(plant.data.growStage, 0, 2);
                        int count = stage == 2 ? 3 : stage == 1 ? 6 : 1;
                        var coin = stage == 2 ? ItemType.DiamondCoin : ItemType.GoldCoin;
                        for (int i = 0; i < count; i++) plant.SpawnCoinReward(coin);
                    }
                    plant.Die();
                    Data?.Save("sell");
                }
                menu.PopMenu();
            });
        }

        private void DropLotusCoin(Vector3 position)
        {
            var prefab = Resources.Load<GameObject>("garden/GardenCoin");
            if (prefab == null || session == null || session.WorldRoot == null) return;
            var coin = Instantiate(prefab, position + Vector3.up * 0.4f, Quaternion.identity, session.WorldRoot.transform);
            if (!coin.TryGetComponent<DroppedItem>(out var pickup)) pickup = coin.AddComponent<DroppedItem>();
            if (!coin.TryGetComponent<Collider2D>(out _)) coin.AddComponent<CircleCollider2D>().isTrigger = true;
            pickup.landY = position.y;
            pickup.onClick = item =>
            {
                item.onClick = null;
                if (Data != null)
                {
                    Data.coinCount++;
                    Data.Save("lotusCoin");
                }
                GameAPP.PlaySound(SoundType.Coin);
                item.Die();
            };
        }

        internal void HandleWorldClick(Vector2 world)
        {
            if (toolOnMouse != null || plantOnGlove != null || plantOnWheel != null)
                LeftClickWithSomething(world);
            else
                LeftClickWithNothing(world);
        }

        private void MovePlant(GardenPlant plant, GardenBox box)
        {
            if (plant == null || plant.data == null || box == null) return;
            if (gardenPlants.Any(other => other != null && other != plant && other.data != null
                && other.data.thePlantColumn == box.column && other.data.thePlantRow == box.row))
            {
                RightClick();
                return;
            }

            plant.data.thePlantColumn = box.column;
            plant.data.thePlantRow = box.row;
            plant.data.page = currentPage;
            plant.transform.position = box.transform.position;
            Data?.Save("move");
            GameAPP.PlaySound(10);
            RightClick();
        }

        internal void CancelCarriedPlant()
        {
            if (toolOnMouse != null || plantOnGlove != null || plantOnWheel != null
                || plantFollowMouse != null || plantPreview != null)
                RightClick();
        }

        public override void OnBackEnter()
        {
            if (inStore) ExitStore();
        }

        protected override void OnDestroy()
        {
            CancelCarriedPlant();
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }

        public void OnTurnPageButtonClicked()
        {
            int maxPage = Mathf.Max(1, session?.ZenProgress?.totalPages ?? Data?.totalPages ?? 1);
            if (UIResourcesLoader.Push(UIType.ReNameMenu, out ReNameMenu rm) != null)
            {
                rm.SetTitle($"输入页码 (1-{maxPage})");
                rm.SetInputText((currentPage + 1).ToString());
                if (rm.activeButton != null)
                {
                    rm.activeButton.clickEvent ??= new UnityEngine.Events.UnityEvent();
                    rm.activeButton.clickEvent.RemoveAllListeners();
                    rm.activeButton.clickEvent.AddListener(() =>
                    {
                        if (rm.input != null && int.TryParse(rm.input.text, out int p) && p >= 1 && p <= maxPage)
                        {
                            EnterPage(p - 1);
                            rm.PopMenu();
                        }
                        else
                        {
                            InGameText.Instance?.ShowText($"请输入 1 到 {maxPage} 之间的页码", 3f, -400f);
                        }
                    });
                }
                return;
            }
            EnterNextPage();
        }
public override void PushMenuUp(string name)
        {
            if (toolOnMouse != null || plantOnGlove != null || plantOnWheel != null)
            {
                InGameText.Instance?.ShowText("请先放下手中的物品", 2.5f, -400f);
                return;
            }
            base.PushMenuUp(name);
        }
public void RefreshStore()
        {
            var pool = GetStorePlants();
            StorePlants.Clear();
            int want = Mathf.Min(3, pool.Count);
            for (int i = 0; i < want && pool.Count > 0; i++)
                StorePlants.Add(pool.GetRandomAndRemove());
            InGameText.Instance?.ShowText("花园商店已刷新", 2.5f, -400f);
        }
private void RightClick()
        {
            if (toolOnMouse != null)
            {
                toolOnMouse.PutDown();
                toolOnMouse = null;
            }
            if (plantOnGlove != null)
            {
                plantOnGlove.SetColor(1f, 1f, 1f, 1f);
                plantOnGlove = null;
            }
            if (plantOnWheel != null)
            {
                plantOnWheel.SetColor(1f, 1f, 1f, 1f);
                plantOnWheel.onWheelBarrow = false;
                plantOnWheel = null;
            }
            if (plantFollowMouse != null)
            {
                Destroy(plantFollowMouse);
                plantFollowMouse = null;
            }
            if (plantPreview != null)
            {
                Destroy(plantPreview);
                plantPreview = null;
            }
        }
        private void Start()
        {
            session ??= GardenTouchSession.Attach(this, GardenTouchScene.Zen);
            EnterPage(currentPage);
            if (coinText != null && session?.ZenProgress != null) coinText.text = session.ZenProgress.coinCount.ToString();
        }
private void TryMixPlant(GardenPlant plant1, GardenPlant plant2, int theColumn, int theRow)
        {
            if (plant1 == null || plant2 == null || plant1.data == null || plant2.data == null) return;
            int a = (int)plant1.data.thePlantType;
            int b = (int)plant2.data.thePlantType;
            int mix = (a >= 0 && b >= 0) ? MixData.data[a, b] : 0;
            if (mix <= 0) mix = (a >= 0 && b >= 0) ? MixData.data[b, a] : 0;
            if (mix <= 0)
            {
                InGameText.Instance?.ShowText("这两种植物无法融合", 2.5f, -400f);
                RightClick();
                return;
            }
            int page = plant2.data.page;
            plant1.Die();
            plant2.Die();
            Data?.CreatePlantData((PlantType)mix, theColumn, theRow, page);
            Data?.Save("mix");
            session?.SetZenPage(currentPage);
            GameAPP.PlaySound(3);
            RightClick();
        }
private void Update()
        {
            MouseToolUpdate();
            if (coinText != null)
            {
                int coins = Data != null ? Data.coinCount : EvolutionEconomy.GetMoney();
                coinText.text = coins.ToString();
            }
        }
    
                                public void EnterNextPage()
        {
            if (inStore) ExitStore();
            EnterPage(currentPage + 1);
            GameAPP.PlaySound(19);
            LightPlant();
        }

                        public void ExitStore()
        {
            inStore = false;
            if (exitStoreButton != null) exitStoreButton.SetActive(false);
            if (storeButton != null) storeButton.SetActive(true);
            if (refreshStoreButton != null) refreshStoreButton.SetActive(false);
        }
}
}
