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
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class TutorManager : MonoBehaviour
{
    public int id;
    private int progress;
    private float timer;
    private Board board;
    private Plant missionPlant;
    private Zombie missionZombie;

    public TutorManager()
    {
    }
    private void Awake()
    {
        if (board == null) board = Board.Instance;
    }
    private void ClearPlant(int theColumn, int theRow)
    {
        foreach (var p in Lawnf.Get1x1Plants(theColumn, theRow))
            if (p != null) p.Die();
    }
    private void SetMissionCard(int theColumn, int theRow, PlantType theSeedType)
    {
        if (CreatePlant.Instance != null)
            missionPlant = CreatePlant.Instance.SetPlant(theColumn, theRow, (int)theSeedType, isFreeSet: true)?.GetComponent<Plant>();
    }
    private void TowerUpdate()
    {
        if (board == null) return;
        switch (progress)
        {
            case 0:
                if (timer >= 1f)
                {
                    InGameText.Instance?.ShowText("欢迎来到沙滩，这是你的第一站", 5f, -400f);
                    progress = 1;
                    timer = 0f;
                }
                break;
            case 1:
                if (timer >= 5f)
                {
                    InGameText.Instance?.ShowText("这里的僵尸不会像往常一样进攻", 5f, -400f);
                    progress = 2;
                    timer = 0f;
                }
                break;
            case 2:
                if (timer >= 5f)
                {
                    InGameText.Instance?.ShowText("他们会根据路线移动", 5f, -400f);
                    progress = 3;
                    timer = 0f;
                }
                break;
            case 3:
                if (timer >= 5f)
                {
                    InGameText.Instance?.ShowText("点击植物并点击上方的小箭头可以植物升级", 6f, -400f);
                    progress = 4;
                    timer = 0f;
                }
                break;
            case 4:
                if (timer >= 6f)
                {
                    InGameText.Instance?.ShowText("部分植物在种植前可按R调整方向，以此来应对僵尸", 6f, -400f);
                    progress = 5;
                    timer = 0f;
                }
                break;
            case 5:
                if (timer >= 6f)
                {
                    InGameText.Instance?.ShowText("场上的墓碑可以阻挡子弹，但打碎墓碑可以获得奖励", 6f, -400f);
                    progress = 6;
                    timer = 0f;
                }
                break;
            case 6:
                if (timer >= 6f)
                {
                    InGameText.Instance?.ShowText("祝你好运！", 5f, -400f);
                    TutorOver();
                }
                break;
        }
    }
    private void TutorOver()
    {
        if (board != null)
        {
            board.boardTag.isTutor = false;
            board.newZombieWaveCountDown = 5f;
        }
        enabled = false;
        Destroy(gameObject);
    }
    private void TutorUpdate1()
    {
        if (board == null) return;
        switch (progress)
        {
            case 0:
                if (timer >= 0.5f)
                {
                    InGameText.Instance?.ShowText("欢迎来到植物大战僵尸融合版。", 3f, -400f);
                    progress = 1;
                    timer = 0f;
                }
                break;
            case 1:
                if (timer >= 3f)
                {
                    InGameText.Instance?.ShowText("这里有着许多有趣的新植物和新玩法。", 4f, -400f);
                    progress = 2;
                    timer = 0f;
                }
                break;
            case 2:
                if (timer >= 4f)
                {
                    InGameText.Instance?.ShowText("让我们先从资源获取开始吧！", 3f, -400f);
                    progress = 3;
                    timer = 0f;
                }
                break;
            case 3:
                if (timer >= 3f)
                {
                    InGameText.Instance?.ShowText("请先种下一株向日葵。", 60f, -400f);
                    progress = 4;
                    timer = 0f;
                }
                break;
            case 4:
                foreach (var p in Lawnf.GetAllPlants(board))
                {
                    if (p != null && p.thePlantType == (int)PlantType.SunFlower)
                    {
                        InGameText.Instance?.ShowText("向日葵是很重要的生产植物，未来的阳光资源都靠她了！\n现在，试着把豌豆种到向日葵上", 60f, -400f);
                        progress = 5;
                        break;
                    }
                }
                break;
            case 5:
                foreach (var p in Lawnf.GetAllPlants(board))
                {
                    if (p != null && p.thePlantType == (int)PlantType.PeaSunFlower)
                    {
                        InGameText.Instance?.ShowText("很好，你已经学会了融合版最基础的操作！\n现在试试融合一个机枪射手！在豌豆上不断种豌豆就好！", 600f, -400f);
                        SetMissionCard(0, 0, PlantType.Peashooter);
                        SetMissionCard(1, 0, PlantType.Peashooter);
                        SetMissionCard(2, 0, PlantType.Peashooter);
                        GameAPP.PlaySound(6);
                        progress = 6;
                        break;
                    }
                }
                break;
            case 6:
                foreach (var p in Lawnf.GetAllPlants(board))
                {
                    if (p != null && p.thePlantType == (int)PlantType.GatlingPea)
                    {
                        InGameText.Instance?.ShowText("干得不错！种植更多的植物，抵御僵尸的入侵吧！", 5f, -400f);
                        TutorOver();
                        break;
                    }
                }
                break;
        }
    }
    private void TutorUpdate10()
    {
        if (board == null) return;
        switch (progress)
        {
            case 0:
                if (timer >= 0.5f)
                {
                    InGameText.Instance?.ShowText("小喷菇是黑夜里十分重要的植物", 4f, -400f);
                    progress = 1;
                    timer = 0f;
                }
                break;
            case 1:
                if (timer >= 4f)
                {
                    ClearPlant(2, 2);
                    CreatePlant.Instance?.SetPlant(2, 2, (int)PlantType.SmallPuff, isFreeSet: true);
                    InGameText.Instance?.ShowText("一个格子里可以放3个小喷菇", 5f, -400f);
                    progress = 2;
                    timer = 0f;
                }
                break;
            case 2:
                if (timer >= 5f)
                {
                    InGameText.Instance?.ShowText("往小喷菇聚落里面融合可以直接得到3个小喷菇的融合体", 6f, -400f);
                    progress = 3;
                    timer = 0f;
                }
                break;
            case 3:
                if (timer >= 6f)
                {
                    InGameText.Instance?.ShowText("种植更多的植物，抵御僵尸的入侵吧！", 5f, -400f);
                    TutorOver();
                }
                break;
        }
    }
    private void TutorUpdate13()
    {
        if (board == null) return;
        switch (progress)
        {
            case 0:
                if (timer >= 0.5f)
                {
                    InGameText.Instance?.ShowText("你解锁了肥料，定期在地图左上角出现", 4f, -400f);
                    progress = 1;
                    timer = 0f;
                }
                break;
            case 1:
                if (timer >= 4f)
                {
                    InGameText.Instance?.ShowText("肥料可以给植物回满血", 4f, -400f);
                    progress = 2;
                    timer = 0f;
                }
                break;
            case 2:
                if (timer >= 4f)
                {
                    InGameText.Instance?.ShowText("肥料可以让阳光菇立即长大", 4f, -400f);
                    progress = 3;
                    timer = 0f;
                }
                break;
            case 3:
                if (timer >= 4f)
                {
                    InGameText.Instance?.ShowText("可以让大嘴花立即吞咽", 4f, -400f);
                    progress = 4;
                    timer = 0f;
                }
                break;
            case 4:
                if (timer >= 4f)
                {
                    InGameText.Instance?.ShowText("肥料可以充当紫卡的作用，直接升级一些植物", 5f, -400f);
                    progress = 5;
                    timer = 0f;
                }
                break;
            case 5:
                if (timer >= 5f)
                {
                    ClearPlant(2, 2);
                    CreatePlant.Instance?.SetPlant(2, 2, (int)PlantType.WallNut, isFreeSet: true);
                    var fert = Resources.Load<GameObject>("items/fertilize/Ferilize");
                    if (fert != null) Instantiate(fert, new Vector3(-4f, 2f, 0f), Quaternion.identity, board.transform);
                    GameAPP.PlaySound(8);
                    InGameText.Instance?.ShowText("这里有一个坚果墙，试试给他肥料会有什么效果", 8f, -400f);
                    progress = 6;
                    timer = 0f;
                }
                break;
            case 6:
                if (timer >= 8f)
                {
                    InGameText.Instance?.ShowText("现在试试用肥料点击这个大嘴坚果", 6f, -400f);
                    progress = 7;
                    timer = 0f;
                }
                break;
            case 7:
                if (timer >= 6f)
                {
                    InGameText.Instance?.ShowText("种植更多的植物，抵御僵尸的入侵吧！", 5f, -400f);
                    TutorOver();
                }
                break;
        }
    }
    private void TutorUpdate15()
    {
        if (board == null) return;
        switch (progress)
        {
            case 0:
                if (timer >= 0.5f)
                {
                    InGameText.Instance?.ShowText("让我们来看看寒冰系的新功能：冻结值", 4f, -400f);
                    progress = 1;
                    timer = 0f;
                }
                break;
            case 1:
                if (timer >= 4f)
                {
                    InGameText.Instance?.ShowText("寒冰类植物的攻击都会附带冻结值\n当冻结值满时僵尸会被冻结并清空冻结值，冻结的僵尸受到寒冰类子弹的伤害都将x4", 7f, -400f);
                    progress = 2;
                    timer = 0f;
                }
                break;
            case 2:
                if (timer >= 7f)
                {
                    InGameText.Instance?.ShowText("僵尸的冻结值上限会随着冻结次数的增加而增加", 5f, -400f);
                    ClearPlant(1, 2);
                    CreatePlant.Instance?.SetPlant(1, 2, (int)PlantType.SnowPeaShooter, isFreeSet: true);
                    CreateZombie.Instance?.SetZombie(9, 2, 1, transform.position.x, false);
                    progress = 3;
                    timer = 0f;
                }
                break;
            case 3:
                if (timer >= 6f)
                {
                    InGameText.Instance?.ShowText("种植更多的植物，抵御僵尸的入侵吧！", 5f, -400f);
                    TutorOver();
                }
                break;
        }
    }
    private void TutorUpdate22()
    {
        if (board == null) return;
        switch (progress)
        {
            case 0:
                if (timer >= 0.5f)
                {
                    InGameText.Instance?.ShowText("水草子弹是水路中最强大的子弹", 4f, -400f);
                    progress = 1;
                    timer = 0f;
                }
                break;
            case 1:
                if (timer >= 4f)
                {
                    InGameText.Instance?.ShowText("水草子弹命中水里的僵尸会造成额外的百分比伤害\n击中30次以上会直接秒杀僵尸！", 6f, -400f);
                    progress = 2;
                    timer = 0f;
                }
                break;
            case 2:
                if (timer >= 6f)
                {
                    InGameText.Instance?.ShowText("让我们来看看这个一百万血的机械海豚僵尸是怎么被轻松干掉的", 6f, -400f);
                    CreateZombie.Instance?.SetZombie(9, 2, 1, transform.position.x, false);
                    progress = 3;
                    timer = 0f;
                }
                break;
            case 3:
                if (timer >= 6f)
                {
                    InGameText.Instance?.ShowText("种植更多的植物，抵御僵尸的入侵吧！", 5f, -400f);
                    TutorOver();
                }
                break;
        }
    }
    private void TutorUpdate24()
    {
        if (board == null) return;
        switch (progress)
        {
            case 0:
                if (timer >= 0.5f)
                {
                    InGameText.Instance?.ShowText("让我们来看看僵尸的一种新状态：红温", 4f, -400f);
                    progress = 1;
                    timer = 0f;
                }
                break;
            case 1:
                if (timer >= 4f)
                {
                    InGameText.Instance?.ShowText("当僵尸处于红温状态时会额外受到50%的伤害", 5f, -400f);
                    progress = 2;
                    timer = 0f;
                }
                break;
            case 2:
                if (timer >= 5f)
                {
                    InGameText.Instance?.ShowText("红温的僵尸死亡时会对附近的僵尸造成100点伤害并传递红温效果", 6f, -400f);
                    CreateZombie.Instance?.SetZombie(9, 2, 1, transform.position.x, false);
                    progress = 3;
                    timer = 0f;
                }
                break;
            case 3:
                if (timer >= 6f)
                {
                    InGameText.Instance?.ShowText("种植更多的植物，抵御僵尸的入侵吧！", 5f, -400f);
                    TutorOver();
                }
                break;
        }
    }
    private void TutorUpdate30()
    {
        if (board == null) return;
        switch (progress)
        {
            case 0:
                if (timer >= 0.5f)
                {
                    InGameText.Instance?.ShowText("让我们来看看路灯花的新系统：光照系统", 4f, -400f);
                    progress = 1;
                    timer = 0f;
                }
                break;
            case 1:
                if (timer >= 4f)
                {
                    InGameText.Instance?.ShowText("路灯花会以自己为中心3x3范围的格子提供1点光照等级", 5f, -400f);
                    progress = 2;
                    timer = 0f;
                }
                break;
            case 2:
                if (timer >= 5f)
                {
                    InGameText.Instance?.ShowText("光照越高，植物就越强，一般的光系植物在3点光照等级达到最强状态", 6f, -400f);
                    progress = 3;
                    timer = 0f;
                }
                break;
            case 3:
                if (timer >= 6f)
                {
                    InGameText.Instance?.ShowText("路灯花的融合植物在路灯花的影响下会变得更加强大", 5f, -400f);
                    CreateZombie.Instance?.SetZombie(9, 2, 5, transform.position.x, false);
                    progress = 4;
                    timer = 0f;
                }
                break;
            case 4:
                if (timer >= 5f)
                {
                    InGameText.Instance?.ShowText("光系植物在路灯花的影响下会变得更加强大，种植更多的植物，抵御僵尸的入侵吧！", 5f, -400f);
                    TutorOver();
                }
                break;
        }
    }
    private void TutorUpdate35()
    {
        if (board == null) return;
        switch (progress)
        {
            case 0:
                if (timer >= 0.5f)
                {
                    InGameText.Instance?.ShowText("让我们来看看磁力菇带来的新系统\n磁力系统", 6f, -400f);
                    progress = 1;
                    timer = 0f;
                }
                break;
            case 1:
                if (timer >= 6f)
                {
                    InGameText.Instance?.ShowText("如果一株磁性植物周围8格有另一株磁性植物\n则称两个植物处于同一个磁力系统中，并且中间会有白线连接", 12f, -400f);
                    progress = 2;
                    timer = 0f;
                }
                break;
            case 2:
                if (timer >= 12f)
                {
                    InGameText.Instance?.ShowText("只要磁力链没有断开，都看成在是同一个磁力系统中", 6f, -400f);
                    progress = 3;
                    timer = 0f;
                }
                break;
            case 3:
                if (timer >= 6f)
                {
                    InGameText.Instance?.ShowText("同一磁力系统中可容纳无限多株植物，可在中间补充植物将两个系统连起来", 6f, -400f);
                    progress = 4;
                    timer = 0f;
                }
                break;
            case 4:
                if (timer >= 6f)
                {
                    InGameText.Instance?.ShowText("部分植物如超级杨桃等会受到磁力系统的影响\n种植更多的植物，抵御僵尸的入侵吧！", 5f, -400f);
                    TutorOver();
                }
                break;
        }
    }
    private void TutorUpdate4()
    {
        if (board == null) return;
        switch (progress)
        {
            case 0:
                if (timer >= 0.5f)
                {
                    InGameText.Instance?.ShowText("恭喜你解锁了手套，这是非常重要的道具", 4f, -400f);
                    progress = 1;
                    timer = 0f;
                }
                break;
            case 1:
                if (timer >= 4f)
                {
                    InGameText.Instance?.ShowText("使用手套可以挪动植物，也可以使用手套挪动植物进行融合", 5f, -400f);
                    progress = 2;
                    timer = 0f;
                }
                break;
            case 2:
                if (timer >= 5f)
                {
                    ClearPlant(1, 2);
                    ClearPlant(2, 2);
                    CreatePlant.Instance?.SetPlant(1, 2, (int)PlantType.TwinFlower, isFreeSet: true);
                    CreatePlant.Instance?.SetPlant(2, 2, (int)PlantType.WallNut, isFreeSet: true);
                    InGameText.Instance?.ShowText("现在试试将这个双子向日葵移动到坚果后面去", 60f, -400f);
                    progress = 3;
                    timer = 0f;
                }
                break;
            case 3:
                if (Lawnf.Get1x1Plants(1, 2).Count == 0 && timer >= 1f)
                {
                    InGameText.Instance?.ShowText("你已经学会使用手套了！种植更多的植物，抵御僵尸的入侵吧！", 5f, -400f);
                    TutorOver();
                }
                break;
        }
    }
    private void TutorUpdate42()
    {
        if (board == null) return;
        switch (progress)
        {
            case 0:
                if (timer >= 0.5f)
                {
                    InGameText.Instance?.ShowText("让我们来看看金盏花带来的新系统\n金钱系统", 5f, -400f);
                    progress = 1;
                    timer = 0f;
                }
                break;
            case 1:
                if (timer >= 5f)
                {
                    InGameText.Instance?.ShowText("种植金盏花会在屏幕左下角启用钱币", 5f, -400f);
                    progress = 2;
                    timer = 0f;
                }
                break;
            case 2:
                if (timer >= 5f)
                {
                    board.GetMoney(1000f);
                    InGameText.Instance?.ShowText("赚的钱可以对银植物升级\n点击屏幕左下角的咖啡豆，对卷心菜使用吧", 15f, -400f);
                    progress = 3;
                    timer = 0f;
                }
                break;
            case 3:
                if (timer >= 8f)
                {
                    InGameText.Instance?.ShowText("升级时植物会释放一次大招，给予金植物也可以释放大招\n同时每次花钱都能赠送阳光！", 9f, -400f);
                    progress = 4;
                    timer = 0f;
                }
                break;
            case 4:
                if (timer >= 9f)
                {
                    board.GetMoney(4000f);
                    InGameText.Instance?.ShowText("在金盆上给植物释放大招时会根据花费联动其他金盆上的植物释放大招\n现在试试给金玉米投手释放大招", 9f, -400f);
                    progress = 5;
                    timer = 0f;
                }
                break;
            case 5:
                if (timer >= 9f)
                {
                    InGameText.Instance?.ShowText("种植更多的植物，抵御僵尸的入侵吧！", 5f, -400f);
                    TutorOver();
                }
                break;
        }
    }
    private void TutorUpdate7()
    {
        if (board == null) return;
        switch (progress)
        {
            case 0:
                if (timer >= 0.5f)
                {
                    InGameText.Instance?.ShowText("礼盒，能开出全部的基础植物", 4f, -400f);
                    progress = 1;
                    timer = 0f;
                }
                break;
            case 1:
                if (timer >= 4f)
                {
                    ClearPlant(2, 2);
                    CreatePlant.Instance?.SetPlant(2, 2, (int)PlantType.DoubleShooter, isFreeSet: true);
                    SetMissionCard(1, 2, PlantType.Present);
                    InGameText.Instance?.ShowText("现在试试将礼盒放到这个双发射手上", 60f, -400f);
                    progress = 2;
                    timer = 0f;
                }
                break;
            case 2:
                if (timer >= 2f)
                {
                    InGameText.Instance?.ShowText("注意看1路有一个樱桃读报僵尸！用樱桃坚果防御他的子弹吧！", 10f, -400f);
                    if (CreateZombie.Instance != null)
                        missionZombie = CreateZombie.Instance.SetZombie(9, 0, 104, transform.position.x, false)?.GetComponent<Zombie>();
                    progress = 3;
                    timer = 0f;
                }
                break;
            case 3:
                if (missionZombie == null || missionZombie.theStatus == 1 || timer >= 12f)
                {
                    InGameText.Instance?.ShowText("你已经学会了如何使用礼盒！让我们进行下一步吧！", 4f, -400f);
                    InGameText.Instance?.ShowText("干得好！种植更多的植物，抵御僵尸的入侵吧！", 5f, -400f);
                    TutorOver();
                }
                break;
        }
    }
    private void TutorUpdate8()
    {
        if (board == null) return;
        switch (progress)
        {
            case 0:
                if (timer >= 0.5f)
                {
                    InGameText.Instance?.ShowText("你是否想过把僵尸的装备放到植物身上？", 4f, -400f);
                    progress = 1;
                    timer = 0f;
                }
                break;
            case 1:
                if (timer >= 4f)
                {
                    InGameText.Instance?.ShowText("铁系植物！你前期的好伙伴！", 4f, -400f);
                    if (CreateZombie.Instance != null)
                        missionZombie = CreateZombie.Instance.SetZombie(9, 0, 4, transform.position.x, false)?.GetComponent<Zombie>();
                    progress = 2;
                    timer = 0f;
                }
                break;
            case 2:
                if (timer >= 4f)
                {
                    InGameText.Instance?.ShowText("击败1路这个铁桶坚果僵尸！注意不要使用樱桃炸弹和大嘴花！", 15f, -400f);
                    progress = 3;
                    timer = 0f;
                }
                break;
            case 3:
                if (missionZombie == null || missionZombie.theStatus == 1 || timer >= 15f)
                {
                    InGameText.Instance?.ShowText("点击僵尸掉落的铁桶，放到豌豆射手或者坚果墙上吧！", 8f, -400f);
                    InGameText.Instance?.ShowText("种植更多的植物，抵御僵尸的入侵吧！", 5f, -400f);
                    TutorOver();
                }
                break;
        }
    }
    private void Update()
    {
        if (GameAPP.theGameStatus != 0 || !enabled) return;
        if (ReferenceEquals(board, null)) board = Board.Instance;
        if (board == null || board != Board.Instance || !board.boardTag.isTutor) return;
        timer += Time.deltaTime;
        switch (id)
        {
            case 1: TutorUpdate1(); break;
            case 4: TutorUpdate4(); break;
            case 7: TutorUpdate7(); break;
            case 8: TutorUpdate8(); break;
            case 10: TutorUpdate10(); break;
            case 13: TutorUpdate13(); break;
            case 15: TutorUpdate15(); break;
            case 22: TutorUpdate22(); break;
            case 24: TutorUpdate24(); break;
            case 30: TutorUpdate30(); break;
            case 35: TutorUpdate35(); break;
            case 42: TutorUpdate42(); break;
        }
    }
}
