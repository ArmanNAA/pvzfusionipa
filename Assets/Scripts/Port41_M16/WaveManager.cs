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

public static class WaveManager
{
    public static int GetMaxWave(LevelType levelType, int level)
    {
        if (GameLevel.LevelManager.TryGetLevelData(levelType, level, out var ld) && ld != null && ld.MaxWave > 0)
        {
            return ld.MaxWave;
        }
        switch (levelType)
        {
            case LevelType.Advanture: return InitAdvWave(level);
            case LevelType.Challenge: return InitChallengeWave(level);
            case LevelType.Survival: return InitSurvivalWave(level);
            default: return 20;
        }
    }
    private static int GetNewAdvantureMaxWave(int levelNumber)
    {
        return levelNumber >= 10 ? 30 : 20;
    }
    private static int InitAdvWave(int theLevelNumber)
    {
        int mod = ((theLevelNumber - 1) % 6 + 6) % 6;
        if (mod >= 4) return 40;
        if (mod >= 2) return 30;
        return mod == 1 ? 20 : 10;
    }
    private static int InitChallengeWave(int theLevelNumber)
    {
        switch ((ChallengeLevel)theLevelNumber)
        {
            case ChallengeLevel.BilliardBall:
            case ChallengeLevel.LoonGame:
                return 20;
            case ChallengeLevel.BilliardBall2:
            case ChallengeLevel.BilliardBall3:
                return 40;
            case ChallengeLevel.BrickBall:
            case ChallengeLevel.BrickEndless:
            case ChallengeLevel.BrickBall2:
                return 100;
            default:
                return theLevelNumber >= 40 ? 40 : 30;
        }
    }
    private static int InitSurvivalWave(int theLevelNumber)
    {
        return theLevelNumber >= 6 ? 20 : 10;
    }
}
