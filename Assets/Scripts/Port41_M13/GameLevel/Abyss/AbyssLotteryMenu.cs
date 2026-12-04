using System;
using Port41.M11a;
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

namespace GameLevel.Abyss
{
    public class AbyssLotteryMenu : BaseMenu
    {
        private const string SELECTED_MARK = "√";
        [Header("UI组件")]
        public TextMeshProUGUI singleText;
        public TextMeshProUGUI tengleText;
        public TextMeshProUGUI ticketText;
        public TextMeshProUGUI infoText;
        public RectTransform plantContainer;
        [Header("预制体")]
        public TheCard cardPrefab;
        public AbyssLotteryAnim animPrefab;
        public TheButton sampleButton;
        private SceneType targetScene;
        private Quality quality;
        private readonly List<TheCard> cards = new List<TheCard>();
        private readonly Dictionary<ValueTuple<SceneType, Quality>, TheButton> buttons = new Dictionary<ValueTuple<SceneType, Quality>, TheButton>();
        private BaseMenu results;
        private readonly List<AbyssLotteryAnim> reveals = new List<AbyssLotteryAnim>();
        private float revealDeadline;
        private bool resultsReady;
        private bool closeQueued;
        private Nullable<Quality> mixedPoolQuality;
        private readonly List<SceneType> mixedScenes = new List<SceneType>();
        private readonly Dictionary<Quality, TheButton> mixedPoolButtons = new Dictionary<Quality, TheButton>();
        private readonly Dictionary<CardLevel, int> CardWeights = new Dictionary<CardLevel, int>
        {
            { CardLevel.White, 100 },
            { CardLevel.Green, 80 },
            { CardLevel.Blue, 60 },
            { CardLevel.Purple, 40 },
            { CardLevel.Gold, 20 },
            { CardLevel.Red, 10 },
        };

        public AbyssLotteryMenu()
        {
        }
        protected override void Awake()
        {
            base.Awake();
            if (ticketText == null) return;
            var footer = ticketText.rectTransform;
            footer.anchorMin = footer.anchorMax = footer.pivot = new Vector2(0.5f, 0.5f);
            footer.anchoredPosition = new Vector2(-465f, -497f);
            footer.sizeDelta = new Vector2(430f, 58f);
            ticketText.enableAutoSizing = true;
            ticketText.fontSizeMax = ticketText.fontSize;
            ticketText.fontSizeMin = Mathf.Min(16f, ticketText.fontSize);
        }
        private void BindingButtons()
        {
            if (sampleButton == null) return;
            var pools = new[] { SceneType.Day, SceneType.Night, SceneType.Pool, SceneType.NightPool, SceneType.Roof, SceneType.Snow };
            var quals = new[] { Quality.Default, Quality.silver, Quality.gold, Quality.diamond };
            foreach (var q in quals)
            {
                foreach (var sc in pools)
                {
                    if (!buttons.ContainsKey((sc, q)))
                        CreateButton(sc, q);
                }
            }
            CreateMixedPoolButtons();
            if (sampleButton.gameObject.activeSelf)
                sampleButton.gameObject.SetActive(false);
            UpdatePoolButtons();
        }
    private void UpdatePoolButtons()
    {
        var selectedQuality = mixedPoolQuality ?? quality;
        foreach (var entry in buttons)
        {
            var button = entry.Value;
            if (button == null) continue;
            var (scene, buttonQuality) = entry.Key;
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null) continue;
            bool selected = buttonQuality == selectedQuality && (mixedPoolQuality.HasValue && mixedScenes.Count > 0
                ? mixedScenes.Contains(scene) : targetScene == scene);
            label.text = $"{(selected ? SELECTED_MARK + " " : string.Empty)}{GetSceneColor(scene)} {GetQualityColor(buttonQuality)}";
        }
        UpdateMixedPoolButtonsState();
    }
    private void CreateAnim(Vector2 position, Transform parent, IReadOnlyList<PlantType> pool)
    {
        if (animPrefab == null || parent == null) return;
        var anim = Instantiate(animPrefab, parent, false);
        reveals.Add(anim);
        anim.thePlantType = GetRandomCard(pool);
        if (anim.transform is RectTransform rt) rt.anchoredPosition = position;
        AbyssManager.Data?.AddPlant(anim.thePlantType);
        anim.Reveal();
    }
    private void CreateButton(SceneType sceneType, Quality quality)
    {
        if (sampleButton == null) return;
        sampleButton.gameObject.SetActive(false);
        var btn = Instantiate(sampleButton, sampleButton.transform.parent, false);
        btn.gameObject.SetActive(true);
        btn.name = $"Pool_{sceneType}_{quality}";
        btn.theEvent ??= new UnityEvent();
        btn.theEvent.RemoveAllListeners();
        btn.theEvent.AddListener(() => OnSceneButtonClicked(sceneType, quality));
        buttons[(sceneType, quality)] = btn;
    }
    private void CreateMixedPoolButtons()
    {
        if (sampleButton == null) return;
        var quals = new[] { Quality.Default, Quality.silver, Quality.gold, Quality.diamond };
        foreach (var q in quals)
        {
            if (mixedPoolButtons.ContainsKey(q)) continue;
            var btn = Instantiate(sampleButton, sampleButton.transform.parent, false);
            btn.gameObject.SetActive(true);
            btn.name = $"Mixed_{q}";
            var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null) tmp.text = $"混池 {GetQualityColor(q)}";
            btn.theEvent ??= new UnityEvent();
            btn.theEvent.RemoveAllListeners();
            var capturedQ = q;
            btn.theEvent.AddListener(() => OnMixedPoolButtonClicked(capturedQ));
            mixedPoolButtons[q] = btn;
        }
    }
        private void EnterMixedPoolMode(Quality quality)
        {
            mixedPoolQuality = quality;
            ShowOnlyQualityButtons(quality);
        }
        private void ExitMixedPoolMode()
        {
            mixedPoolQuality = null;
            mixedScenes.Clear();
            ShowAllQualityButtons();
        }
    private int GetDiv(SceneType sceneType)
    {
        switch (sceneType)
        {
            case SceneType.Day: return 1;
            case SceneType.Night: return 2;
            case SceneType.Pool: return 3;
            case SceneType.NightPool: return 4;
            case SceneType.Roof: return 5;
            case SceneType.Snow: return 6;
            default: return 1;
        }
    }
    private List<PlantType> GetList(Queue<PlantType> queue)
    {
        var visited = new HashSet<PlantType>();
        var list = new List<PlantType>();
        if (queue == null) return list;
        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            if (!visited.Add(cur)) continue;
            list.Add(cur);
            if (MixData.data != null && (int)cur >= 0)
            {
                foreach (PlantType other in Enum.GetValues(typeof(PlantType)))
                {
                    int res = MixData.data[(int)cur, (int)other];
                    if (res > 0 && !visited.Contains((PlantType)res))
                        queue.Enqueue((PlantType)res);
                }
            }
        }
        return list;
    }
    private string GetQualityColor(Quality quality)
    {
        switch (quality)
        {
            case Quality.silver: return "<color=#DCE6FF>白银</color>";
            case Quality.gold: return "<color=#FFD86B>黄金</color>";
            case Quality.diamond: return "<color=#6BE6FF>钻石</color>";
            default: return "<color=#C8A878>木质</color>";
        }
    }
    private List<PlantType> GetPoolCards()
    {
        var pool = mixedPoolQuality.HasValue && mixedScenes.Count > 0
            ? mixedScenes.SelectMany(GetSceneCards).Distinct().ToList()
            : GetSceneCards(targetScene);
        CardLevel ceiling = (mixedPoolQuality ?? quality) switch
        {
            Quality.Default => CardLevel.Green,
            Quality.silver => CardLevel.Blue,
            Quality.gold => CardLevel.Purple,
            _ => CardLevel.Red
        };
        pool.RemoveAll(plant => TreasureData.GetCardLevel(plant) > ceiling);
        return pool;
    }
    private PlantType GetRandomCard(IReadOnlyList<PlantType> pool)
    {
        var tiers = pool.GroupBy(TreasureData.GetCardLevel).ToArray();
        int roll = UnityEngine.Random.Range(0, tiers.Sum(tier => CardWeights[tier.Key]));
        foreach (var tier in tiers)
        {
            roll -= CardWeights[tier.Key];
            if (roll < 0) return tier.ElementAt(UnityEngine.Random.Range(0, tier.Count()));
        }
        throw new InvalidOperationException("The Abyss draw requires an eligible plant.");
    }
    private List<PlantType> GetSceneCards(SceneType sceneType)
    {
        if (MixData.data[0, 1] == 0) MixData.InitMixData();
        var seeds = new HashSet<int>(TypeConfiguration.GetPlants(PlantCategory.WhiteCardPlants));
        foreach (int id in TypeConfiguration.GetPlants(PlantCategory.ClassicPlant)) seeds.Add(id);
        foreach (int id in Port41CatalogIds.BasicPlantIds) seeds.Add(id);
        var q = new Queue<PlantType>();
        foreach (int id in seeds)
        {
            if (id < 0) continue;
            var pt = (PlantType)id;
            bool match = sceneType switch
            {
                SceneType.Day => !TypeMgr.IsWaterPlant(pt) && !TypeMgr.IsPot(pt),
                SceneType.Night => !TypeMgr.IsWaterPlant(pt) && !TypeMgr.IsPot(pt),
                SceneType.Pool or SceneType.NightPool => TypeMgr.IsWaterPlant(pt) || TypeConfiguration.HasPlantCategory(id, PlantCategory.LilyPlants),
                SceneType.Roof => TypeMgr.IsPot(pt) || !TypeMgr.IsWaterPlant(pt),
                SceneType.Snow => !TypeMgr.IsWaterPlant(pt) || TypeConfiguration.HasPlantCategory(id, PlantCategory.IcePlants),
                _ => !TypeMgr.IsWaterPlant(pt)
            };
            if (match) q.Enqueue(pt);
        }
        var res = GetList(q);
        res.RemoveAll(p => !Lawnf.IsBasicPlant((int)p) && !Lawnf.IsSecondPlant((int)p) && !Lawnf.IsSuperPlant((int)p));
        if (res.Count == 0)
        {
            foreach (int id in Port41CatalogIds.BasicPlantIds)
                res.Add((PlantType)id);
        }
        return res;
    }
    private string GetSceneColor(SceneType sceneType)
    {
        return MapData_cs.GetSceneName(sceneType);
    }
    private void InitCards()
    {
        if (cards != null)
        {
            foreach (var card in cards)
            {
                if (card == null) continue;
                card.gameObject.SetActive(false);
                Destroy(card.gameObject);
            }
            cards.Clear();
        }
        if (cardPrefab == null || plantContainer == null) return;
        cardPrefab.gameObject.SetActive(false);

        var pool = GetPoolCards()
            .OrderBy(p => (int)TreasureData.GetCardLevel(p))
            .ThenBy(p => (int)p)
            .ToList();
        foreach (var pt in pool)
        {
            var card = Instantiate(cardPrefab, plantContainer, false);
            card.gameObject.SetActive(true);
            card.thePlantType = pt;
            card.SetIcon(pt);
            card.SetBg();
            card.clickEvent = new UnityEvent<TheCard>();
            card.clickEvent.AddListener(selected =>
            {
                if (UIResourcesLoader.Push(UIType.AlmanacPlantMenu, out AlmanacPlantMenu menu) != null)
                    menu.window?.InitWindow(selected.thePlantType);
            });
            cards.Add(card);
        }
    }
        private void OnMixedPoolButtonClicked(Quality quality)
        {
            if (mixedPoolQuality.HasValue && mixedPoolQuality.Value == quality)
            {
                ExitMixedPoolMode();
            }
            else
            {
                this.quality = quality;
                EnterMixedPoolMode(quality);
                if (mixedScenes.Count == 0)
                    mixedScenes.AddRange(new[] { SceneType.Day, SceneType.Night, SceneType.Pool, SceneType.NightPool, SceneType.Roof, SceneType.Snow });
            }
            UpdatePoolButtons();
            InitCards();
            UpdateText();
        }
        private void OnSceneButtonClicked(SceneType sceneType, Quality quality)
        {
            if (mixedPoolQuality.HasValue)
            {
                if (!mixedScenes.Contains(sceneType)) mixedScenes.Add(sceneType);
                else if (mixedScenes.Count > 1) mixedScenes.Remove(sceneType);
            }
            targetScene = sceneType;
            this.quality = quality;
            UpdatePoolButtons();
            InitCards();
            UpdateText();
        }
    private void ShowAllQualityButtons()
    {
        foreach (var kv in buttons)
        {
            if (kv.Value != null) kv.Value.gameObject.SetActive(true);
        }
    }
    private void ShowOnlyQualityButtons(Quality quality)
    {
        foreach (var kv in buttons)
        {
            if (kv.Value != null) kv.Value.gameObject.SetActive(kv.Key.Item2 == quality);
        }
    }
        private bool TryConsumeTickets(int count)
        {
            var d = AbyssManager.Data;
            if (d == null) return false;
            Quality q = mixedPoolQuality ?? quality;
            int owned = q switch
            {
                Quality.silver => d.silverTicket,
                Quality.gold => d.goldTicket,
                Quality.diamond => d.diamondTicket,
                _ => d.woodenTicket
            };
            if (owned < count)
            {
                InGameText.Instance?.ShowText("对应品质抽奖券不足！", 2f, -400f);
                return false;
            }
            if (d.RemainingCapacity < count)
            {
                InGameText.Instance?.ShowText($"深渊仓库空位不足（剩余 {d.RemainingCapacity}）！", 2f, -400f);
                return false;
            }
            switch (q)
            {
                case Quality.silver: d.silverTicket -= count; break;
                case Quality.gold: d.goldTicket -= count; break;
                case Quality.diamond: d.diamondTicket -= count; break;
                default: d.woodenTicket -= count; break;
            }
            return true;
        }
        public void Single() => Draw(1, 1);

        private void Start()
        {
            BindingButtons();
            UpdateText();
            InitCards();
        }

        public void Tengle() => Draw(10, 10);

        private void Draw(int count, int sound)
        {
            if (results != null || !UIModalInput.CanReceive(this) || animPrefab == null) return;
            var prefab = Resources.Load<GameObject>("ui/prefabs/AbyssLotteryAnimMenu")?.GetComponent<BaseMenu>();
            if (prefab == null) return;
            var pool = GetPoolCards();
            if (pool.Count == 0 || !TryConsumeTickets(count)) return;
            var data = AbyssManager.Data;
            var previousPlants = data.currentPlants?.ToList();
            var previousDiscovered = data.meetPlants?.ToList();
            Quality paidQuality = mixedPoolQuality ?? quality;

            results = Instantiate(prefab, transform, false);
            var rect = (RectTransform)results.transform;
            InGameHudControls.Stretch(rect);
            rect.gameObject.AddComponent<RectMask2D>();
            reveals.Clear();
            resultsReady = closeQueued = false;
            revealDeadline = Time.realtimeSinceStartup + 5f;
            for (int i = 0; i < count; i++)
            {
                var position = count == 1
                    ? Vector2.zero
                    : new Vector2((i % 5 - 2) * 165f, i < 5 ? 215f : -185f);
                CreateAnim(position, rect, pool);
            }
            if (!EvolutionModeSaves.Current.SaveAbyss(data))
            {
                data.currentPlants = previousPlants;
                data.meetPlants = previousDiscovered;
                data.GetTicket(paidQuality, count);
                var failed = results;
                results = null;
                reveals.Clear();
                failed.PopMenu();
                InGameText.Instance?.ShowText("无法保存抽奖结果，抽奖券已退回", 2f, -400f);
                return;
            }
            UpdateText();
            GameAPP.PlaySound(sound);
        }

        private void Update()
        {
            if (results == null || closeQueued || !UIModalInput.CanReceive(results)) return;
            if (!resultsReady)
            {
                if (Time.realtimeSinceStartup >= revealDeadline)
                    foreach (var reveal in reveals)
                        if (reveal != null && !reveal.opened) reveal.Opening();
                if (reveals.Exists(reveal => reveal != null && !reveal.opened)) return;
                resultsReady = true;
                InGameText.EnsureToastHost()?.ShowText("已全部抽完，点击任意位置返回", 3f, -400f);
                return;
            }

            var pointer = (EventSystem.current?.currentInputModule as StandaloneInputModule)?.input;
            int touches = pointer != null ? pointer.touchCount : Input.touchCount;
            bool released = pointer != null ? pointer.GetMouseButtonUp(0) : Input.GetMouseButtonUp(0);
            for (int i = 0; i < touches; i++)
                released |= (pointer != null ? pointer.GetTouch(i) : Input.GetTouch(i)).phase == TouchPhase.Ended;
            bool key = touches == 0 && !Input.GetMouseButton(0) && Input.anyKeyDown;
            if (!released && !key) return;
            closeQueued = true;
            StartCoroutine(CloseResultsAfterInput(results));
        }

        private IEnumerator CloseResultsAfterInput(BaseMenu completed)
        {
            yield return null;
            if (completed == null || results != completed) yield break;
            results = null;
            reveals.Clear();
            completed.PopMenu();
        }
    private void UpdateMixedPoolButtonsState()
    {
        foreach (var kv in mixedPoolButtons)
        {
            if (kv.Value == null) continue;
            var tmp = kv.Value.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                bool active = mixedPoolQuality.HasValue && mixedPoolQuality.Value == kv.Key;
                tmp.text = (active ? SELECTED_MARK + " " : string.Empty) + $"混池 {GetQualityColor(kv.Key)}";
            }
        }
    }
    private void UpdateText()
    {
        var d = AbyssManager.Data;
        if (ticketText != null && d != null)
            ticketText.text = $"木:{d.woodenTicket} 银:{d.silverTicket} 金:{d.goldTicket} 钻:{d.diamondTicket}";
        if (singleText != null) singleText.text = "单抽 x1";
        if (tengleText != null) tengleText.text = "十连 x10";
        if (infoText != null)
            infoText.text = mixedPoolQuality.HasValue && mixedScenes.Count > 0
                ? $"当前卡池：混池 ({GetQualityColor(mixedPoolQuality.Value)}，{mixedScenes.Count} 个场景)"
                : $"当前卡池：{GetSceneColor(targetScene)} ({GetQualityColor(quality)})";
    }
    }
}
