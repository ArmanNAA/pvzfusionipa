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

public class SnowSub1Strategy : BaseLevelStrategy
{
    public SnowSub1Strategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)67;
    public override int GetMaxWave() => 20;
    public override PlantType GetBasePlant() => (PlantType)36;
    public override SceneType GetSceneType() => (SceneType)20;
    public override string GetLevelName() => "星辉支线：英雄登场";
    public override List<ZombieType> GetZombieTypes() => new List<ZombieType> { (ZombieType)84, (ZombieType)55, (ZombieType)85, (ZombieType)111, (ZombieType)16 };
    public override void SetupBoard(Board board)
    {
        if (board == null) return;
        board.disableSelectCard = true;
        board.boardTag.disableSelectCard = true;
        board.cardBank = false;
        TravelMgr.Instance?.GetNormalBuff((AdvBuff)1000);
    }
    public override void OnBoardStart(Board board)
    {
        if (board == null || board != Board.Instance) return;
        board.newZombieWaveCountDown = 3f;
        if (board.createPlant != null)
        {
            var go = board.createPlant.SetPlant(1, 1, (int)PlantType.SpruceShooter, null, default, isFreeSet: true);
            var sp = go != null ? go.GetComponent<Plant>() : null;
            if (sp != null)
            {
                sp.ModifyHealth((PlantHealthAdder)0, 5f);
                sp.ModifyDamage((PlantDamageAdder)0, 5f);
            }
            board.createPlant.SetPlant(1, 1, 1234, null, default, isFreeSet: true);
        }
        void OnPlantShoot(object value)
        {
            if (board != null && board == Board.Instance && value is Shooter s && s != null && s.board == board
                && s.thePlantType == (int)PlantType.SpruceShooter)
            {
                s.ModifyDamage((PlantDamageAdder)0, 0.5f, true);
                s.thePlantSpeed += 0.01f;
                s.attackSpeedAdder += 0.01f;
            }
        }
        EventManager.AddListener_obj(GameEvent.OnPlantShoot, OnPlantShoot, board);
        board.DieEvent.AddListener(() => EventManager.RemoveListener(GameEvent.OnPlantShoot, OnPlantShoot));
        InGameText.Instance?.ShowText("云杉弓手每次攻击，攻击力+10，攻速+1%", 5f, -400f);
    }
}
