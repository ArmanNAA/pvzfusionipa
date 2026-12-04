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

public class BaseWindow : UIButton
{
    public Transform axis;
    public TextMeshProUGUI title;
    public TextMeshProUGUI introduce;
    public GameObject show;
    public Action onAnimOver;
    protected Animator anim;
    public Image frameImage;
    private CancellationTokenSource CancellationTokenSource;

    public BaseWindow()
    {
    }
    protected virtual void Awake()
    {
        anim = GetComponent<Animator>();
        axis ??= transform.Find("Images/Axis");
        frameImage ??= transform.Find("Images/Frame")?.GetComponent<Image>() ?? GetComponent<Image>();
    }
    public virtual void OnAnimOver()
    {
        GetComponentInParent<UISafeAreaAdapter>()?.InvalidateLayout();
        onAnimOver?.Invoke();
    }
    public GameObject ResetPlant(PlantType thePlantType) => SetPlant(thePlantType);
    public void SetDescription(string text)
    {
        if (introduce == null) return;
        introduce.text = text ?? string.Empty;
        introduce.enableAutoSizing = true;
        introduce.fontSizeMin = Mathf.Min(22f, introduce.fontSize);
        introduce.fontSizeMax = introduce.fontSize;
        introduce.enableWordWrapping = true;
    }
    public void SetImage(Quality frameType)
    {
        if (frameImage == null) return;
        Sprite s = Resources.Load<Sprite>($"ui/img_almanac/Frame_{frameType}");
        if (s != null) frameImage.sprite = s;
        frameImage.color = frameType switch
        {
            Quality.silver => new Color(0.85f, 0.90f, 1.00f, 1f),
            Quality.gold => new Color(1.00f, 0.88f, 0.45f, 1f),
            Quality.diamond => new Color(0.55f, 0.92f, 1.00f, 1f),
            Quality.curse => new Color(0.75f, 0.45f, 0.95f, 1f),
            Quality.iridescent => new Color(0.95f, 0.72f, 1.00f, 1f),
            Quality.supremeRed => new Color(1.00f, 0.45f, 0.45f, 1f),
            _ => Color.white
        };
    }
    public GameObject SetPlant(PlantType thePlantType)
    {
        var portrait = Round17MenuBindings.GetPlantPortrait((int)thePlantType, 0, composite: true);
        SetPreviewSprite(portrait);
        return portrait != null ? PortraitParent.Find("PreviewImage")?.gameObject : null;
    }
    protected void SetChoiceTitle(string value)
    {
        if (title == null && introduce != null)
        {
            var heading = EvolutionCardPanel.MakeRect("Choice title", introduce.rectTransform);
            heading.anchorMin = new Vector2(0f, 1f);
            heading.anchorMax = Vector2.one;
            heading.offsetMin = new Vector2(0f, -42f);
            heading.offsetMax = Vector2.zero;
            title = EvolutionCardPanel.MakeText(heading, value, 38f, introduce.color, TextAlignmentOptions.TopLeft);
            title.font = introduce.font;
            title.fontSharedMaterial = introduce.fontSharedMaterial;
            title.fontSizeMin = 21f;
            title.enableWordWrapping = false;
            Vector4 insets = introduce.margin;
            insets.y += 46f;
            introduce.margin = insets;
        }
        if (title != null) title.text = value;
    }

    public void SetPreviewSprite(Sprite sprite)
    {
        var preview = ClearPortrait();
        if (sprite == null) return;

        Transform parent = PortraitParent;
        if (preview == null)
        {
            var child = new GameObject("PreviewImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            child.transform.SetParent(parent, false);
            preview = child.GetComponent<Image>();
        }
        var rect = preview.rectTransform;
        rect.gameObject.layer = gameObject.layer;
        rect.SetAsLastSibling();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(180f, 150f);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        // Background marks the opening in the frame. Its center is (-10, 9) in the authored Axis.
        rect.anchoredPosition3D = PortraitBackground is RectTransform background && parent is RectTransform anchor
            ? (Vector2)anchor.InverseTransformPoint(background.TransformPoint(background.rect.center)) - anchor.rect.center
            : Vector2.zero;
        preview.preserveAspect = true;
        preview.raycastTarget = false;
        preview.color = Color.white;
        preview.sprite = sprite;
        preview.enabled = true;
        preview.gameObject.SetActive(true);
    }

    private Transform PortraitParent => axis != null ? axis : transform;
    private Transform PortraitBackground => transform.Find("Images/Background") ?? axis?.parent?.Find("Background");

    private Image ClearPortrait()
    {
        axis ??= transform.Find("Images/Axis");
        Transform parent = PortraitParent;
        var preview = parent.Find("PreviewImage")?.GetComponent<Image>();
        if (preview == null || show != preview.gameObject) RemovePortraitObject(show);
        show = null;
        RemovePortraitObject(PortraitBackground?.Find("Almanac portrait")?.gameObject);
        RemovePortraitObject(parent.Find("Almanac portrait")?.gameObject);
        if (preview != null)
        {
            preview.enabled = false;
            preview.sprite = null;
        }
        return preview;
    }

    private static void RemovePortraitObject(GameObject portrait)
    {
        if (portrait == null) return;
        if (Application.isPlaying)
        {
            portrait.SetActive(false);
            Destroy(portrait);
        }
        else DestroyImmediate(portrait);
    }

    public void SetZombie(ZombieType theZombieType, float scale = 1)
    {
        var portrait = Round17MenuBindings.GetZombiePortrait((int)theZombieType)
            ?? EvolutionZombieIndex.GetPortrait((int)theZombieType);
        SetPreviewSprite(portrait);
        if (portrait != null && PortraitParent.Find("PreviewImage") is RectTransform preview)
            preview.localScale = Vector3.one * Mathf.Max(0.1f, scale);
    }
    private async void ShaderUpdate(Material mt, CancellationTokenSource cancellationTokenSource)
    {
        if (mt == null || cancellationTokenSource == null) return;
        var token = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationTokenSource.Token,
            this.GetCancellationTokenOnDestroy()).Token;
        while (!token.IsCancellationRequested && mt != null)
        {
            mt.SetFloat("_UnscaledTime", Time.unscaledTime);
            try { await UniTask.Yield(PlayerLoopTiming.Update, token); }
            catch { return; }
        }
    }
    private async void ShaderUpdate2(Material mt, CancellationTokenSource cancellationTokenSource)
    {
        if (mt == null || cancellationTokenSource == null) return;
        var token = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationTokenSource.Token,
            this.GetCancellationTokenOnDestroy()).Token;
        while (!token.IsCancellationRequested && mt != null)
        {
            mt.SetFloat("_Progress", Mathf.PingPong(Time.unscaledTime * 0.5f, 1f));
            try { await UniTask.Yield(PlayerLoopTiming.Update, token); }
            catch { return; }
        }
    }
}
