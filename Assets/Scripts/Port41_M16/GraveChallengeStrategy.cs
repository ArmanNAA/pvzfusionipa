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

public class GraveChallengeStrategy : BaseLevelStrategy
{
    public GraveChallengeStrategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)1003;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)1;
    public override SceneType GetSceneType() => (SceneType)7;
    public override string GetLevelName() => "星辉挑战：你能挖掉它吗";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)5, (ZombieType)4, (ZombieType)8, (ZombieType)10, (ZombieType)15, (ZombieType)109, (ZombieType)114, (ZombieType)9 };
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        for (int col = 0; col < board.columnNum; col++)
        {
            for (int row = 0; row < board.rowNum; row++)
            {
                if (((col + row) & 1) == 0)
                {
                    var pit = board.boardAction != null ? board.boardAction.SetPit(col, row) : null;
                    if (pit != null) pit.maxTimer = 360f;
                }
                else
                {
                    GridItem.SetGridItem(col, row, 7);
                }
            }
        }
    }
    public override void InitCard(InitBoard board)
    {
        if (board == null) return;
        var card = board.PreSelect((PlantType)239);
        if (card != null) card.fullCD = 15f;
    }
}
