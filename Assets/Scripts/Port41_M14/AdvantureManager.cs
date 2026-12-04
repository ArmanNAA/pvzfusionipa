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
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class AdvantureManager : MonoBehaviour
{
    public static AdvantureManager Instance;
    public AdvantureAward award;
    public Board board;
    public AdvantureMission mission;
    public AdvantureLevel level;
    public bool hardMode;

    private int gameStartedRound = int.MinValue;

    public AdvantureManager()
    {
    }
    private void Awake()
    {
        Instance = this;
        award = new AdvantureAward();
        level = (AdvantureLevel)GameAPP.theBoardLevel;
        if (board == null) board = GetComponent<Board>();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void LevelComplete(AdvantureLevel level)
    {
        mission?.Finish();
        var data = AdvantureConfig.data;
        if (data == null) return;
        if (data.levelCompleted == null) data.levelCompleted = new List<AdvantureLevel>();
        if (!data.levelCompleted.Contains(level)) data.levelCompleted.Add(level);
        if (hardMode)
        {
            if (data.levelCompletedHard == null) data.levelCompletedHard = new List<AdvantureLevel>();
            if (!data.levelCompletedHard.Contains(level)) data.levelCompletedHard.Add(level);
        }
        if (level == AdvantureLevel.RandomChallenge && AdvantureConfig._levelStrategies != null
            && AdvantureConfig._levelStrategies.TryGetValue(AdvantureLevel.RandomChallenge, out var strat)
            && strat is RandomChallengeStrategy rcs)
        {
            rcs.lockScene = false;
        }
        if (level == AdvantureLevel.RandomChallenge)
            data.enpowerStarCount += data.gameDifficulty + 1 + (data.hardMode ? 2 : 0);
        if (mission != null && mission.complete)
            data.MissonComplete(level, mission.result);
    }

    public void OnBoardStart(AdvantureLevel level)
    {
        if (board == null) board = Board.Instance;
        var data = AdvantureConfig.data;
        if (!AdvantureData.IsEndless(level) && data != null)
        {
            if (data.GetResult(AdvantureLevel.Day2, MissionResult.Second))
                CreatePlant.Instance?.SetPlant(0, 1, (int)PlantType.SunFlower, null, default, true);
            if (data.GetResult(AdvantureLevel.Day1, MissionResult.First))
                CreatePlant.Instance?.SetPlant(0, 0, (int)AdvantureConfig.GetBasicPlantType(level), null, default, true);
            if (data.GetResult(AdvantureLevel.Roof1, MissionResult.Second) && board != null)
            {
                for (int r = 0; r < board.roadNum; r++)
                    CreatePlant.Instance?.SetPlant(3, r, 1184, null, default, true);
            }
        }
        if (data != null && data.GetResult(AdvantureLevel.Day2, MissionResult.First) && board != null)
            board.GetSun(75f, true);
        if (AdvantureConfig._levelStrategies != null && AdvantureConfig._levelStrategies.TryGetValue(level, out var strat) && strat != null)
            strat.OnBoardStart(board);
        if (data != null && data.talents != null && board != null)
        {
            for (int i = 0; i < data.talents.Count; i++)
            {
                switch (data.talents[i])
                {
                    case TalentType.更多阳光:
                        board.GetSun(25f, true);
                        break;
                    case TalentType.光合作用:
                        board.GetSun(50f, true);
                        break;
                    case TalentType.射击训练:
                        board.bulletStrikeP += 10f;
                        break;
                    case TalentType.精准打击:
                    case TalentType.精准打击II:
                        board.bulletStrikeP += 20f;
                        break;
                    case TalentType.光合作用II:
                        board.GetSun(75f, true);
                        break;
                    case TalentType.精准打击III:
                        board.bulletStrikeMultiplier += 0.5f;
                        break;
                }
            }
        }
        mission?.OnStart();
    }

    public void OnGameStart()
    {
        if (board == null || Board.Instance != board || gameStartedRound == board.theCurrentSurvivalRound) return;
        gameStartedRound = board.theCurrentSurvivalRound;

        if (mission != null && board.theInGameUI != null && board.theInGameUI.TryGetComponent<InGameUI>(out var hud))
        {
            if (hud.lookMission != null) hud.lookMission.SetActive(!string.IsNullOrEmpty(mission.description));
            if (hud.submitMission != null) hud.submitMission.SetActive(mission.onSubmit != null);
            if (hud.missionProgress != null) hud.missionProgress.SetActive(mission.onLook != null);
        }
        var data = AdvantureConfig.data;
        if (data != null && data.GetResult(AdvantureLevel.Roof1, MissionResult.First) && InGameUI.Instance != null)
        {
            var cards = InGameUI.Instance.Cards;
            for (int i = 0; i < cards.Count && i < 6; i++)
            {
                var c = cards[i];
                if (c != null && c.theSeedCost > 5)
                    c.theSeedCost -= 5;
            }
        }
        if (data != null && data.GetResult(AdvantureLevel.Night3, MissionResult.First) && board != null && CreateZombie.Instance != null)
        {
            float x = Lawnf.GetBoxXFromColumn(0);
            for (int r = 0; r < board.roadNum; r++)
            {
                int zType = (board.roadType != null && r < board.roadType.Length && board.roadType[r] == 1) ? 13 : 4;
                CreateZombie.Instance.SetZombieWithMindControl(0, r, zType, x, false);
            }
        }
        if (data != null && data.GetResult(AdvantureLevel.Roof6, MissionResult.Second) && board != null && board.theSun > 100)
        {
            int excess = board.theSun - 100;
            board.theSun = 100;
            board.GetMoney(excess * 50f, false);
        }
    }

    public void ReinforcePlant(Plant plant)
    {
        if (plant == null) return;
        var data = AdvantureConfig.data;
        if (data == null) return;
        if (plant.isNut && data.GetResult(AdvantureLevel.Day4, MissionResult.First))
            plant.ModifyDamage(PlantDamageAdder.Adv_4_1, 1f);
        if (TypeData.PotatoPlants.Contains(plant.thePlantType) && plant.attributeCountdown > 0.5f && data.GetResult(AdvantureLevel.Day5, MissionResult.Second))
            plant.SetAttributeCountdown(0.5f);
        if (plant.isShort && !plant.isPot && data.GetResult(AdvantureLevel.Day5, MissionResult.First))
            CreateItem.Instance?.SetCoin(plant.thePlantColumn, plant.thePlantRow, 13, 0);

        float mult = 0f;
        float hpBonus = 0f;
        float atkSpdAdder = 0f;

        if (board != null && board.plantArray != null)
        {
            int activePlants = 0;
            for (int i = 0; i < board.plantArray.Length; i++)
                if (board.plantArray[i] != null) activePlants++;
            if (activePlants <= 12 && data.GetResult(AdvantureLevel.Pool3, MissionResult.First))
                mult += 0.2f;
        }
        if (TypeData.FlyingPlants.Contains(plant.thePlantType))
        {
            if (data.GetResult(AdvantureLevel.NightPool4, MissionResult.Second)) mult += 0.3f;
            if (data.GetResult(AdvantureLevel.Pool4, MissionResult.First)) mult += 0.2f;
        }
        if (plant.isPumpkin && data.GetResult(AdvantureLevel.NightPool6, MissionResult.Second))
            plant.ScaleDefence(0.7f);
        if (TypeData.UmbrellaPlants.Contains(plant.thePlantType) && data.GetResult(AdvantureLevel.Roof5, MissionResult.Second))
            hpBonus = 0.1f;
        if (data.GetResult(AdvantureLevel.NightPool5, MissionResult.Second))
        {
            var upgrades = ElementUpgrade.GetPossibleUpgradeTypes((PlantType)23, true);
            if (plant.thePlantType == 23 || (upgrades != null && upgrades.Contains((PlantType)plant.thePlantType)))
                mult += 0.2f;
        }

        if (data.talents != null)
        {
            for (int i = 0; i < data.talents.Count; i++)
            {
                switch (data.talents[i])
                {
                    case TalentType.绝对力量:
                        mult += 0.1f;
                        break;
                    case TalentType.坚不可摧:
                        hpBonus += 0.1f;
                        break;
                    case TalentType.正当防卫:
                    case TalentType.正当防卫II:
                        hpBonus += 0.2f;
                        break;
                    case TalentType.铜墙铁壁:
                    case TalentType.铜墙铁壁II:
                        plant.ScaleDefence(0.9f);
                        break;
                    case TalentType.绝对力量II:
                        mult += 0.15f;
                        break;
                    case TalentType.返璞归真I:
                        if (Lawnf.IsBasicPlant(plant.thePlantType))
                        {
                            atkSpdAdder += 1f;
                            plant.AddSpeed(0.2f);
                        }
                        break;
                    case TalentType.返璞归真II:
                        if (Lawnf.IsBasicPlant(plant.thePlantType))
                            mult += 2f;
                        break;
                    case TalentType.返璞归真III:
                        if (Lawnf.IsBasicPlant(plant.thePlantType))
                            hpBonus += 3f;
                        break;
                    case TalentType.急速狂热:
                        atkSpdAdder += 0.15f;
                        break;
                    case TalentType.急速狂热II:
                        atkSpdAdder += 0.25f;
                        break;
                }
            }
        }

        plant.ModifyDamage(PlantDamageAdder.AdvantureStartBuff, mult);
        plant.thePlantMaxHealth += Mathf.RoundToInt(plant.thePlantMaxHealth * hpBonus);
        plant.thePlantHealth += Mathf.RoundToInt(plant.thePlantHealth * hpBonus);
        if (atkSpdAdder != 0f)
            plant.AddAttackSpeedAdder(atkSpdAdder);
    }

    private void Update()
    {
        if (board == null || Board.Instance != board || mission == null || mission.end) return;
        if (board.droppedAwardOrOver && board.GetComponentInChildren<PrizeMgr>() != null)
            mission.Finish();
        else if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame)
            mission.OnUpdate();
    }
}
