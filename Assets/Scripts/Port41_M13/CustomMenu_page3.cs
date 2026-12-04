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

public class CustomMenu_page3 : CustomMenu_page
{
    private readonly Dictionary<ZombieType, ZombieData> tempZombieData = new Dictionary<ZombieType, ZombieData>();
    private readonly Dictionary<PlantType, global::PlantData.PlantData_> tempPlantStats = new Dictionary<PlantType, global::PlantData.PlantData_>();
    [Header("预选植物")]
    public GameObject plantView;
    public RectTransform plantViewContent;
    public List<RectTransform> selectPlantHeads = new List<RectTransform>();
    [Header("高级选项")]
    public bool advancedMode;
    public bool dirty;
    public GameObject advancedContainer;
    public TextMeshProUGUI nameText;
    public TMP_InputField costInput;
    public TMP_InputField cdInput;
    public TheCard advancedCard;
    private bool isEditingZombie;
    private readonly Dictionary<PlantType, List<TheCard>> cardsDic = new Dictionary<PlantType, List<TheCard>>();
    private readonly Dictionary<ZombieType, List<TheCard>> zombieCardsDic = new Dictionary<ZombieType, List<TheCard>>();
    private bool advancedSelectionInitialized;
    private bool preselectionLoaded;

    public CustomMenu_page3()
    {
    }
    private void AddCard(TheCard theCard)
    {
        if (theCard == null) return;
        if (theCard.isZombieCard)
        {
            if (!zombieCardsDic.TryGetValue(theCard.theZombieType, out var list))
                zombieCardsDic[theCard.theZombieType] = list = new List<TheCard>();
            if (!list.Contains(theCard)) list.Add(theCard);
        }
        else
        {
            if (!cardsDic.TryGetValue(theCard.thePlantType, out var list))
                cardsDic[theCard.thePlantType] = list = new List<TheCard>();
            if (!list.Contains(theCard)) list.Add(theCard);
        }
    }
    private void AddCardSlot()
    {
        if (selectPlantHeads == null || selectPlantHeads.Count == 0) return;
        var last = selectPlantHeads.LastOrDefault(slot => slot != null);
        if (last == null) return;
        var clone = Instantiate(last, last.parent, false);
        clone.name = $"Slot_{selectPlantHeads.Count}";
        for (int i = clone.childCount - 1; i >= 0; i--) RemoveSlotChild(clone.GetChild(i));
        selectPlantHeads.Add(clone);
    }
    private void AddFullStatsButton()
    {
        if (advancedContainer == null) return;
        if (advancedContainer.transform.Find("FullStatsBtn") != null) return;
        var rect = EvolutionCardPanel.MakeRect("FullStatsBtn", advancedContainer.transform);
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-90f, 36f);
        rect.sizeDelta = new Vector2(150f, 44f);
        EvolutionCardPanel.StyleButton(rect.gameObject.AddComponent<Button>(), "完整数值", () => OpenFullStats(null));
    }
    private static void AddNumber(List<NumberField> fields, string name, float value, bool integer, Action<float> setter, Action save, float minimum = 0)
    {
        fields?.Add(new NumberField
        {
            Name = name,
            Value = value,
            Integer = integer,
            Minimum = minimum,
            Maximum = 999999f,
            Set = v => { setter?.Invoke(v); save?.Invoke(); }
        });
    }
    public void AdvancedMode()
    {
        advancedMode = !advancedMode;
        if (advancedContainer != null) advancedContainer.SetActive(advancedMode);
    }
    private void CreatePlantCard(PlantType plantType, GameObject cardPrefab)
    {
        if (cardPrefab == null || plantViewContent == null) return;
        var go = Instantiate(cardPrefab, plantViewContent, false);
        go.SetActive(true);
        var card = go.GetComponent<TheCard>();
        if (card != null)
        {
            card.isZombieCard = false;
            card.thePlantType = plantType;
            card.SetIcon(plantType);
            card.SetBg();
            AddCard(card);
            card.clickEvent ??= new UnityEvent<TheCard>();
            card.clickEvent.RemoveAllListeners();
            card.clickEvent.AddListener(c =>
            {
                if (advancedMode) UpdateAdvancedInfo(c.thePlantType);
                else TryAddToPreSelect(c, cardPrefab);
            });
        }
    }
    private void CreateZombieCard(ZombieType zombieType, GameObject cardPrefab)
    {
        if (cardPrefab == null || plantViewContent == null) return;
        var go = Instantiate(cardPrefab, plantViewContent, false);
        go.SetActive(true);
        var card = go.GetComponent<TheCard>();
        if (card != null)
        {
            card.isZombieCard = true;
            card.theZombieType = zombieType;
            card.SetIcon(zombieType);
            card.SetBg();
            AddCard(card);
            card.clickEvent ??= new UnityEvent<TheCard>();
            card.clickEvent.RemoveAllListeners();
            card.clickEvent.AddListener(c =>
            {
                if (advancedMode) UpdateAdvancedInfoZombie(c.theZombieType);
                else TryAddToPreSelect(c, cardPrefab);
            });
        }
    }
    public void Dirty()
    {
        dirty = true;
    }
    private PlantData GetOrCreatePlantData(PlantType plantType)
    {
        if (!tempPlantStats.ContainsKey(plantType))
            tempPlantStats[plantType] = PlantDataManager.GetPlantData((int)plantType);
        return menu?.LevelData?.plantDatas?.FirstOrDefault(p => p != null);
    }
    private ZombieData GetOrCreateZombieData(ZombieType zombieType)
    {
        var sld = menu?.LevelData;
        if (sld == null) return null;
        sld.zombieDatas ??= new List<ZombieData>();
        var draft = GetTempZombieData(zombieType);
        if (!sld.zombieDatas.Contains(draft)) sld.zombieDatas.Add(draft);
        return draft;
    }
    private PlantData GetTempPlantData(PlantType thePlantType)
    {
        if (!tempPlantStats.ContainsKey(thePlantType))
            tempPlantStats[thePlantType] = PlantDataManager.GetPlantData((int)thePlantType);
        return menu?.LevelData?.plantDatas?.FirstOrDefault(p => p != null);
    }
    private ZombieData GetTempZombieData(ZombieType theZombieType)
    {
        var saved = menu?.LevelData?.zombieDatas?.FirstOrDefault(
            item => item != null && item.theZombieType == theZombieType);
        if (saved != null) return saved;
        if (!tempZombieData.TryGetValue(theZombieType, out var zd) || zd == null)
        {
            var baseData = ZombieDataManager.GetZombieData(theZombieType);
            zd = new ZombieData
            {
                theZombieType = theZombieType,
                theMaxHealth = baseData != null ? baseData.theMaxHealth : 270,
                theAttackDamage = baseData != null ? baseData.theAttackDamage : 100,
                theSpeed = 1f
            };
            tempZombieData[theZombieType] = zd;
        }
        return zd;
    }
    private void InitCards(GameObject cardPrefab)
    {
        if (cardPrefab == null || plantViewContent == null) return;
        foreach (PlantType pt in Lawnf.GetEnumValues<PlantType>())
        {
            if ((int)pt < 0) continue;
            CreatePlantCard(pt, cardPrefab);
        }
        foreach (ZombieType zt in Lawnf.GetEnumValues<ZombieType>())
        {
            if ((int)zt < 0) continue;
            CreateZombieCard(zt, cardPrefab);
        }
    }
    public override void InitPage()
    {
        var cardPrefab = Resources.Load<GameObject>("ui/cards/prefab/TheCard");
        if (plantViewContent != null && plantViewContent.childCount == 0 && cardPrefab != null)
            InitCards(cardPrefab);
        AddFullStatsButton();
        LoadOriginalSettings();
    }
    public override void LoadOriginalSettings()
    {
        tempZombieData.Clear();
        tempPlantStats.Clear();
        if (menu?.LevelData?.plantStatOverrides != null)
            foreach (var saved in menu.LevelData.plantStatOverrides)
            {
                if (saved == null) continue;
                tempPlantStats[saved.thePlantType] = saved.ApplyTo(PlantDataManager.GetPlantData((int)saved.thePlantType));
                UpdateCardsText(saved.thePlantType);
            }
        RemoveExcessCardSlots();
        LoadPreSelectCards();
    }
    private void LoadPreSelectCards()
    {
        var sld = menu?.LevelData;
        preselectionLoaded = false;
        if (sld == null || selectPlantHeads == null) return;
        var prefab = Resources.Load<GameObject>("ui/cards/prefab/TheCard");
        if (prefab == null || !prefab.TryGetComponent<TheCard>(out _)) return;

        var plants = sld.preSelectCards;
        var zombies = sld.preSelectCards_zombie;
        int needed = (plants?.Count ?? 0) + (zombies?.Count ?? 0);
        int capacity = selectPlantHeads.Count(slot => slot != null);
        while (capacity < needed)
        {
            int before = selectPlantHeads.Count;
            AddCardSlot();
            if (selectPlantHeads.Count == before) return;
            capacity++;
        }

        using var slots = selectPlantHeads.Where(slot => slot != null).GetEnumerator();
        if (plants != null)
            foreach (var plant in plants)
            {
                if (!slots.MoveNext()) return;
                CreatePreselectedCard(prefab, slots.Current, false, plant, default);
            }
        if (zombies != null)
            foreach (var zombie in zombies)
            {
                if (!slots.MoveNext()) return;
                CreatePreselectedCard(prefab, slots.Current, true, default, zombie);
            }
        preselectionLoaded = true;
    }

    public override void OnExport()
    {
        if (preselectionLoaded) SavePreSelectCards();
        if (dirty) SaveAdvancedModify();
    }

    public void ModifyCardCount(bool add)
    {
        if (add)
        {
            AddCardSlot();
            Dirty();
            InGameText.Instance?.ShowText($"卡槽数量: {selectPlantHeads.Count}", 1.5f, -400f);
        }
        else
        {
            RemoveCardSlot();
            Dirty();
            InGameText.Instance?.ShowText($"卡槽数量: {selectPlantHeads.Count}", 1.5f, -400f);
        }
        GameAPP.PlaySound(19);
    }
    private void OpenFullStats(RuntimeNodeUI style)
    {
        Transform host = menu != null ? menu.transform : transform;
        var fields = new List<NumberField>();
        if (advancedCard != null && isEditingZombie)
        {
            var zt = advancedCard.theZombieType;
            var zd = GetOrCreateZombieData(zt);
            if (zd == null) return;
            AddNumber(fields, "最大生命", zd.theMaxHealth, true, v => zd.theMaxHealth = Math.Max(1, (int)v), () => UpdateZombieCardsText(zt), 1f);
            AddNumber(fields, "攻击伤害", zd.theAttackDamage, true, v => zd.theAttackDamage = Math.Max(0, (int)v), () => UpdateZombieCardsText(zt), 0f);
            AddNumber(fields, "移动倍率", zd.theSpeed, false, v => zd.theSpeed = Mathf.Max(0.1f, v), () => UpdateZombieCardsText(zt), 0.1f);
            var level = menu?.LevelData;
            if (level == null) return;
            level.zombieStatOverrides ??= new List<CustomZombieStats>();
            var stats = level.zombieStatOverrides.Find(entry => entry != null && entry.theZombieType == zt)
                ?? new CustomZombieStats(zt, ZombieDataManager.GetZombieData(zt));
            void SaveExtra()
            {
                if (!level.zombieStatOverrides.Contains(stats)) level.zombieStatOverrides.Add(stats);
            }
            AddNumber(fields, "第一饰品生命", stats.theFirstArmorMaxHealth, true, v => stats.theFirstArmorMaxHealth = (int)v, SaveExtra);
            AddNumber(fields, "第二饰品生命", stats.theSecondArmorMaxHealth, true, v => stats.theSecondArmorMaxHealth = (int)v, SaveExtra);
            AddNumber(fields, "阳光花费", stats.cost, true, v => stats.cost = (int)v, SaveExtra);
            AddNumber(fields, "出怪等级", stats.summonLevel, true, v => stats.summonLevel = (int)v, SaveExtra);
            AddNumber(fields, "出怪权重", stats.summonWeight, true, v => stats.summonWeight = (int)v, SaveExtra);
            AddNumber(fields, "护甲", stats.armor, false, v => stats.armor = v, SaveExtra);
            AddNumber(fields, "冷却时间", stats.cd, false, v => stats.cd = v, SaveExtra);
            EventDataEditorWindow.ShowNumbers(host, style, $"{TypeMgr.GetZombieName(zt)} 数值", fields);
        }
        else if (advancedCard != null)
        {
            var pt = advancedCard.thePlantType;
            var pd = tempPlantStats.TryGetValue(pt, out var cur) ? cur : PlantDataManager.GetPlantData((int)pt);
            void SavePlant(global::PlantData.PlantData_ next)
            {
                StorePlantStats(pt, next);
                UpdateAdvancedInfo(pt);
                UpdateCardsText(pt);
            }
            AddNumber(fields, "阳光花费", pd.cardPrice, true, v => { var x = tempPlantStats.TryGetValue(pt, out var c) ? c : pd; x.cardPrice = Mathf.Max(0f, v); SavePlant(x); }, () => {}, 0f);
            AddNumber(fields, "冷却时间", pd.coolDownTime, false, v => { var x = tempPlantStats.TryGetValue(pt, out var c) ? c : pd; x.coolDownTime = Mathf.Max(0f, v); SavePlant(x); }, () => {}, 0f);
            AddNumber(fields, "生命值", pd.plantHealth, true, v => { var x = tempPlantStats.TryGetValue(pt, out var c) ? c : pd; x.plantHealth = Mathf.Max(1f, v); SavePlant(x); }, () => {}, 1f);
            AddNumber(fields, "攻击力", pd.attackDamage, true, v => { var x = tempPlantStats.TryGetValue(pt, out var c) ? c : pd; x.attackDamage = Mathf.Max(0f, v); SavePlant(x); }, () => {}, 0f);
            AddNumber(fields, "攻击间隔", pd.attackInterval, false, v => { var x = tempPlantStats.TryGetValue(pt, out var c) ? c : pd; x.attackInterval = Mathf.Max(0f, v); SavePlant(x); }, () => {}, 0f);
            AddNumber(fields, "产阳间隔", pd.produceInterval, false, v => { var x = tempPlantStats.TryGetValue(pt, out var c) ? c : pd; x.produceInterval = Mathf.Max(0f, v); SavePlant(x); }, () => {}, 0f);
            EventDataEditorWindow.ShowNumbers(host, style, $"{Lawnf.GetName(pt)} 数值", fields);
        }
        else
        {
            SaveAdvancedModify();
        }
    }
    private void RemoveCardSlot()
    {
        if (selectPlantHeads == null || selectPlantHeads.Count <= 1) return;
        var last = selectPlantHeads[selectPlantHeads.Count - 1];
        selectPlantHeads.RemoveAt(selectPlantHeads.Count - 1);
        if (last != null) Destroy(last.gameObject);
    }
    private void RemoveExcessCardSlots()
    {
        if (selectPlantHeads == null) return;
        foreach (var head in selectPlantHeads)
        {
            if (head == null) continue;
            for (int i = head.childCount - 1; i >= 0; i--)
                RemoveSlotChild(head.GetChild(i));
        }
    }
    private void RemoveSlotChild(Transform child)
    {
        child.gameObject.SetActive(false);
        child.SetParent(null, false);
        if (Application.isPlaying) Destroy(child.gameObject);
        else DestroyImmediate(child.gameObject);
    }

    public void ResetAll()
    {
        tempPlantStats.Clear();
        tempZombieData.Clear();
        if (menu?.LevelData != null)
        {
            menu.LevelData.preSelectCards?.Clear();
            menu.LevelData.preSelectCards_zombie?.Clear();
            menu.LevelData.zombieDatas?.Clear();
            menu.LevelData.zombieStatOverrides?.Clear();
            menu.LevelData.plantStatOverrides?.Clear();
        }
        RemoveExcessCardSlots();
    }
    public void ResetCurrent()
    {
        if (advancedCard == null) return;
        if (isEditingZombie)
        {
            var zt = advancedCard.theZombieType;
            tempZombieData.Remove(zt);
            menu?.LevelData?.zombieStatOverrides?.RemoveAll(item => item != null && item.theZombieType == zt);
            menu?.LevelData?.zombieDatas?.RemoveAll(z => z != null && z.theZombieType == zt);
            UpdateAdvancedInfoZombie(zt);
            UpdateZombieCardsText(zt);
        }
        else
        {
            var pt = advancedCard.thePlantType;
            tempPlantStats.Remove(pt);
            menu?.LevelData?.plantStatOverrides?.RemoveAll(item => item != null && item.thePlantType == pt);
            UpdateAdvancedInfo(pt);
            UpdateCardsText(pt);
        }
    }
    private void SaveAdvancedModify()
    {
        if (advancedCard == null) return;
        if (isEditingZombie)
        {
            var zd = GetOrCreateZombieData(advancedCard.theZombieType);
            if (zd == null) return;
            if (costInput != null && int.TryParse(costInput.text, out int hp)) zd.theMaxHealth = Math.Max(1, hp);
            if (cdInput != null && TryParseFinite(cdInput.text, out float spd)) zd.theSpeed = Math.Max(0.1f, spd);
            UpdateZombieCardsText(advancedCard.theZombieType);
        }
        else
        {
            var pt = advancedCard.thePlantType;
            var pd = tempPlantStats.TryGetValue(pt, out var cur) ? cur : PlantDataManager.GetPlantData((int)pt);
            if (costInput != null && TryParseFinite(costInput.text, out float price)) pd.cardPrice = Math.Max(0f, price);
            if (cdInput != null && TryParseFinite(cdInput.text, out float cd)) pd.coolDownTime = Math.Max(0f, cd);
            StorePlantStats(pt, pd);
            UpdateCardsText(pt);
        }
        dirty = false;
    }
    private void StorePlantStats(PlantType type, global::PlantData.PlantData_ data)
    {
        var level = menu?.LevelData;
        if (level == null) return;
        tempPlantStats[type] = data;
        level.plantStatOverrides ??= new List<CustomPlantStats>();
        level.plantStatOverrides.RemoveAll(item => item != null && item.thePlantType == type);
        level.plantStatOverrides.Add(new CustomPlantStats
        {
            thePlantType = type, maxHealth = (int)data.plantHealth, cost = (int)data.cardPrice,
            cd = data.coolDownTime, attackDamage = (int)data.attackDamage,
            attackInterval = data.attackInterval, produceInterval = data.produceInterval
        });
    }

    private static bool TryParseFinite(string text, out float value)
    {
        return float.TryParse(text, out value) && !float.IsNaN(value) && !float.IsInfinity(value);
    }

    public void SaveModify()
    {
        SavePreSelectCards();
        SaveAdvancedModify();
    }
    private void SavePreSelectCards()
    {
        var sld = menu?.LevelData;
        if (sld == null || selectPlantHeads == null) return;
        sld.preSelectCards ??= new List<PlantType>();
        sld.preSelectCards_zombie ??= new List<ZombieType>();
        sld.preSelectCards.Clear();
        sld.preSelectCards_zombie.Clear();
        foreach (var head in selectPlantHeads)
        {
            if (head == null || head.childCount == 0) continue;
            var c = head.GetChild(0).GetComponent<TheCard>();
            if (c == null) continue;
            if (c.isZombieCard) sld.preSelectCards_zombie.Add(c.theZombieType);
            else sld.preSelectCards.Add(c.thePlantType);
        }
    }
    private void TryAddToPreSelect(TheCard sampleCard, GameObject cardPrefab)
    {
        if (sampleCard == null || cardPrefab == null || selectPlantHeads == null) return;
        foreach (var head in selectPlantHeads)
        {
            if (head == null || head.childCount > 0) continue;
            CreatePreselectedCard(cardPrefab, head, sampleCard.isZombieCard,
                sampleCard.thePlantType, sampleCard.theZombieType);
            return;
        }
    }

    private void CreatePreselectedCard(GameObject prefab, RectTransform slot, bool isZombie, PlantType plant, ZombieType zombie)
    {
        var go = Instantiate(prefab, slot, false);
        if (!go.TryGetComponent<TheCard>(out var card))
        {
            RemoveSlotChild(go.transform);
            return;
        }

        card.isZombieCard = isZombie;
        card.thePlantType = plant;
        card.theZombieType = zombie;
        if (isZombie) card.SetIcon(zombie);
        else card.SetIcon(plant);
        card.SetBg();
        card.clickEvent ??= new UnityEvent<TheCard>();
        card.clickEvent.RemoveAllListeners();
        card.clickEvent.AddListener(_ => RemoveSlotChild(card.transform));
        go.SetActive(true);
    }

    public void UpdateAdvancedInfo(PlantType thePlantType)
    {
        isEditingZombie = false;
        advancedCard = cardsDic.TryGetValue(thePlantType, out var list)
            ? list?.Find(card => card != null) : null;
        var pd = tempPlantStats.TryGetValue(thePlantType, out var cur) ? cur : PlantDataManager.GetPlantData((int)thePlantType);
        if (nameText != null) nameText.text = Lawnf.GetName(thePlantType);
        if (costInput != null) costInput.SetTextWithoutNotify(((int)pd.cardPrice).ToString());
        if (cdInput != null) cdInput.SetTextWithoutNotify(pd.coolDownTime.ToString("0.##"));
        if (advancedContainer != null) advancedContainer.SetActive(advancedMode);
    }
    public void UpdateAdvancedInfoZombie(ZombieType theZombieType)
    {
        isEditingZombie = true;
        advancedCard = zombieCardsDic.TryGetValue(theZombieType, out var list)
            ? list?.Find(card => card != null) : null;
        var zd = GetTempZombieData(theZombieType);
        if (nameText != null) nameText.text = TypeMgr.GetZombieName(theZombieType);
        if (costInput != null) costInput.SetTextWithoutNotify(zd.theMaxHealth.ToString());
        if (cdInput != null) cdInput.SetTextWithoutNotify(zd.theSpeed.ToString("0.##"));
        if (advancedContainer != null) advancedContainer.SetActive(advancedMode);
    }
    private void UpdateCardsText(PlantType thePlantType)
    {
        var pd = tempPlantStats.TryGetValue(thePlantType, out var cur) ? cur : PlantDataManager.GetPlantData((int)thePlantType);
        if (cardsDic.TryGetValue(thePlantType, out var list) && list != null)
        {
            foreach (var c in list)
            {
                if (c != null && c.costText != null) c.costText.text = ((int)pd.cardPrice).ToString();
            }
        }
    }
    private void UpdateZombieCardsText(ZombieType theZombieType)
    {
        var zd = GetTempZombieData(theZombieType);
        if (zombieCardsDic.TryGetValue(theZombieType, out var list) && list != null)
        {
            foreach (var c in list)
            {
                if (c != null && c.costText != null) c.costText.text = zd.theMaxHealth.ToString();
            }
        }
    }
}
