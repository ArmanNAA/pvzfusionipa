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

public class SnowSub6Strategy : BaseLevelStrategy
{
    public SnowSub6Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)72;
    public override int GetMaxWave() => 40;
    public override PlantType GetBasePlant() => (PlantType)35;
    public override SceneType GetSceneType() => (SceneType)20;
    public override string GetLevelName() => "星辉支线：终末之诗";
    public override string GetLevelTip() => "危机预警：极冰之地";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)84, (ZombieType)55, (ZombieType)85, (ZombieType)49, (ZombieType)51, (ZombieType)50, (ZombieType)62, (ZombieType)238, (ZombieType)57, (ZombieType)83, (ZombieType)86, (ZombieType)53, (ZombieType)131 };
    public override void OnBoardStart(Board board)
    {
        if (board == null || board != Board.Instance) return;
        void OnWaveAdd()
        {
            if (board == null || board != Board.Instance || Synergy_冰雪之地.ProtectsFromSnow(board)) return;
            foreach (var p in Lawnf.GetAllPlants(board))
                if (p != null) p.TryBeDisable(5f, false);
        }
        EventManager.AddListener(GameEvent.BoardWaveAdd, OnWaveAdd, board);
        board.DieEvent.AddListener(() => EventManager.RemoveListener(GameEvent.BoardWaveAdd, OnWaveAdd));
    }
}
