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

public class DamMenu : BaseMenu, IDragHandler, IEventSystemHandler
{
    public static DamMenu Instance;
    public GameObject DamClip;
    public ScrollRect myScrollRect;
    public RectTransform damLayout;
    public Transform axis;
    public bool autoUpdate;
    public Queue<GameObject> dams;

    public DamMenu()
    {
    }
    protected override void Awake()
    {
        Instance = this;
    }
    public async void CreateDam(string name, string text)
    {
        if (DamClip == null || damLayout == null) return;
        if (dams == null) dams = new Queue<GameObject>();
        var item = Instantiate(DamClip, damLayout, false);
        item.SetActive(true);
        var tmp = item.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null) tmp.text = string.IsNullOrEmpty(name) ? (text ?? string.Empty) : $"{name}：{text}";
        dams.Enqueue(item);
        while (dams.Count > 50)
        {
            var old = dams.Dequeue();
            if (old != null) Destroy(old);
        }
        try
        {
            await UniTask.Yield(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
        }
        catch { return; }
        if (autoUpdate && myScrollRect != null) myScrollRect.verticalNormalizedPosition = 0f;
    }
    public virtual void OnDrag(PointerEventData eventData)
    {
        Camera cam = Camera.main;
        Vector3 world = cam != null ? cam.ScreenToWorldPoint(Input.mousePosition) : Input.mousePosition;
        transform.position = new Vector3(world.x, world.y, transform.position.z);
    }
    private void Update()
    {
    }
}
