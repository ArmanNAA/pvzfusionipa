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

public class MinesweeperData : ScriptableObject
{
    [Header("地雷配置")]
    [Range(0, 0.5f)]
    [Tooltip("地雷密度（0-1之间）")]
    public float mineDensity;
    [Tooltip("地雷伤害")]
    public int mineDamage;
    [Tooltip("地雷爆炸半径")]
    public float explosionRadius;
    [Header("奖励配置")]
    [Tooltip("完成扫雷奖励的金钱")]
    public int rewardMoney;
    [Tooltip("完成扫雷奖励的卡片类型")]
    public PlantType rewardPlantType;
    [Header("视觉效果")]
    [Tooltip("是否显示数字坚果")]
    public bool showNumberNuts;
    [Tooltip("地雷爆炸特效路径")]
    public string explosionEffectPath;
    [Header("游戏规则")]
    [Tooltip("是否允许踩到地雷后继续游戏")]
    public bool continueAfterMineHit;
    [Tooltip("是否在打开第一个格子时生成地雷（保证第一格安全）")]
    public bool safeFirstHit;
    [Tooltip("是否启用标记功能（右键标记疑似地雷）")]
    public bool enableFlagging;

    public MinesweeperData()
    {
    }
}
