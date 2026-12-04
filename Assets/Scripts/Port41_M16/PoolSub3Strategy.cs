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
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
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
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

public class PoolSub3Strategy : BaseLevelStrategy
{
    public PoolSub3Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)33;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)13;
    public override SceneType GetSceneType() => (SceneType)2;
    public override string GetLevelName() => "星辉支线：排山倒海";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)2, (ZombieType)4, (ZombieType)9, (ZombieType)109, (ZombieType)16, (ZombieType)14, (ZombieType)10, (ZombieType)21 };
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.disableSelectCard = true;
        board.boardTag.disableSelectCard = true;
        board.boardTag.isColumn = true;
        board.newZombieWaveCountDown = 6f;
        board.config ??= new BoardConfig();
        board.nextZombieWaveCountDown = board.config.waveInterval = 15f;
    }
    public override void InitCard(InitBoard board)
    {
        if (board == null) return;
        int[] ids = { 1, 12, 12, 18, 16, 14, 0, 17, 3, 1027, 4, 13, 15, 2 };
        foreach (int id in ids)
            board.CreateCard((PlantType)id, true);
    }
}
