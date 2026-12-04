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

public class CustomLevelShower : MonoBehaviour
{
    public GameObject levelWindowPrefab;
    public GameObject gridPrefab;
    [SerializeField]
    private List<Transform> pages = new List<Transform>();

    public CustomLevelShower()
    {
    }
    private void Awake()
    {
        Show();
    }
    private void Show()
    {
        if (levelWindowPrefab == null || pages == null || pages.Count == 0) return;
        levelWindowPrefab.SetActive(false);
        LevelManager.Active();
        var list = LevelManager.GetAllDynamicLevels() ?? new List<CustomLevelData>();
        Transform targetPage = pages[0];
        if (targetPage == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            var cl = list[i];
            if (cl == null) continue;
            int pIdx = Mathf.Clamp(i / 12, 0, pages.Count - 1);
            Transform parent = pages[pIdx] != null ? pages[pIdx] : targetPage;
            var go = Instantiate(levelWindowPrefab, parent, false);
            go.SetActive(true);
            var btn = go.GetComponent<CustomButton_enterGame>();
            if (btn != null)
            {
                btn.levelData = cl;
                btn._levelData = cl;
                btn.serializedLevel = cl.SerializedLevelData;
                btn.Init(string.IsNullOrEmpty(cl.Name) ? $"关卡 {cl.LevelNumber}" : cl.Name, PlantType.Peashooter);
            }
        }
    }
}
