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
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;

namespace GameLevel.EventNodes
{
    public static class EventNodeDebug
    {
        public static bool EnableDebug;
        public static bool EnableWarning;
        public static bool EnableError;

        public static void Log(string message)
        {
            if (EnableDebug && !string.IsNullOrEmpty(message)) Debug.Log(message);
        }
        public static void LogError(string message)
        {
            if (EnableError && !string.IsNullOrEmpty(message)) Debug.LogError(message);
        }
        public static void LogWarning(string message)
        {
            if (EnableWarning && !string.IsNullOrEmpty(message)) Debug.LogWarning(message);
        }
    }
}
