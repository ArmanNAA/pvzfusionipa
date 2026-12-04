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

public class SnowSub2Strategy : BaseLevelStrategy
{
    public SnowSub2Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)68;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)35;
    public override SceneType GetSceneType() => (SceneType)20;
    public override string GetLevelName() => "星辉支线：冷冻冬眠";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)49, (ZombieType)50, (ZombieType)51, (ZombieType)53, (ZombieType)47 };
    public override void OnBoardStart(Board board)
    {
        if (board == null) return;
        if (board.gridSystem != null)
        {
            for (int c = 0; c < board.gridSystem.ColumnCount; c++)
            {
                for (int r = 0; r < board.gridSystem.RowCount; r++)
                {
                    var g = board.gridSystem.GetGrid(c, r);
                    if (g == null) continue;
                    var item = GridItem.SetGridItem(g.theColumn, g.theRow, (GridItemType)8);
                    if (item is FreezedPlant fp)
                    {
                        fp.InitFreezedPlant((PlantType)1);
                        fp.maxHealth = 2000f;
                        fp.health = 2000f;
                    }
                }
            }
        }
        if (InGameUI.Instance != null)
        {
            foreach (var card in InGameUI.Instance.Cards)
            {
                if (card != null && card.thePlantType == (PlantType)1)
                    UnityEngine.Object.Destroy(card.gameObject);
            }
        }
    }
}
