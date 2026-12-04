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

public class AlmanacBuffMenu : AlmanacSecondMenu
{
    public struct CardInfo
    {
    public object buff;
    public string description;
    public PlantType plantType;
    public ZombieType zombieType;
    public bool isZombie;
    
    }

    public static bool lookBuff;
    [Header("预制体")]
    public GameObject cardPrefab;
    [Header("UI引用")]
    public RectTransform axis;
    public RectTransform axis2;
    public TextMeshProUGUI buffTitle;
    public TextMeshProUGUI buffDescription;
    public Image windowBackground;
    [Header("背景展示")]
    public Sprite day;
    public Sprite night;
    public Sprite pool;
    [Header("按钮绑定")]
    public UIButton allBuff;
    public UIButton weakUltiBuff;
    public UIButton strongUltiBuff;
    public UIButton generalBuff;
    public UIButton randomBuff;
    public UIButton zombieBuff;
    public UIButton curseBuff;
    public UIButton comboBuff;
    public UIButton tinyBuff;
    public UIButton shootingBuff;
    private List<AlmanacCardUI> weakUltiBuffs = new List<AlmanacCardUI>();
    private List<AlmanacCardUI> strongUltiBuffs = new List<AlmanacCardUI>();
    private List<AlmanacCardUI> generalBuffs = new List<AlmanacCardUI>();
    private List<AlmanacCardUI> randomBuffs = new List<AlmanacCardUI>();
    private List<AlmanacCardUI> zombieBuffs = new List<AlmanacCardUI>();
    private List<AlmanacCardUI> curseBuffs = new List<AlmanacCardUI>();
    private List<AlmanacCardUI> comboBuffs = new List<AlmanacCardUI>();
    private List<AlmanacCardUI> tinyBuffs = new List<AlmanacCardUI>();
    private List<AlmanacCardUI> shootingBuffs = new List<AlmanacCardUI>();
    private Sprite initialBackground;
    public readonly Dictionary<AlmanacCardUI, CardInfo> cardInfos = new Dictionary<AlmanacCardUI, CardInfo>();
    private bool inited;
    public bool editMode;
    public UIButton toolButton;
    private AlmanacCardUI current;

    public AlmanacBuffMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        initialBackground = windowBackground != null ? windowBackground.sprite : null;
        InitMenu();
    }
private void BindingButton()
    {
        void Bind(UIButton btn, Action act)
        {
            if (btn == null) return;
            btn.clickEvent ??= new UnityEvent();
            btn.clickEvent.RemoveAllListeners();
            btn.clickEvent.AddListener(() => { GameAPP.PlaySound(19); act(); });
        }
        Bind(allBuff, () => ShowCategory(cards));
        Bind(weakUltiBuff, () => ShowCategory(weakUltiBuffs));
        Bind(strongUltiBuff, () => ShowCategory(strongUltiBuffs));
        Bind(generalBuff, () => ShowCategory(generalBuffs));
        Bind(randomBuff, () => ShowCategory(randomBuffs));
        Bind(zombieBuff, () => ShowCategory(zombieBuffs));
        Bind(curseBuff, () => ShowCategory(curseBuffs));
        Bind(comboBuff, () => ShowCategory(comboBuffs));
        Bind(tinyBuff, () => ShowCategory(tinyBuffs));
        Bind(shootingBuff, () => ShowCategory(shootingBuffs));
        if (toolButton != null)
        {
            toolButton.clickEvent ??= new UnityEvent();
            toolButton.clickEvent.RemoveAllListeners();
            toolButton.clickEvent.AddListener(() => OnToolClick(toolButton));
        }
    }
private void CreateCardUI(CardInfo cardInfo, List<AlmanacCardUI> listToAdd)
    {
        if (cardPrefab == null || basicCardContent == null) return;
        var go = Instantiate(cardPrefab, basicCardContent, false);
        var card = go.GetComponent<AlmanacCardUI>();
        if (card == null)
        {
            card = go.AddComponent<AlmanacCardUI>();
        }
        card.menu = this;
        if (cardInfo.isZombie)
            card.ZombieType = cardInfo.zombieType;
        else
            card.PlantType = cardInfo.plantType;
        card.onClick = c => OnCardClick(c, true);
        cardInfos[card] = cardInfo;
        cards.Add(card);
        listToAdd?.Add(card);
    }
private void InitCards()
    {
        if (inited) return;
        inited = true;
        var allAdv = TravelMgr.AdvBuffData != null ? TravelMgr.AdvBuffData.Keys.ToList() : Enum.GetValues(typeof(AdvBuff)).Cast<AdvBuff>().ToList();
        var remaining = new List<AdvBuff>(allAdv);
        InitComboBuffs(allAdv, remaining);
        InitTinyBuffs(allAdv, remaining);
        InitShootingBuffs(allAdv, remaining);
        InitWeakStrongUltiBuffs(remaining);
        InitCurseBuffs(remaining);
        InitRandomBuffs(remaining);
        InitGeneralBuffs(remaining);
        InitZombieBuffs();
        ShowCategory(cards);
    }
private void InitComboBuffs(IReadOnlyList<AdvBuff> allAdvBuffs, List<AdvBuff> advbuffs)
    {
        var tm = TravelMgr.Instance;
        for (int i = 0; i < allAdvBuffs.Count; i++)
        {
            var b = allAdvBuffs[i];
            string text = tm != null ? tm.GetText(b) : b.ToString();
            if (!text.Contains("连携") && !text.Contains("组合")) continue;
            var pt = TravelMgr.GetPlantTypeByAdvBuff(b);
            CreateCardUI(new CardInfo { buff = b, description = text, plantType = (int)pt >= 0 ? pt : PlantType.Peashooter }, comboBuffs);
            advbuffs.Remove(b);
        }
    }
private void InitCurseBuffs(List<AdvBuff> advbuffs)
    {
        var tm = TravelMgr.Instance;
        var list = new List<AdvBuff>(advbuffs);
        for (int i = 0; i < list.Count; i++)
        {
            var b = list[i];
            if (!TravelMgr.IsCurseBuff(b)) continue;
            string text = tm != null ? tm.GetText(b) : b.ToString();
            var pt = TravelMgr.GetPlantTypeByAdvBuff(b);
            CreateCardUI(new CardInfo { buff = b, description = text, plantType = (int)pt >= 0 ? pt : PlantType.DoomShroom }, curseBuffs);
            advbuffs.Remove(b);
        }
    }
private void InitGeneralBuffs(List<AdvBuff> advbuffs)
    {
        var tm = TravelMgr.Instance;
        for (int i = 0; i < advbuffs.Count; i++)
        {
            var b = advbuffs[i];
            string text = tm != null ? tm.GetText(b) : b.ToString();
            var pt = TravelMgr.GetPlantTypeByAdvBuff(b);
            CreateCardUI(new CardInfo { buff = b, description = text, plantType = (int)pt >= 0 ? pt : PlantType.SunFlower }, generalBuffs);
        }
    }
private void InitMenu()
    {
        UseCardScroll();
        InitCards();
        BindingButton();
    }
private void InitRandomBuffs(List<AdvBuff> advbuffs)
    {
        var tm = TravelMgr.Instance;
        var list = new List<AdvBuff>(advbuffs);
        for (int i = 0; i < list.Count; i++)
        {
            var b = list[i];
            if (!TravelMgr.IsRandomBuff(b)) continue;
            string text = tm != null ? tm.GetText(b) : b.ToString();
            var pt = TravelMgr.GetPlantTypeByAdvBuff(b);
            CreateCardUI(new CardInfo { buff = b, description = text, plantType = (int)pt >= 0 ? pt : PlantType.Peashooter }, randomBuffs);
            advbuffs.Remove(b);
        }
    }
private void InitShootingBuffs(IReadOnlyList<AdvBuff> allAdvBuffs, List<AdvBuff> advbuffs)
    {
        var tm = TravelMgr.Instance;
        foreach (var b in allAdvBuffs)
        {
            string text = tm != null ? tm.GetText(b) : b.ToString();
            if (!text.Contains("射击") && !text.Contains("诸神")) continue;
            var pt = TravelMgr.GetPlantTypeByAdvBuff(b);
            CreateCardUI(new CardInfo { buff = b, description = text, plantType = (int)pt >= 0 ? pt : PlantType.Peashooter }, shootingBuffs);
            advbuffs.Remove(b);
        }
    }
private void InitTinyBuffs(IReadOnlyList<AdvBuff> allAdvBuffs, List<AdvBuff> advbuffs)
    {
        var tm = TravelMgr.Instance;
        foreach (var b in allAdvBuffs)
        {
            if (tm != null && tm.IsMini(b))
            {
                string text = tm.GetText(b);
                var pt = TravelMgr.GetPlantTypeByAdvBuff(b);
                CreateCardUI(new CardInfo { buff = b, description = text, plantType = (int)pt >= 0 ? pt : PlantType.SmallPuff }, tinyBuffs);
                advbuffs.Remove(b);
            }
        }
    }
private void InitWeakStrongUltiBuffs(List<AdvBuff> advbuffs)
    {
        var tm = TravelMgr.Instance;
        var ultis = Enum.GetValues(typeof(UltiBuff)).Cast<UltiBuff>().Distinct().ToList();
        for (int i = 0; i < ultis.Count; i++)
        {
            var u = ultis[i];
            string text = tm != null ? tm.GetText(u) : u.ToString();
            var pt = TravelMgr.GetPlantTypeByAdvBuff(u);
            bool strong = (int)u >= 100 || (i % 2 == 1);
            var targetList = strong ? strongUltiBuffs : weakUltiBuffs;
            CreateCardUI(new CardInfo { buff = u, description = text, plantType = (int)pt >= 0 ? pt : PlantType.Peashooter }, targetList);
        }
        var copy = new List<AdvBuff>(advbuffs);
        foreach (var b in copy)
        {
            if ((int)b >= 1000 && (int)b < 2000)
            {
                string text = tm != null ? tm.GetText(b) : b.ToString();
                var pt = TravelMgr.GetPlantTypeByAdvBuff(b);
                CreateCardUI(new CardInfo { buff = b, description = text, plantType = (int)pt >= 0 ? pt : PlantType.Peashooter }, strongUltiBuffs);
                advbuffs.Remove(b);
            }
        }
    }
private void InitZombieBuffs()
    {
        var tm = TravelMgr.Instance;
        foreach (TravelDebuff db in Enum.GetValues(typeof(TravelDebuff)))
        {
            string text = tm != null ? tm.GetText(db) : db.ToString();
            var type = TravelDictionary.debuffData.TryGetValue(db, out var info) ? info.Item2 : ZombieType.NormalZombie;
            CreateCardUI(new CardInfo { buff = db, description = text, zombieType = type, isZombie = true }, zombieBuffs);
        }
    }
private void OnCardClick(AlmanacCardUI card, bool playSound)
    {
        if (card == null || !cardInfos.TryGetValue(card, out var info)) return;
        current = card;
        if (playSound) GameAPP.PlaySound(19);
        if (info.isZombie) SetZombie(axis, info.zombieType);
        else SetPlant(axis, info.plantType);
        UpdateCurrent(card);
    }
    private void SetPreviewSprite(Transform anchor, Sprite sprite)
    {
        var parent = anchor as RectTransform ?? transform as RectTransform;
        if (parent != null && (sprite != null || parent.Find("Almanac portrait") != null))
            Round17MenuBindings.ShowPortrait(parent, sprite);
    }

    private void OnToolClick(UIButton button)
    {
        if (current == null || !current.gameObject.activeInHierarchy
            || !cardInfos.TryGetValue(current, out var info) || TravelMgr.Instance == null)
        {
            GameAPP.PlaySound(26);
            return;
        }
        var tm = TravelMgr.Instance;
        if (info.buff is TravelDebuff db && tm.RemoveDebuff(db))
        {
            InGameText.Instance?.ShowText($"已消除 {db}", 2.5f, -400f);
            GameAPP.PlaySound(14);
        }
        else if (info.buff is AdvBuff ab && tm.RemoveNormalBuff(ab))
        {
            InGameText.Instance?.ShowText($"已消除 {ab}", 2.5f, -400f);
            GameAPP.PlaySound(14);
        }
        UpdateCurrent(current);
    }
    private void SetPlant(Transform axis, PlantType thePlantType)
    {
        SetPreviewSprite(axis, Round17MenuBindings.GetPlantPortrait((int)thePlantType, 0, composite: true));
        if (windowBackground != null)
            windowBackground.sprite = TypeMgr.IsWaterPlant(thePlantType) && pool != null ? pool : (day != null ? day : windowBackground.sprite);
    }
private void SetText(object buff, TextMeshProUGUI text, bool have, int level = 1)
    {
        if (text == null || buff == null) return;
        string desc = TravelMgr.Instance != null ? TravelMgr.Instance.GetText(buff) : buff.ToString();
        string tag = have ? (level >= 2 ? " [已满级]" : " [已拥有]") : string.Empty;
        text.text = $"{desc}{tag}";
    }
    private void SetZombie(Transform axis, ZombieType theZombieType)
    {
        SetPreviewSprite(axis, Round17MenuBindings.GetZombiePortrait((int)theZombieType)
            ?? EvolutionZombieIndex.GetPortrait((int)theZombieType));
        if (windowBackground != null && night != null)
            windowBackground.sprite = night;
    }
private void UpdateCurrent(AlmanacCardUI card)
    {
        if (card == null || !cardInfos.TryGetValue(card, out var info)) return;
        var tm = TravelMgr.Instance;
        bool have = false;
        int lvl = 1;
        if (tm?.data != null)
        {
            if (info.buff is UltiBuff ub)
            {
                lvl = tm.data.GetBuffLevel(ub);
                have = lvl > 0;
            }
            else if (info.buff is AdvBuff ab)
            {
                have = tm.data.advBuffs != null && tm.data.advBuffs.Contains(ab);
            }
            else if (info.buff is TravelDebuff db)
            {
                have = tm.data.travelDebuffs != null && tm.data.travelDebuffs.Contains(db);
            }
        }
        if (buffTitle != null) buffTitle.text = Lawnf.Before(info.description, "：") is string s && !string.IsNullOrEmpty(s) ? s : info.buff?.ToString();
        SetText(info.buff, buffDescription, have, Mathf.Max(1, lvl));
    }

    private void ShowCategory(List<AlmanacCardUI> target)
    {
        var selected = target != null && target.Contains(current) ? current : target?.FirstOrDefault(card => card != null);
        foreach (var card in cards)
            if (card != null) card.gameObject.SetActive(target == cards || target != null && target.Contains(card));
        ResetCardScroll();
        if (toolButton != null) toolButton.Interactable = selected != null;
        if (selected != null)
        {
            OnCardClick(selected, false);
            return;
        }
        current = null;
        SetPreviewSprite(axis, null);
        if (windowBackground != null) windowBackground.sprite = initialBackground;
        if (buffTitle != null) buffTitle.text = string.Empty;
        if (buffDescription != null) buffDescription.text = string.Empty;
    }
}

