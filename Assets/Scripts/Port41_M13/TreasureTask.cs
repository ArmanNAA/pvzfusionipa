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
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using RouteConfig = PlantEvolution.PlantEvolutionConfigLoader.RouteConfig;
using StageConfig = PlantEvolution.PlantEvolutionConfigLoader.StageConfig;
using NumberField = GameLevel.EventNodes.EventDataEditorWindow.NumberField;
using AlmanacDataLoader = AlmanacData.AlmanacDataLoader;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using Core.RightMenu;
using RhythmGame;
using RhythmGameEditor;
using ZenGarden;
using OpenBLive.Runtime;
using AutoChess;
using UI;
using ButtonState = MainMenu.ButtonState;
using Product = HoverGardenPanel.Product;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;
using System.IO;
using System.Text.RegularExpressions;

public class TreasureTask
{
    public enum TaskType
    {
    NormalEvacuate = 0,
    LoseBagEvacuate = 1,
    ClosesEvacuate = 2,
    MissionEvacuate = 3,
    }

    public float a;
    public float timer;
    public TaskType taskType;
    public TreasureManager manager;
    private Zombie missionTarget;
    internal bool SpawnFailed { get; private set; }

    public TreasureTask(TreasureManager manager, TaskType taskType)
    {
        this.manager = manager;
        this.taskType = taskType;
        string msg;
        switch (taskType)
        {
            case TaskType.LoseBagEvacuate:
                msg = "即将丢弃背包中的卡牌";
                timer = 30f;
                break;
            case TaskType.ClosesEvacuate:
                msg = "汽车将在5分钟后启动，请耐心等待！";
                timer = 300f;
                break;
            case TaskType.MissionEvacuate:
                msg = "检测到僵王博士的信号，准备作战！";
                var creator = CreateZombie.Instance;
                var owner = manager != null ? manager.board : null;
                if (creator != null && owner != null && owner == Board.Instance)
                {
                    var spawned = creator.SetZombie(0, 2, 44, 9.9f, false);
                    if (spawned != null && spawned.TryGetComponent<Zombie>(out var zombie) && zombie.board == owner)
                        missionTarget = zombie;
                }
                SpawnFailed = missionTarget == null;
                if (SpawnFailed)
                    msg = "撤离目标未能出现，请重新选择撤离方式";
                else if (missionTarget.theStatus != 1 && missionTarget.theHealth > 0f)
                    Lawnf.SetZombieHealth(missionTarget, 10f);
                timer = 10f;
                break;
            default:
                msg = "汽车即将启动，请等待撤离";
                timer = 10f;
                break;
        }
        InGameText.Instance?.ShowText(msg, 5f, -400f);
    }
    public bool Check()
    {
        if (SpawnFailed) return false;
        if (timer > 0f) timer = Mathf.Max(0f, timer - Time.deltaTime);
        if (timer > 0f) return false;
        return taskType != TaskType.MissionEvacuate || missionTarget == null || missionTarget.theHealth <= 0f;
    }
}
