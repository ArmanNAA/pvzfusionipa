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

public class AdvantureAwardButton : TheButton
{
    public AdvantureLevel level;
    public MissionResult result;
    private TextMeshProUGUI textMesh;

    public AdvantureAwardButton()
    {
    }
    private void Awake()
    {
        textMesh = GetComponentInChildren<TextMeshProUGUI>(true);
    }
    public void UpdateText()
    {
        if (textMesh == null) textMesh = GetComponentInChildren<TextMeshProUGUI>(true);
        if (textMesh == null) return;
        var mission = AdvantureConfig.data?.missionDatas?.Find(m => m != null && m.level == level);
        if (mission == null) return;
        var strategies = AdvantureConfig._levelStrategies;
        var strategy = strategies != null && strategies.TryGetValue(level, out var entry) ? entry : null;
        string Describe(MissionResult choice)
        {
            string desc = strategy?.GetMissionAwardDescription(choice);
            if (string.IsNullOrEmpty(desc)) desc = strategy?.GetMissionDescription(choice) ?? choice.ToString();
            string state = mission.result == choice ? "已启用"
                : mission.unlockedResult?.Contains(choice) == true ? "可切换" : "未解锁";
            return $"{desc}（{state}）";
        }
        textMesh.text = $"{level}\n{Describe(MissionResult.First)}\n{Describe(MissionResult.Second)}";
    }
}
