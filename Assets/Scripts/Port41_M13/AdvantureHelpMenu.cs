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

public class AdvantureHelpMenu : BaseMenu
{
    public TextMeshProUGUI sampleText;
    public RectTransform contant;

    public AdvantureHelpMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        InitText();
    }
    private void InitText()
    {
        if (sampleText == null || contant == null) return;
        sampleText.gameObject.SetActive(false);
        for (int i = contant.childCount - 1; i >= 0; i--)
        {
            var ch = contant.GetChild(i);
            if (ch != null && ch != sampleText.transform)
                Destroy(ch.gameObject);
        }

        var lines = new List<string>
        {
            "<b>星辉冒险玩法说明</b>",
            "1. 每个章节包含主线关与支线关，完成关卡可获得星辉点数。",
            "2. 在天赋界面花费星辉点数可激活永久强化天赋。",
            "3. 完成关卡挑战任务可在成就奖励页面切换解锁特殊奖励。"
        };
        for (int lv = 1; lv <= 6; lv++)
        {
            var prob = ZombieLevelDictionary.GetZombieLevelProbabilitySmart(lv);
            if (prob != null && prob.Count > 0)
            {
                string summary = string.Join("、", prob.Select(kv => $"阶数{kv.Key}:{kv.Value}%"));
                lines.Add($"难度 {lv} 出怪阶数概率：{summary}");
            }
        }
        float totalH = 0f;
        foreach (var line in lines)
        {
            var item = Instantiate(sampleText, contant, false);
            item.gameObject.SetActive(true);
            item.text = line;
            totalH += 44f;
        }
        contant.sizeDelta = new Vector2(contant.sizeDelta.x, Mathf.Max(contant.sizeDelta.y, totalH + 20f));
    }
}
