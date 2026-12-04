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

public class TheCard : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, IPointerDownHandler, IDragHandler, IDropHandler
{
    public UnityEvent<TheCard> clickEvent;
    public UnityEvent<TheCard> onDrag;
    public UnityEvent<TheCard> onEndDrag;
    public Image icon;
    public GameObject highLight;
    public GameObject shadow;
    public TextMeshProUGUI costText;
    public PlantType thePlantType;
    public ZombieType theZombieType;
    public bool isZombieCard;

    public TheCard()
    {
    }
    public virtual void OnDrag(PointerEventData eventData)
    {
        if (CanReceivePointer(eventData)) onDrag?.Invoke(this);
    }
    public virtual void OnDrop(PointerEventData eventData)
    {
        if (CanReceivePointer(eventData)) onEndDrag?.Invoke(this);
    }
    public virtual void OnPointerDown(PointerEventData eventData)
    {
        if (!CanReceivePointer(eventData)) return;
        GameAPP.PlaySound(19);
        clickEvent?.Invoke(this);
    }
    public virtual void OnPointerEnter(PointerEventData eventData)
    {
        if (highLight != null && isActiveAndEnabled && UIModalInput.CanReceive(this))
            highLight.SetActive(true);
    }
    public virtual void OnPointerExit(PointerEventData eventData)
    {
        if (highLight != null) highLight.SetActive(false);
    }
    protected bool CanReceivePointer(PointerEventData eventData) =>
        isActiveAndEnabled && UIModalInput.CanReceive(this)
        && (eventData == null || eventData.button == PointerEventData.InputButton.Left);

    private void OnDisable()
    {
        if (highLight != null) highLight.SetActive(false);
    }

    public void SetBg(CardBgType cardBgType)
    {
        if (TryGetComponent<Image>(out var bg) && GameAPP.resourcesManager != null)
        {
            var background = GameAPP.resourcesManager.GetCardBackground(cardBgType);
            if (background != null) bg.sprite = background;
        }
    }
    public void SetBg()
    {
        if (isZombieCard)
        {
            SetBg(CardBgType.Night);
            return;
        }
        CardBgType bg;
        switch (TreasureData.GetCardLevel(thePlantType))
        {
            case CardLevel.Green:
                bg = CardBgType.Default;
                break;
            case CardLevel.Blue:
                bg = CardBgType.Pool;
                break;
            case CardLevel.Purple:
                bg = CardBgType.Purple;
                break;
            case CardLevel.Gold:
                bg = CardBgType.Gold;
                break;
            case CardLevel.Red:
                bg = CardBgType.Red;
                break;
            default:
                bg = CardBgType.White;
                break;
        }
        SetBg(bg);
    }
    public void SetIcon(ZombieType type)
    {
        theZombieType = type;
        isZombieCard = true;
        if (icon == null) return;
        icon.sprite = GameAPP.resourcesManager?.GetZombieSprite(type) ?? EvolutionZombieIndex.GetPortrait((int)type);
        icon.enabled = icon.sprite != null;
        icon.preserveAspect = true;
    }
    public void SetIcon(PlantType type)
    {
        thePlantType = type;
        isZombieCard = false;
        Sprite s = Round17MenuBindings.GetPlantPortrait((int)type);
        if (s == null)
        {
            var preview = GameAPP.prePlantPrefab[(int)type] ?? GameAPP.plantPrefab[(int)type];
            var sr = preview != null ? preview.GetComponentInChildren<SpriteRenderer>(true) : null;
            if (sr != null) s = sr.sprite;
        }
        if (icon != null && s != null)
        {
            icon.sprite = s;
            icon.enabled = true;
            icon.preserveAspect = true;
        }
        if (costText != null && TryResolvePlantCost(type, out int price))
            costText.text = price.ToString();
    }
    private static bool TryResolvePlantCost(PlantType type, out int price)
    {
        if (CardUI.TryGetEvolutionStats((int)type, out price, out _))
            return true;
        if (TypeConfiguration.TryGetPlantAsset((int)type, out PlantDataAsset asset) && asset != null && asset.HasStats)
        {
            price = asset.Data.cost;
            return true;
        }
        var info = AlmanacDataLoader.GetPlantData(type);
        if (info != null && !string.IsNullOrEmpty(info.cost))
        {
            int idx = info.cost.IndexOf("花费", StringComparison.Ordinal);
            string segment = idx >= 0 ? info.cost.Substring(idx) : info.cost;
            int val = 0;
            bool inDigits = false;
            for (int i = 0; i < segment.Length; i++)
            {
                char ch = segment[i];
                if (ch >= '0' && ch <= '9')
                {
                    inDigits = true;
                    val = val * 10 + (ch - '0');
                }
                else if (inDigits)
                {
                    price = val;
                    return true;
                }
            }
            if (inDigits)
            {
                price = val;
                return true;
            }
        }
        price = 0;
        return false;
    }
    private void Start()
    {
        if (isZombieCard) SetIcon(theZombieType);
        else SetIcon(thePlantType);
    }
}
