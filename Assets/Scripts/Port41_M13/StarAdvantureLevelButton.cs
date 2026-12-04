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

public class StarAdvantureLevelButton : UIButton
{
    public int level;
    public GameObject trophy;
    public bool mainLine;

    protected override void Start()
    {
        // The tile root has the authored hit surface. The Window and the
        // optional trophy are overlays and can extend outside that surface.
        if (TryGetComponent<Image>(out var tile))
        {
            image = tile;
            InGameHudControls.UseRootGraphic(gameObject);
        }
        base.Start();
        var id = (AdvantureLevel)level;
        bool unlocked = !mainLine || level <= 1 || (level - 1) % 12 == 0
            || AdvantureConfig.data?.levelCompleted?.Contains((AdvantureLevel)(level - 1)) == true;
        Interactable = unlocked && AdvantureConfig._levelStrategies.ContainsKey(id);
        if (!unlocked) gameObject.SetActive(false);
        if (trophy != null) trophy.SetActive(AdvantureConfig.data.levelCompleted.Contains(id));
        if (!Interactable || (clickEvent?.GetPersistentEventCount() ?? 0) != 0) return;
        clickEvent ??= new UnityEvent();
        clickEvent.AddListener(() => UIMgr.EnterGame((int)LevelType.StarAdvanture, level));
    }

        private void Awake()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (image == null) image = GetComponent<Image>();
        var id = (AdvantureLevel)level;
        bool completed = AdvantureConfig.data != null && AdvantureConfig.data.levelCompleted.Contains(id);
        if (trophy != null) trophy.SetActive(completed);
    }

        protected override void OnMouseUpAsButton()
    {
        if (UsesCanvasPointer || !isActiveAndEnabled || !Interactable || !UIModalInput.CanReceive(this)) return;
        if (BlackMask.Instance != null)
            BlackMask.Instance.Active(() => base.OnMouseUpAsButton());
        else
            base.OnMouseUpAsButton();
    }
}
