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

public class TravelRogueLevelData : SurvivalLevelData
{
    public override int CardCount => TravelRogueManager.Run != null ? TravelRogueManager.Run.CardLimit : 10;
    public override BoardConfig Config
    {
        get
        {
            var cfg = new BoardConfig();
            var rc = TravelRogueConfig.Instance;
            if (rc != null && TravelRogueManager.Run != null)
            {
                cfg.firstWaveArrivedTimer = rc.FirstWaveDelay(TravelRogueManager.Run.nodeIndex);
                cfg.waveInterval = rc.waveInterval > 0f ? rc.waveInterval : 30f;
            }
            return cfg;
        }
    }
    protected override SurvivalLevel Level => (SurvivalLevel)30;
    public override int MaxWave
    {
        get
        {
            var config = TravelRogueConfig.Instance;
            var run = TravelRogueManager.Run;
            return config != null && run != null
                ? config.Waves(TravelRogueManager.CurrentNode, run.difficulty)
                : 20;
        }
    }
    public override string Name { get => TravelRogueManager.LevelName; set { } }
    public override SceneType SceneType => TravelRogueConfig.Instance != null ? TravelRogueConfig.Instance.scene : (SceneType)0;
    public override List<ZombieType> SpawnZombies
    {
        get => TravelRogueManager.SpawnPool();
        set { }
    }

    public TravelRogueLevelData() { }

    public override bool CustomSpawn(Board board) => TravelRogueManager.Instance?.SpawnCurrentWave(board) == true;

    public override bool GameOver(Board board)
    {
        TravelRogueManager.Instance?.FailRun();
        return false;
    }

    public override void OnAnimUIOver(Board board)
    {
        base.OnAnimUIOver(board);
        if (board != null && board.TryGetComponent<TravelRogueManager>(out var manager))
            manager.EnterRun();
    }

    public override void OnBoardAwake(Board board)
    {
        base.OnBoardAwake(board);
        if (board == null) return;
        board.boardTag.disableSelectCard = true;
        board.boardTag.enableAllTravelPlant = true;
        board.maxSun = 500000;
        if (!board.gameObject.TryGetComponent<TravelRogueManager>(out var mgr))
            mgr = board.gameObject.AddComponent<TravelRogueManager>();
        TravelRogueManager.Instance = mgr;
    }

    public override void OnBoardStart(Board board)
    {
        base.OnBoardStart(board);
        TravelMgr.Instance?.GetNormalBuff(1003);
    }

    public override void ReinforcePlant(Plant plant)
    {
        base.ReinforcePlant(plant);
        if (plant == null || TravelMgr.Instance?.data == null) return;
        bool isUlti = Lawnf.IsUltiPlant(plant.thePlantType);
        float mult = isUlti ? 1.1f : 1.2f;
        int lvl = plant.GetLevel() > 0 ? plant.GetLevel() : 1;
        plant.ModifyDamage(PlantDamageAdder.Level, Mathf.Pow(mult, lvl) - 1f, true);
    }
}
