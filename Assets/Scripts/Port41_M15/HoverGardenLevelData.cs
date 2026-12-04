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
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using UI;

public class HoverGardenLevelData : SurvivalLevelData
{
    public override int CardCount => 14;
    protected override SurvivalLevel Level => (SurvivalLevel)41;
    public override int MaxWave => 0;
    public override string Name { get; set; } = "超级叠叠乐";
    public override SceneType SceneType => (SceneType)0;
    public override List<ZombieType> SpawnZombies { get; set; } = new List<ZombieType>
    {
        (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)8, (ZombieType)5,
        (ZombieType)9, (ZombieType)3, (ZombieType)10, (ZombieType)16, (ZombieType)24, (ZombieType)35
    };

    public HoverGardenLevelData() { }

    public override bool GameOver(Board board)
    {
        return board == null || !board.TryGetComponent<HoverGardenManager>(out var manager) || manager.HandleBreach();
    }

    public override void OnAnimUIOver(Board board)
    {
        base.OnAnimUIOver(board);
        if (board != null && board.TryGetComponent<HoverGardenManager>(out var manager)) manager.EnterRun();
    }

    public override void OnBoardAwake(Board board)
    {
        base.OnBoardAwake(board);
        if (board == null) return;
        board.boardTag.enableAllTravelPlant = true;
        board.boardTag.disableNormalSun = true;
        board.boardTag.disableSummonZombie = true;
        if (!board.gameObject.TryGetComponent<HoverGardenManager>(out var mgr))
            mgr = board.gameObject.AddComponent<HoverGardenManager>();
        HoverGardenManager.Instance = mgr;
    }

    public override void OnBoardStart(Board board)
    {
        base.OnBoardStart(board);
        if (board != null && HoverGardenConfig.Instance != null && HoverGardenConfig.Instance.startingSun > 0)
            board.theSun = HoverGardenConfig.Instance.startingSun;
    }

    public override void ReinforceZombie(Zombie zombie)
    {
        base.ReinforceZombie(zombie);
        if (zombie != null && zombie.board != null && zombie.board.TryGetComponent<HoverGardenManager>(out var manager))
            manager.ReinforceZombie(zombie);
    }
}
