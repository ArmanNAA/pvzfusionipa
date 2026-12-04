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

public class AlmanacCardUI : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerClickHandler, IPointerDownHandler, IPointerExitHandler
{
    private PlantType _plantType;
    private ZombieType _zombieType;
    public PlantType realType;
    [Header("引用")]
    public AlmanacSecondMenu menu;
    public Image image;
    public Image shadowMask;
    public TextMeshProUGUI cost;
    public Image background;
    public Sprite originalSprite;
    public Sprite selectedSprite;
    private bool originalSpriteCaptured;
    private Sprite originalPortrait;
    private Vector2 originalImageSize;
    private Vector2 originalImagePos;
    internal Action<AlmanacCardUI> onAlternateClick;
    public Action<AlmanacCardUI> onClick;
    public Action<AlmanacCardUI> onMouseDown;

    public PlantType PlantType
    {
        get => _plantType;
        set
        {
            _plantType = value;
            realType = value;
            bool unlocked = EvolutionCardIndex.IsKnownInAlmanac((int)value);
            ChangeSprite(value);
            if (shadowMask != null) shadowMask.enabled = !unlocked;
            if (cost != null)
            {
                var pd = PlantDataManager.GetPlantData((int)value);
                cost.text = pd.cardPrice > 0f ? ((int)pd.cardPrice).ToString() : string.Empty;
            }
        }
    }
    public ZombieType ZombieType
    {
        get => _zombieType;
        set
        {
            _zombieType = value;
            ChangeSprite(value);
            if (shadowMask != null) shadowMask.enabled = false;
            if (cost != null) cost.text = ((int)value).ToString();
        }
    }

    public AlmanacCardUI()
    {
    }
    private void Awake()
    {
        CaptureOriginalSprite();
    }
private void CaptureOriginalSprite()
    {
        if (originalSpriteCaptured) return;
        originalSpriteCaptured = true;
        if (image != null)
        {
            originalPortrait = image.sprite;
            originalImageSize = image.rectTransform.sizeDelta;
            originalImagePos = image.rectTransform.anchoredPosition;
        }
        if (background != null && originalSprite == null) originalSprite = background.sprite;
    }
private void ChangeSprite(ZombieType theZombieType)
    {
        CaptureOriginalSprite();
        Sprite s = GameAPP.resourcesManager?.GetZombieSprite(theZombieType)
            ?? EvolutionZombieIndex.GetPortrait((int)theZombieType);
        if (image != null)
        {
            image.rectTransform.anchoredPosition = new Vector2(0f, 10f);
            image.rectTransform.sizeDelta = new Vector2(82f, 92f);
            image.rectTransform.localScale = Vector3.one;
        }
        ChangeSprite(s);
    }
private void ChangeSprite(PlantType thePlantType)
    {
        CaptureOriginalSprite();
        RestorePlantImageLayout();
        ChangeSprite(Round17MenuBindings.GetPlantPortrait((int)thePlantType));
    }
private void RestorePlantImageLayout()
    {
        if (image != null && originalSpriteCaptured && originalImageSize.sqrMagnitude > 0f)
        {
            image.rectTransform.sizeDelta = originalImageSize;
            image.rectTransform.anchoredPosition = originalImagePos;
        }
    }
private void ChangeSprite(Sprite sprite)
    {
        if (image == null) return;
        if (sprite != null)
        {
            image.sprite = sprite;
            image.preserveAspect = true;
            image.enabled = true;
        }
        else
        {
            image.sprite = originalPortrait;
            image.enabled = originalPortrait != null;
        }
    }
public void FakeHide()
    {
        enabled = false;
        foreach (Transform ch in transform)
            if (ch != null) ch.gameObject.SetActive(false);
        if (image != null) image.enabled = false;
    }
public virtual void OnPointerClick(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || !UIModalInput.CanReceive(this)) return;
        if (eventData?.button == PointerEventData.InputButton.Right && onAlternateClick != null)
        {
            onAlternateClick(this);
            return;
        }
        if (eventData == null || eventData.button == PointerEventData.InputButton.Left)
            onClick?.Invoke(this);
    }
                    public virtual void OnPointerDown(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || !UIModalInput.CanReceive(this) || onAlternateClick != null
            || (eventData != null && eventData.button != PointerEventData.InputButton.Left)) return;
        GameAPP.PlaySound(19);
        CursorChange.SetDefaultCursor();
        onMouseDown?.Invoke(this);
        if (menu is AlmanacPlantMenu pm)
        {
            pm.SelectCard(this);
        }
        else if (menu is AlmanacZombieMenu zm)
        {
            zm.SelectCard(this);
        }
    }
public virtual void OnPointerEnter(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || !UIModalInput.CanReceive(this)) return;
        if (background != null && selectedSprite != null)
            background.sprite = selectedSprite;
        CursorChange.SetClickCursor();
    }
    public virtual void OnPointerExit(PointerEventData eventData)
    {
        RestoreBackground();
        CursorChange.SetDefaultCursor();
    }

    private void OnDisable() => RestoreBackground();

    private void RestoreBackground()
    {
        if (background != null && originalSprite != null)
            background.sprite = originalSprite;
    }
public void SetPlantForDisplay(PlantType plantType, Sprite portrait, bool unlocked)
    {
        CaptureOriginalSprite();
        RestorePlantImageLayout();
        _plantType = plantType;
        realType = plantType;
        if (portrait != null) ChangeSprite(portrait);
        else ChangeSprite(plantType);
        if (shadowMask != null) shadowMask.enabled = !unlocked;
    }
public void UnHide()
    {
        enabled = true;
        foreach (Transform ch in transform)
            if (ch != null) ch.gameObject.SetActive(true);
        if (image != null) image.enabled = true;
    }
}
