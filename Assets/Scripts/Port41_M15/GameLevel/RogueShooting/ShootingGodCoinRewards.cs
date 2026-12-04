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
using UI;

namespace GameLevel.RogueShooting
{
    public static class ShootingGodCoinRewards
    {
        public const int EndlessRoundReward = 25;
        public const int MinimumProgressWaves = 15;

        public static int CalculateSettlement(int maxStage, bool hellMode, bool endless, int stage, int wave, bool won)
        {
            if (endless)
                return 0;

            int progress = GetProgressWaves(stage, wave);
            if (progress < MinimumProgressWaves)
                return 0;

            int victoryReward = GetVictoryReward(maxStage, hellMode);
            int totalWaves = GetTotalWaves(maxStage, hellMode);
            if (victoryReward == 0 || totalWaves == 0)
                return 0;

            if (won)
                return victoryReward;

            return (int)(((long)Math.Min(progress, totalWaves) * victoryReward) / (totalWaves * 2L));
        }
        public static int GetProgressWaves(int stage, int wave)
        {
            long completedStages = Math.Max(0L, (long)stage - 1) * 100L;
            int clampedWave = Math.Max(0, Math.Min(100, wave));
            return (int)Math.Min(int.MaxValue, completedStages + clampedWave);
        }
        public static int GetTotalWaves(int maxStage, bool hellMode)
        {
            if (hellMode)
                return 300;
            switch (maxStage)
            {
                case 0:
                case 1:
                    return 100;
                case 2:
                    return 200;
                case 3:
                    return 300;
                default:
                    return 0;
            }
        }
        public static int GetVictoryReward(int maxStage, bool hellMode)
        {
            if (hellMode)
                return 150;
            switch (maxStage)
            {
                case 0:
                    return 25;
                case 1:
                    return 50;
                case 2:
                    return 75;
                case 3:
                    return 100;
                default:
                    return 0;
            }
        }
    }
}
