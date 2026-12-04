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
    public class GardenPlant : MonoBehaviour
    {
        public GardenPlantData data;
        public bool ready;
        public bool preview;
        public bool onWheelBarrow;
        public float battleTimer;
        public Vector2 plantScale;
        public GameObject plantObject;
        public Transform plantTargetAxis;
        public Transform plantAxis;
        public Transform axis;
        public Animator anim;
        public SortingGroup sortingGroup;
        private GameObject info;
        private TextMeshPro infoText;
        private float timeUpdater;
        private float brightness;
        private float infoShowTime;
        private GameObject Bubble;
        [SerializeField]
        private List<SpriteRenderer> spriteRenderers = new List<SpriteRenderer>();

        public long CurrentTime => (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;

        public GardenPlant()
        {
        }
private void Awake()
        {
            if (sortingGroup == null) sortingGroup = GetComponent<SortingGroup>();
            var bubbleT = transform.Find("GeneralBubble") ?? transform.Find("Bubble");
            if (bubbleT != null) Bubble = bubbleT.gameObject;
            var infoT = transform.Find("Info") ?? transform.Find("info");
            if (infoT != null)
            {
                info = infoT.gameObject;
                infoText = infoT.GetComponentInChildren<TextMeshPro>(true);
            }
        }
private void BattleUpdate()
        {
            battleTimer += Time.deltaTime;
        }
public void Develop(GardenToolType tool) => Develop(tool, null);

        internal void Develop(GardenToolType tool, Action onApplied)
        {
            if (!CanReceiveCare(tool)) return;
            Prize();
            CompleteCare(GardenToolType.WateringCan, UnityEngine.Random.Range(600, 1200), resetWater: true);
            SpawnCoinReward(ItemType.GoldCoin);
            onApplied?.Invoke();
            GardenUI.Data?.Save("develop");
        }
public void Die()
        {
            var ui = GardenUI.Instance;
            if (ui != null) ui.gardenPlants?.Remove(this);
            if (data != null && GardenUI.Data != null)
                GardenUI.Data.allPlants?.Remove(data);
            Destroy(gameObject);
        }
private void DisableInfo()
        {
            if (info != null) info.SetActive(false);
        }
public void EnableInfo()
        {
            infoShowTime = 2.5f;
            if (info != null) info.SetActive(true);
            UpdateInfo();
        }
public void Fertized(GardenToolType tool) => Fertized(tool, null);

        internal void Fertized(GardenToolType tool, Action onApplied)
        {
            if (!CanReceiveCare(tool) || data.growStage >= 2) return;
            data.growStage++;
            StartCoroutine(Grow());
            CompleteCare(GardenToolType.WateringCan, UnityEngine.Random.Range(600, 1200), resetWater: true);
            SpawnCoinReward(ItemType.DiamondCoin);
            onApplied?.Invoke();
            GardenUI.Data?.Save("fertilize");
        }
private void FixedUpdate()
        {
            if (onWheelBarrow || preview) return;
            TimeUpdate();
        }
private void GardenUpdate()
        {
            if (data == null || onWheelBarrow) return;
            if (!ready && CurrentTime >= data.nextTime && data.needTool != GardenToolType.Default)
                Ready();
            else if (!ready && Bubble != null && Bubble.activeSelf)
                Bubble.SetActive(false);
        }
private IEnumerator Grow()
        {
            if (plantAxis == null) yield break;
            Vector3 start = plantAxis.localScale;
            Vector3 end = plantScale * StageScale;
            float elapsed = 0f;
            while (elapsed < 0.35f)
            {
                elapsed += Time.deltaTime;
                plantAxis.localScale = Vector3.Lerp(start, end, Mathf.Clamp01(elapsed / 0.35f));
                yield return null;
            }
            plantAxis.localScale = end;
            GameAPP.PlaySound(SoundType.PlantGrow);
        }
public void GrowUp() => GrowUp(null);

        internal void GrowUp(Action onApplied)
        {
            if (data == null) return;
            data.growStage = 2;
            StartCoroutine(Grow());
            CompleteCare(GardenToolType.WateringCan, UnityEngine.Random.Range(6000, 12000), resetWater: true);
            data.growthProgress = 100;
            RefreshGrowthGlow();
            GameAPP.PlaySound(66);
            onApplied?.Invoke();
            GardenUI.Data?.Save("grow");
        }
                                private void Prize()
        {
            data.growthProgress = Mathf.Min(100, data.growthProgress + UnityEngine.Random.Range(25, 36));
            RefreshGrowthGlow();
            GameAPP.PlaySound(66);
        }
                                private void Ready()
        {
            ready = true;
            if (Bubble == null)
            {
                string path = data.needTool switch
                {
                    GardenToolType.WateringCan => "garden/BubbleWater",
                    GardenToolType.Fertilizer => "garden/BubbleFertize",
                    GardenToolType.BugSpray => "garden/BubbleBugSpray",
                    GardenToolType.Phonograph => "garden/BubblePhonograph",
                    _ => null
                };
                var prefab = path != null ? Resources.Load<GameObject>(path) : null;
                if (prefab != null)
                {
                    Bubble = Instantiate(prefab, transform, false);
                    Bubble.transform.localPosition += Vector3.up * 0.8f;
                }
            }
            if (Bubble != null) Bubble.SetActive(true);
            UpdateInfo();
        }
        public void SetBrightness(float b)
        {
            UnitVisualEffectBridge.GetOrAdd(gameObject).SetBrightness(b);
        }
                                        public void SetColor(float r, float g, float b, float a)
        {
            Color col = new Color(r, g, b, a);
            UnitVisualEffectBridge.GetOrAdd(gameObject).SetTintColor(col);
            for (int i = 0; i < spriteRenderers.Count; i++)
            {
                if (spriteRenderers[i] != null) spriteRenderers[i].color = col;
            }
        }
private void Start()
        {
            if (data == null) return;
            if (data.needTool == GardenToolType.Default) data.needTool = GardenToolType.WateringCan;
            if (plantAxis != null)
            {
                plantScale = plantAxis.localScale;
                plantAxis.localScale = plantScale * StageScale;
            }
            GetComponentsInChildren(true, spriteRenderers);
            RefreshGrowthGlow();
            UpdateInfo();
            GardenUpdate();
        }
private void TimeUpdate()
        {
            if (data == null) return;
            timeUpdater += Time.deltaTime;
            if (timeUpdater < 1f) return;
            timeUpdater = 0f;
            if (!ready && CurrentTime >= data.nextTime && data.needTool != GardenToolType.Default)
                Ready();
            UpdateInfo();
        }
private void Update()
        {
            if (preview) return;
            if (infoShowTime > 0f)
            {
                infoShowTime -= Time.deltaTime;
                if (infoShowTime <= 0f) DisableInfo();
            }
            GardenUpdate();
        }
private void UpdateInfo()
        {
            if (infoText == null || data == null) return;
            long rem = Math.Max(0L, data.nextTime - CurrentTime);
            infoText.text = $"{Lawnf.GetName((int)data.thePlantType)}\n成长阶段 {data.growStage}/2  成长值 {data.growthProgress}/100\n{(rem > 0 ? $"冷却 {rem}s" : "需要照料")}";
        }
        public void Watered(GardenToolType tool) => Watered(tool, null);

        internal void Watered(GardenToolType tool, Action onApplied)
        {
            if (!CanReceiveCare(tool)) return;
            int water = Mathf.Clamp(data.waterLevel, 0, 100) + UnityEngine.Random.Range(30, 46);
            var nextTool = GardenToolType.WateringCan;
            if (water > 100)
                nextTool = data.growStage < 2 ? GardenToolType.Fertilizer : (GardenToolType)UnityEngine.Random.Range(3, 5);
            data.waterLevel = Mathf.Min(water, 100);
            CompleteCare(nextTool, UnityEngine.Random.Range(15, 21));
            SpawnCoinReward(ItemType.SilverCoin);
            onApplied?.Invoke();
            GardenUI.Data?.Save("water");
        }

        internal bool CanReceiveCare(GardenToolType tool) =>
            data != null && !preview && !onWheelBarrow && data.needTool == tool && CurrentTime >= data.nextTime;

        private float StageScale => Mathf.Lerp(0.45f, 1f, data.growStage / 2f);

        private void CompleteCare(GardenToolType nextTool, int delay, bool resetWater = false)
        {
            if (resetWater) data.waterLevel = 0;
            data.needTool = nextTool;
            data.nextTime = CurrentTime + delay;
            ready = false;
            if (Bubble != null) Destroy(Bubble);
            Bubble = null;
            UpdateInfo();
        }

        private void RefreshGrowthGlow()
        {
            var glow = transform.Find("Glow");
            if (glow != null) glow.gameObject.SetActive(data != null && data.growthProgress >= 100);
        }

        internal void SpawnCoinReward(ItemType coinType)
        {
            var ui = GardenUI.Instance;
            var parent = ui != null ? ui.transform : transform.parent;
            Vector3 position = transform.position + Vector3.up * 0.4f;
            if (CreateItem.SetMoney(position, coinType, parent) != null) return;
            var prefab = Resources.Load<GameObject>("garden/GardenCoin");
            if (prefab == null)
            {
                EvolutionEconomy.AddMoney(coinType == ItemType.DiamondCoin ? 1000 : coinType == ItemType.GoldCoin ? 100 : 10);
                return;
            }
            var coin = Instantiate(prefab, position, Quaternion.identity, parent);
            if (!coin.TryGetComponent<MoneyInGarden>(out var reward))
                reward = coin.AddComponent<MoneyInGarden>();
            reward.theCoinType = coinType;
        }
    }
}
