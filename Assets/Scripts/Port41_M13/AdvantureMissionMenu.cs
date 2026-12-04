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

public class AdvantureMissionMenu : BaseMenu
{
    public TextMeshProUGUI sampleText;
    public RectTransform contant;
    private readonly List<GameObject> rows = new List<GameObject>();

    public AdvantureMissionMenu()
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
        var grid = sampleText.transform.parent as RectTransform;
        if (grid == null) return;
        foreach (var old in rows)
            if (old != null)
            {
                old.SetActive(false);
                Destroy(old);
            }
        rows.Clear();

        var data = AdvantureConfig.data;
        var list = (data?.missionDatas ?? new List<MissionData>())
            .Where(m => m != null)
            .OrderBy(m => (int)m.level)
            .ToList();

        if (list.Count == 0)
        {
            var empty = Instantiate(sampleText, grid, false);
            empty.gameObject.SetActive(true);
            empty.text = "暂无已完成的任务奖励记录";
            if (empty.TryGetComponent(out AdvantureAwardButton button)) button.Interactable = false;
            rows.Add(empty.gameObject);
        }
        else
        {
            foreach (var m in list)
            {
                var row = Instantiate(sampleText, grid, false);
                row.gameObject.SetActive(true);
                string desc = string.Empty;
                if (AdvantureConfig._levelStrategies != null && AdvantureConfig._levelStrategies.TryGetValue(m.level, out var strat) && strat != null)
                    desc = strat.GetMissionAwardDescription(m.result);
                row.text = string.IsNullOrEmpty(desc) ? $"{m.level} - {m.result}" : $"{m.level} - {desc}";
                var btn = row.GetComponentInChildren<AdvantureAwardButton>(true);
                if (btn != null)
                {
                    btn.level = m.level;
                    btn.result = m.result;
                    btn.UpdateText();
                }
                rows.Add(row.gameObject);
            }
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(grid);
        float height = LayoutUtility.GetPreferredHeight(grid) * Mathf.Abs(grid.localScale.y);
        contant.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(0f, -grid.anchoredPosition.y) + height);
    }
    public void SwitchAward(AdvantureAwardButton award)
    {
        if (award == null || AdvantureConfig.data == null)
        {
            GameAPP.PlaySound(1);
            return;
        }
        var m = AdvantureConfig.data.missionDatas?.FirstOrDefault(x => x != null && x.level == award.level);
        var next = m?.result == MissionResult.First ? MissionResult.Second : MissionResult.First;
        if (m?.unlockedResult == null || !m.unlockedResult.Contains(next))
        {
            InGameText.Instance?.ShowText("另一项任务奖励尚未解锁", 2f, -400f);
            return;
        }
        var previous = m.result;
        m.result = next;
        if (!EvolutionModeSaves.Current.SaveStarAdventure(AdvantureConfig.data))
        {
            m.result = previous;
            InGameText.Instance?.ShowText("无法保存奖励选择，请重试", 2f, -400f);
            return;
        }
        award.result = next;
        award.UpdateText();
        SaveInfo.Instance?.SavePlayerData();
        InGameText.Instance?.ShowText($"已切换任务奖励：{award.level}", 2f, -400f);
        GameAPP.PlaySound(1);
    }
}
