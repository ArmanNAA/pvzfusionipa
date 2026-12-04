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

public class TowerWindowCheck : MonoBehaviour
{
    public Advanture_Btn level;
    public GameObject prize;

    public TowerWindowCheck()
    {
    }
    internal static bool IsUnlocked(int number)
    {
        var progress = TowerManager.Instance?.Data ?? EvolutionModeSaves.Current.LoadTower();
        return number >= 1 && number <= Mathf.Max(1, progress?.towerLevel ?? 1);
    }

    private void OnEnable()
    {
        if (level == null) return;
        if (!IsUnlocked(level.buttonNumber))
        {
            gameObject.SetActive(false);
            return;
        }
        if (prize == null) return;
        if (TryGetComponent<Graphic>(out var cover)) cover.raycastTarget = false;
        foreach (var graphic in prize.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;
        prize.SetActive(UIMgr.IsLevelComplete(level.levelType, level.buttonNumber));
    }
}
