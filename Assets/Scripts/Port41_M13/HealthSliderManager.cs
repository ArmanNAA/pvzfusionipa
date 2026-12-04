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

public class HealthSliderManager : MonoBehaviour
{
    public static HealthSliderManager Instance;
    public List<BoardHealthSlider> sliders = new List<BoardHealthSlider>();
    public RectTransform content;

    public HealthSliderManager()
    {
    }
    private void Awake()
    {
        Instance = this;
    }
    private void Update()
    {
        bool enabled = GameAPP.config == null || GameAPP.config.enableBossHealthSlider;
        int visibleCount = 0;
        for (int i = 0; i < sliders.Count; i++)
        {
            var s = sliders[i];
            if (s == null) continue;
            if (enabled)
            {
                s.OnUpdate();
                if (s.gameObject.activeSelf) visibleCount++;
            }
            else if (s.gameObject.activeSelf)
            {
                s.gameObject.SetActive(false);
            }
        }
        if (content != null)
        {
            content.sizeDelta = new Vector2(content.sizeDelta.x, (visibleCount + 1) * 50f);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
