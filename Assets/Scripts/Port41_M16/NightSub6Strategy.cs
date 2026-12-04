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

public class NightSub6Strategy : BaseLevelStrategy
{
    public NightSub6Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)24;
    public override int GetMaxWave() => 30;
    public override PlantType GetBasePlant() => (PlantType)8;
    public override SceneType GetSceneType() => (SceneType)1;
    public override string GetLevelName() => "星辉支线：最终决战";
    public override string GetLevelTip() => "精英预警：僵尸强化2倍";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)5, (ZombieType)15, (ZombieType)9, (ZombieType)109, (ZombieType)6, (ZombieType)10, (ZombieType)8, (ZombieType)114 };
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.config ??= new BoardConfig();
        board.config.zombieDamageMultiplier = 2f;
        board.config.zombieHealthMultiplier = 2f;
        board.config.zombieCountMultiplier = 2f;
    }
}
