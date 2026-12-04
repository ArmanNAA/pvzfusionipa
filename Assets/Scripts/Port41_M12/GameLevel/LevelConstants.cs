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

namespace GameLevel
{
    public static class LevelConstants
    {
        public const string JsonExtension = "*.json";
        public const int DefaultStartSun = 500;
        public const int DefaultMaxWave = 10;
        public const int DefaultCardCount = 14;
        public const string ErrorDeserializeFailed = "反序列化失败，数据为空";
        public const string WarningOverwriteFile = "已经有一个同名文件了，这次会覆盖他";

        public static string LevelFolderPath => System.IO.Path.Combine(EvolutionSaveProfiles.Current.LegacySaves().DirectoryPath, "CustomLevels");

    }
}
