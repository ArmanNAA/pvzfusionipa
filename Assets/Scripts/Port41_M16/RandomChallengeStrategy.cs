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

public class RandomChallengeStrategy : BaseLevelStrategy
{
    public bool lockScene;
    private SceneType currentScene;

    public RandomChallengeStrategy() { }
    public override AdvantureLevel GetLevel() => (AdvantureLevel)1006;
    public override int GetMaxWave() => 40;
    public override PlantType GetBasePlant() => (PlantType)1;
    public override SceneType GetSceneType()
    {
        if (!lockScene)
        {
            lockScene = true;
            currentScene = (SceneType)UnityEngine.Random.Range(0, 5);
        }
        return currentScene;
    }
    public override string GetLevelName() => "星辉挑战：随机挑战";
    public override string GetLevelTip()
    {
        int diff = AdvantureConfig.data != null ? AdvantureConfig.data.gameDifficulty : 0;
        bool hard = AdvantureConfig.data != null && AdvantureConfig.data.hardMode;
        int stars = (hard ? diff + 3 : diff) + 1;
        return $"通关后随机刷新本关场景和僵尸\n并获得超进化星星{stars}个";
    }
    public override List<ZombieType> GetZombieTypes()
    {
        var land = new List<ZombieType>();
        land.AddRange(new DaySub5Strategy().GetZombieTypes());
        land.AddRange(new DaySub6Strategy().GetZombieTypes());
        land.AddRange(new NightSub5Strategy().GetZombieTypes());
        land.AddRange(new NightSub6Strategy().GetZombieTypes());
        land.AddRange(new RoofSub5Strategy().GetZombieTypes());
        land.AddRange(new RoofSub6Strategy().GetZombieTypes());
        var water = new List<ZombieType>();
        water.AddRange(new PoolSub5Strategy().GetZombieTypes());
        water.AddRange(new PoolSub6Strategy().GetZombieTypes());
        water.AddRange(new NightPoolSub5Strategy().GetZombieTypes());
        water.AddRange(new NightPoolSub6Strategy().GetZombieTypes());
        var scene = GetSceneType();
        if (scene == SceneType.Pool || scene == SceneType.NightPool)
        {
            land.AddRange(water);
            return land;
        }
        land.RemoveAll(a => TypeMgr.WaterZombie(a));
        return land;
    }
    public override string GetMissionDescription(MissionResult result)
        => result == MissionResult.First ? "抽取究极植物，但每抽取一次，后续僵尸都会变强" : "";
    public override void InitCard(InitBoard board)
    {
        if (board == null) return;
        var c1 = board.CreateCard((FunctionCardType)14, false);
        if (c1 != null) c1.theSeedCost = 500;
        var c2 = board.CreateCard((FunctionCardType)15, false);
        if (c2 != null) c2.theSeedCost = 500;
    }
    public override AdvantureMission CreateMission(Board board)
    {
        var mission = new AdvantureMission { board = board, level = GetLevel() };
        mission.single = true;
        mission.needSubmitCount = 300;
        mission.onLook = () => InGameText.Instance?.ShowText($"抽取究极需要{mission.needSubmitCount}点阳光", 3f, -400f);
        mission.target = () => MissionResult.Nothing;
        mission.onSubmit = () =>
        {
            if (board == null || board != Board.Instance || board.over || board.droppedAwardOrOver)
                return (MissionResult.Nothing, 0);
            if (board.theSun < mission.needSubmitCount)
            {
                GameAPP.PlaySound(26);
                InGameText.Instance?.ShowText($"需要{mission.needSubmitCount}点阳光", 3f, -400f);
                return (MissionResult.Nothing, 0);
            }
            bool isWater = board.sceneType == SceneType.Pool || board.sceneType == SceneType.NightPool
                || board.sceneType == SceneType.ReversalPool || board.sceneType == SceneType.BigPool;
            var pool = Lawnf.GetUltimatePlantTypes();
            pool.RemoveAll(type =>
            {
                return (!isWater && TypeMgr.IsWaterPlant(type))
                    || !GameAPP.plantPrefab.TryGetValue((int)type, out var prefab)
                    || prefab == null || !prefab.TryGetComponent<Plant>(out _);
            });
            if (pool.Count == 0) return (MissionResult.Nothing, 0);

            var picked = pool[UnityEngine.Random.Range(0, pool.Count)];
            if (Lawnf.SetDroppedCard(Vector2.zero, picked) == null)
                return (MissionResult.Nothing, 0);

            board.UseSun(mission.needSubmitCount);
            mission.Count++;
            mission.needSubmitCount = Mathf.Min(5000, mission.needSubmitCount + (int)((mission.Count * 0.1f + 1f) * 150f));
            GameAPP.PlaySound(66);
            int rep = Mathf.Min(10, mission.Count);
            if (InitZombieList.zombieList != null)
            {
                int rows = InitZombieList.zombieList.GetLength(0);
                int cols = InitZombieList.zombieList.GetLength(1);
                int startWave = Mathf.Clamp(board.theWave + 1, 0, Math.Max(0, board.theMaxWave));
                for (int k = 0; k < rep && startWave + k < cols; k++)
                {
                    int w = startWave + k;
                    if (rows > k)
                        InitZombieList.zombieList[k, w] = (int)Lawnf.GetRandomUltimateZombie();
                }
            }
            return (MissionResult.First, 1);
        };
        AdvantureConfig.SetMissionDescription(mission, GetLevel());
        return mission;
    }
}
