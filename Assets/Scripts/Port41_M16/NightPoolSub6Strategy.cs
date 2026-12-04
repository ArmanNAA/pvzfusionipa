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

public class NightPoolSub6Strategy : BaseLevelStrategy
{
    public NightPoolSub6Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)48;
    public override int GetMaxWave() => 30;
    public override PlantType GetBasePlant() => (PlantType)23;
    public override SceneType GetSceneType() => (SceneType)3;
    public override string GetLevelName() => "星辉支线：最终决战";
    public override string GetLevelTip() => "精英预警：强化闪电战";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)4, (ZombieType)24, (ZombieType)30, (ZombieType)26, (ZombieType)28, (ZombieType)27, (ZombieType)32, (ZombieType)66, (ZombieType)25, (ZombieType)29, (ZombieType)119 };
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.newZombieWaveCountDown = 5f;
        board.config ??= new BoardConfig();
        board.nextZombieWaveCountDown = board.config.waveInterval = 10f;
        board.config.zombieSpeedMultiplier = 2f;
    }
}
