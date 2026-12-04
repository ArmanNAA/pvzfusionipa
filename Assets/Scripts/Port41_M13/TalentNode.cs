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

public class TalentNode : TheButton
{
    public TalentData data;
    public TextMeshProUGUI nametextMesh;
    public Image icon;
    public Image _lock;
    public GameObject trophy;
    public bool locked;
    [Header("编辑器")]
    public TalentLayout talentLayout;
    public GameObject parentLine;
    public TalentNode requireTalents;
    public List<TalentNode> childTalents = new List<TalentNode>();
    public int layer;
    public int id;

    public TalentType TalentType => (TalentType)id;

    public TalentNode()
    {
    }
    private void Awake()
    {
        if (nametextMesh == null)
        {
            var textNode = transform.Find("Text") ?? transform.Find("Name");
            nametextMesh = textNode != null ? textNode.GetComponent<TextMeshProUGUI>() : null;
            if (nametextMesh == null)
            {
                nametextMesh = GetComponentInChildren<TextMeshProUGUI>(true);
            }
        }
        if (icon == null) icon = transform.Find("Icon")?.GetComponent<Image>();
        if (_lock == null) _lock = (transform.Find("Lock") ?? transform.Find("lock"))?.GetComponent<Image>();
        if (trophy == null) trophy = transform.Find("Trophy")?.gameObject;
        if (image == null)
        {
            image = GetComponent<Image>()
                ?? transform.Find("Background")?.GetComponent<Image>()
                ?? icon
                ?? GetComponentInChildren<Image>(true);
        }
        foreach (var graphic in GetComponentsInChildren<Graphic>(true))
        {
            if (graphic != null) graphic.raycastTarget = (graphic == image);
        }
        theEvent ??= new UnityEvent();
        theEvent.AddListener(PurchaseFromTouch);
    }
    public void ChangeCardSprite(PlantType thePlantType)
    {
        if (icon == null) return;
        var p = GameAPP.prePlantPrefab[(int)thePlantType] ?? GameAPP.plantPrefab[(int)thePlantType];
        var sr = p != null ? p.GetComponent<SpriteRenderer>() : null;
        if (sr != null) icon.sprite = sr.sprite;
    }
    public void CheckLock()
    {
        var progress = AdvantureConfig.data;
        bool missingParent = requireTalents != null
            && progress?.talents?.Contains(requireTalents.TalentType) != true;
        bool missingLevel = data != null && (int)data.needLevel > 0
            && progress?.levelCompleted?.Contains(data.needLevel) != true
            && progress?.levelCompletedHard?.Contains(data.needLevel) != true;
        locked = missingParent || missingLevel;
        if (_lock != null) _lock.gameObject.SetActive(locked);
    }
    private List<TalentNode> GetAllChildNodes(IEnumerable<TalentNode> childTalents)
    {
        var result = new List<TalentNode>();
        if (childTalents == null) return result;
        var visited = new HashSet<TalentNode>();
        var stack = new Stack<TalentNode>(childTalents.Where(n => n != null));
        while (stack.Count > 0)
        {
            var cur = stack.Pop();
            if (!visited.Add(cur)) continue;
            result.Add(cur);
            if (cur.childTalents != null)
            {
                foreach (var ch in cur.childTalents)
                {
                    if (ch != null && !visited.Contains(ch)) stack.Push(ch);
                }
            }
        }
        return result;
    }
    public void Init() => CheckLock();
    public void Lock()
    {
        locked = true;
        if (_lock != null) _lock.gameObject.SetActive(true);
    }
    private void OnDestroy()
    {
        ClearHint();
    }
    private void PurchaseFromTouch()
    {
        if (!UIModalInput.CanReceive(this) || GetComponentInParent<M13ZoomCanvas>()?.CanSelect == false) return;
        var ad = AdvantureConfig.data;
        if (ad == null) return;
        if (ad.talents != null && ad.talents.Contains(TalentType))
        {
            if (UIResourcesLoader.Push<ConfirmMenu>(UIType.ConfirmMenu, out var cm) == null) return;
            cm.SetTitle("确定退回该星辉天赋（含后续子节点）吗？");
            if (cm.activeButton != null)
            {
                cm.activeButton.clickEvent ??= new UnityEvent();
                cm.activeButton.clickEvent.AddListener(() =>
                {
                    RefundFromPointer();
                    cm.PopMenu();
                });
            }
            return;
        }

        CheckLock();
        if (locked)
        {
            InGameText.Instance?.ShowText("前置天赋未解锁！", 2f, -400f);
            GameAPP.PlaySound(26);
            return;
        }
        int cost = data != null ? Mathf.Max(0, data.cost) : 1;
        if (ad.RestStar < cost)
        {
            InGameText.Instance?.ShowText($"星辉点数不足（需要 {cost}）", 2.5f, -400f);
            GameAPP.PlaySound(26);
            return;
        }
        ad.GetTalent(TalentType);
        if (trophy != null) trophy.SetActive(true);
        foreach (var ch in GetAllChildNodes(childTalents)) ch?.CheckLock();
        AdvantureStarMenu.Instance?.UpdateStarText();
        SaveInfo.Instance?.SavePlayerData();
        GameAPP.PlaySound(5);
    }
    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData);
        if (locked || eventData == null || eventData.button != PointerEventData.InputButton.Right) return;
        if (!UIModalInput.CanReceive(this) || GetComponentInParent<M13ZoomCanvas>()?.CanSelect == false) return;
        RefundFromPointer();
    }

    private void RefundFromPointer()
    {
        var ad = AdvantureConfig.data;
        if (ad == null || ad.talents == null || !ad.talents.Contains(TalentType)) return;
        foreach (var child in GetAllChildNodes(childTalents))
        {
            if (child == null) continue;
            ad.RemoveTalent(child.TalentType);
            child.Lock();
            if (child.trophy != null) child.trophy.SetActive(false);
        }
        ad.RemoveTalent(TalentType);
        if (trophy != null) trophy.SetActive(false);
        CheckLock();
        AdvantureStarMenu.Instance?.UpdateStarText();
        SaveInfo.Instance?.SavePlayerData();
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        if (data != null)
        {
            string title = string.IsNullOrEmpty(data.name) ? TalentType.ToString() : data.name;
            string owned = AdvantureConfig.data?.talents != null && AdvantureConfig.data.talents.Contains(TalentType) ? "【已点亮】" : $"消耗星辉：{Mathf.Max(1, data.cost)}";
            InGameText.Instance?.ShowText($"{title}（{owned}）\n{data.description}", 6f, -400f);
        }
    }
    public override void OnPointerExit(PointerEventData eventData)
    {
        base.OnPointerExit(eventData);
        ClearHint();
    }

    private static void ClearHint()
    {
        var hint = InGameText.Instance;
        if (hint != null) hint.TimeOver();
    }
}
