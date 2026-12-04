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

public class LevelResultMenu : BaseMenu
{
    public static BoardStatistics boardStatistics;
    public DamageReporter damageReporter;
    public Action endAction;
    [Header("样板")]
    public RectTransform sampleParent;
    public TextMeshProUGUI sampleTitle;
    public TextMeshProUGUI sampleText;
    public GameObject sampleLine;
    [Header("游戏结果")]
    public TextMeshProUGUI resultText;
    [Header("游戏时长")]
    public TextMeshProUGUI durationText;
    public TextMeshProUGUI realdurationText;
    [Header("波次信息")]
    public TextMeshProUGUI waveText;
    [Header("战斗统计")]
    public TextMeshProUGUI zombiesKilledText;
    public TextMeshProUGUI zombiesMindControlledText;
    public TextMeshProUGUI zombieDamageText;
    [Header("植物统计")]
    public TextMeshProUGUI plantsPlantedText;
    public TextMeshProUGUI plantsDeathText;
    public TextMeshProUGUI plantsShoveledText;
    [Header("资源统计")]
    public TextMeshProUGUI finalSunText;
    public TextMeshProUGUI sunProducedText;
    public TextMeshProUGUI sunConsumedText;
    public TextMeshProUGUI finalMoneyText;
    public TextMeshProUGUI moneyEarnedText;
    public TextMeshProUGUI moneyConsumedText;
    [Header("扣分项")]
    public TextMeshProUGUI mowerUsedText;

    public LevelResultMenu()
    {
    }
    public void LookDamage()
    {
        if (UIResourcesLoader.Push<PlantDamageMenu>(UIType.PlantDamageMenu, out var menu) != null && menu != null)
        {
            menu.damageReporter = damageReporter;
        }
    }
    public override void OnExit()
    {
        endAction?.Invoke();
        base.OnExit();
    }
    private void ShowCombatStats(BoardStatistics stats)
    {
        if (stats == null) return;
        if (zombiesKilledText != null) zombiesKilledText.text = stats.zombiesKilled.ToString();
        if (zombiesMindControlledText != null) zombiesMindControlledText.text = stats.zombiesMindControlled.ToString();
        if (zombieDamageText != null) zombieDamageText.text = Mathf.RoundToInt(stats.totalZombieDamage).ToString();
    }
    private void ShowDuration(float duration, long realDuration)
    {
        int totalSec = Mathf.Max(0, Mathf.RoundToInt(duration));
        if (durationText != null) durationText.text = string.Format("{0:D2}:{1:D2}", totalSec / 60, totalSec % 60);
        int realSec = (int)Mathf.Max(0f, (float)(realDuration / (double)TimeSpan.TicksPerSecond));
        if (realdurationText != null) realdurationText.text = string.Format("{0:D2}:{1:D2}", realSec / 60, realSec % 60);
    }
    private void ShowGameResult(GameResult result)
    {
        if (resultText == null) return;
        resultText.text = result switch
        {
            GameResult.Victory => "胜利",
            GameResult.Defeat => "失败",
            GameResult.Surrender => "撤退",
            GameResult.Timeout => "超时",
            _ => "结算"
        };
    }
    private void ShowOther(BoardStatistics statistics)
    {
        if (statistics == null || sampleParent == null || sampleTitle == null || sampleText == null) return;
        if (statistics.hasGodCoinReward)
        {
            var titleGo = Instantiate(sampleTitle, sampleParent, false);
            titleGo.text = "诸神币奖励";
            var valGo = Instantiate(sampleText, sampleParent, false);
            valGo.text = string.Format("+{0} {1}", statistics.godCoinsEarned, statistics.godCoinRewardDescription ?? string.Empty);
        }
    }
    private void ShowPenaltyStats(BoardStatistics stats)
    {
        if (stats == null) return;
        if (mowerUsedText != null) mowerUsedText.text = stats.mowerUsedCount.ToString();
    }
    private void ShowPlantStats(BoardStatistics stats)
    {
        if (stats == null) return;
        if (plantsPlantedText != null) plantsPlantedText.text = stats.plantsPlanted.ToString();
        if (plantsDeathText != null) plantsDeathText.text = stats.plantsDeath.ToString();
        if (plantsShoveledText != null) plantsShoveledText.text = stats.plantsShoveled.ToString();
    }
    private void ShowResourceStats(BoardStatistics stats)
    {
        if (stats == null) return;
        if (finalSunText != null) finalSunText.text = stats.finalSun.ToString();
        if (sunProducedText != null) sunProducedText.text = stats.sunProduced.ToString();
        if (sunConsumedText != null) sunConsumedText.text = stats.sunConsumed.ToString();
        if (finalMoneyText != null) finalMoneyText.text = stats.finalMoney.ToString();
        if (moneyEarnedText != null) moneyEarnedText.text = stats.moneyEarned.ToString();
        if (moneyConsumedText != null) moneyConsumedText.text = stats.moneyConsumed.ToString();
    }
    public void ShowResult(BoardStatistics stats)
    {
        if (stats == null) return;
        ShowGameResult(stats.gameResult);
        ShowDuration(stats.gameDuration, Math.Max(0L, stats.endTimeTicks - stats.startTimeTicks));
        ShowWaveInfo(stats.currentWave, stats.maxWave);
        ShowCombatStats(stats);
        ShowPlantStats(stats);
        ShowPenaltyStats(stats);
        ShowResourceStats(stats);
        ShowOther(stats);
    }
    private void ShowWaveInfo(int currentWave, int maxWave)
    {
        if (waveText != null) waveText.text = string.Format("{0} / {1}", currentWave, maxWave);
    }
    private void Start()
    {
        if (boardStatistics != null) ShowResult(boardStatistics);
    }
}
