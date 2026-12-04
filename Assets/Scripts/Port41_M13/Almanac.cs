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

public class Almanac : BaseMenu
{
    public Transform plantAxis;
    public Transform zombieAxis;
    public GameObject plant;
    public GameObject zombie;
    public TextMeshProUGUI animButton;
    private bool alignPreviews;

    public void AnimSwitch()
    {
        GameAPP.config.disableMenuAnim = !GameAPP.config.disableMenuAnim;
        SetPreviewVisibility();
    }

    protected override void Awake()
    {
        base.Awake();
        Init();
        SetPreviewVisibility();
    }

    public void Init()
    {
        var canvas = GetComponentInParent<Canvas>();
        string layerName = canvas != null && !string.IsNullOrEmpty(canvas.sortingLayerName) && canvas.sortingLayerName != "Default"
            ? canvas.sortingLayerName
            : "up1";
        int order = canvas != null && layerName != "up1" ? Mathf.Max(20001, canvas.sortingOrder + 10) : 20001;

        if (plant == null && plantAxis != null)
        {
            plant = CreatePlant.SetPlantInAlmamac(plantAxis.position, 1);
            if (plant != null) MountPreview(plant, plantAxis, layerName, order);
        }
        if (zombie == null && zombieAxis != null)
        {
            zombie = CreateZombie.SetZombieInAlmanac(zombieAxis.position, (ZombieType)0);
            if (zombie != null) MountPreview(zombie, zombieAxis, layerName, order);
        }
        alignPreviews = true;
    }

    private static void MountPreview(GameObject preview, Transform axis, string layerName, int order)
    {
        // Keep the idle rig's motion below an independent UI anchor. Imported
        // clips animate root positions, so reparenting the rig alone isn't enough.
        var stand = new GameObject("Preview stand").transform;
        stand.SetParent(axis, false);
        preview.transform.SetParent(stand, true);
        if (!preview.TryGetComponent<SortingGroup>(out var group))
            group = preview.AddComponent<SortingGroup>();
        group.sortingLayerName = layerName;
        group.sortingOrder = order;
        if (preview.TryGetComponent<Animator>(out var animator))
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
    }

    private void LateUpdate()
    {
        if (!alignPreviews) return;
        alignPreviews = false;
        AlignPreview(plant, plantAxis, transform.Find("PlantButton") as RectTransform);
        AlignPreview(zombie, zombieAxis, transform.Find("ZombieButton") as RectTransform);
    }

    private static void AlignPreview(GameObject preview, Transform axis, RectTransform button)
    {
        if (preview == null || axis == null || !preview.activeInHierarchy) return;
        var body = preview.GetComponentsInChildren<SpriteRenderer>()
            .Where(part => part.enabled && !part.forceRenderingOff && part.sprite != null
                && part.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) < 0).ToArray();
        if (body.Length == 0) return;
        var bounds = body[0].bounds;
        for (int i = 1; i < body.Length; i++) bounds.Encapsulate(body[i].bounds);
        var position = preview.transform.parent.position;
        Vector3 shift = axis.position - bounds.center;
        if (button != null)
        {
            var top = button.TransformPoint(new Vector3(button.rect.center.x, button.rect.yMax + 14f, 0f));
            shift.y = Mathf.Max(shift.y, top.y - bounds.min.y);
        }
        preview.transform.parent.position = position + new Vector3(shift.x, shift.y, 0f);
    }

    public override void OnHide()
    {
        base.OnHide();
        if (plant != null) plant.SetActive(false);
        if (zombie != null) zombie.SetActive(false);
    }

    public override void OnBackEnter()
    {
        base.OnBackEnter();
        SetPreviewVisibility();
    }

    private void SetPreviewVisibility()
    {
        bool show = !GameAPP.config.disableMenuAnim;
        alignPreviews = show;
        if (plantAxis != null) plantAxis.gameObject.SetActive(show);
        if (zombieAxis != null) zombieAxis.gameObject.SetActive(show);
        if (plant != null) plant.SetActive(show);
        if (zombie != null) zombie.SetActive(show);
        if (animButton != null) animButton.text = show ? "关闭动画" : "打开动画";
    }
}
