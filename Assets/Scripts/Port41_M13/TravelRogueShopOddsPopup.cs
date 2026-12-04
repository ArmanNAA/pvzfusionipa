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

public class TravelRogueShopOddsPopup : MonoBehaviour, IPointerClickHandler, IEventSystemHandler
{
    [SerializeField]
    private RectTransform panel;
    [SerializeField]
    private TextMeshProUGUI levelLabel;
    [SerializeField]
    private TextMeshProUGUI currentLabel;
    [SerializeField]
    private TextMeshProUGUI rulesLabel;
    [SerializeField]
    private TextMeshProUGUI[] plantRates;
    [SerializeField]
    private TextMeshProUGUI[] qualityRates;
    [SerializeField]
    private TheButton previousButton;
    [SerializeField]
    private TheButton nextButton;
    [SerializeField]
    private TheButton currentButton;
    [SerializeField]
    private TheButton closeButton;
    [SerializeField]
    private TheButton returnButton;
    private MultipleChoiceMenu3 ownerMenu;
    private TravelRogueManager manager;
    private int viewedLevel;
    private int inputRevision;
    private Canvas ownerCanvas;
    private readonly Dictionary<RectTransform, Vector2> buttonPositions = new Dictionary<RectTransform, Vector2>();

    public TravelRogueShopOddsPopup()
    {
    }
    private void Awake()
    {
        UIModalInput.Attach(gameObject);
        UISafeAreaAdapter.Attach(gameObject);
        BindButton(previousButton, () => SetLevel(viewedLevel - 1));
        BindButton(nextButton, () => SetLevel(viewedLevel + 1));
        BindButton(currentButton, () => SetLevel(TravelRogueManager.Run?.shopLevel ?? 1));
        BindButton(closeButton, Hide);
        if (returnButton != closeButton) BindButton(returnButton, Hide);
    }
    private void BindButton(TheButton button, UnityAction click)
    {
        if (button == null) return;
        button.theEvent ??= new UnityEvent();
        button.theEvent.AddListener(click);
        UISafeAreaAdapter.EnsureTouchTarget(button.HitGraphic);
    }
    public static TravelRogueShopOddsPopup Create(Transform parent)
    {
        var prefab = Resources.Load<GameObject>("ui/prefabs/ShopOddsPopup");
        if (prefab == null || parent == null) return null;
        var instance = Instantiate(prefab, parent, false);
        instance.SetActive(false);
        return instance.GetComponent<TravelRogueShopOddsPopup>();
    }
    public void Hide()
    {
        gameObject.SetActive(false);
        ReleaseOwner();
    }

    private void OnDestroy() => ReleaseOwner();

    private void ReleaseOwner()
    {
        var source = ownerMenu;
        ownerMenu = null;
        manager = null;
        if (source == null) return;
        source.SetInputBlocked(this, false);
        source.SetPreviewsHidden(this, false);
    }
    private void OnDisable()
    {
        foreach (var kv in buttonPositions)
        {
            if (kv.Key != null) kv.Key.anchoredPosition = kv.Value;
        }
        CursorChange.SetDefaultCursor();
        ReleaseOwner();
    }
    private void OnOwnerExit()
    {
        Hide();
    }
    public virtual void OnPointerClick(PointerEventData pointer)
    {
        if (pointer == null || pointer.button != PointerEventData.InputButton.Left
            || panel == null || !UIModalInput.CanReceive(this)) return;
        if (!RectTransformUtility.RectangleContainsScreenPoint(panel, pointer.position, pointer.pressEventCamera)) Hide();
    }
    private static string Percentage(float chance)
    {
        return chance.ToString("0.#%");
    }
    private void SetLevel(int level)
    {
        if (manager == null) return;
        viewedLevel = Mathf.Clamp(level, 1, 9);
        if (levelLabel != null) levelLabel.text = $"商店等级 {viewedLevel}";
        if (currentLabel != null) currentLabel.text = $"当前等级 {TravelRogueManager.Run?.shopLevel ?? 1}";
        BindRates(plantRates, manager.ShopPlantOdds(viewedLevel));
        BindRates(qualityRates, manager.ShopQualityOdds(viewedLevel));
    }
    private static void BindRates(TextMeshProUGUI[] labels, float[] values)
    {
        if (labels == null) return;
        for (int i = 0; i < labels.Length; i++)
            if (labels[i] != null) labels[i].text = i < values.Length ? Percentage(values[i]) : "—";
    }
    public void Show(TravelRogueManager owner, MultipleChoiceMenu3 sourceMenu)
    {
        if (owner == null || sourceMenu == null) return;
        if (ownerMenu != sourceMenu) ReleaseOwner();
        manager = owner;
        ownerMenu = sourceMenu;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        sourceMenu.SetInputBlocked(this, true);
        sourceMenu.SetPreviewsHidden(this, true);
        SetLevel(TravelRogueManager.Run?.shopLevel ?? 1);
    }
    private void Update()
    {
        if (ownerMenu == null || !ownerMenu.isActiveAndEnabled) Hide();
    }
}
