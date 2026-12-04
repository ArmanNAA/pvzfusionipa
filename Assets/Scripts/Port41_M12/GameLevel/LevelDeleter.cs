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
    public class LevelDeleter
    {
        private readonly LevelRegistry registry;

        public LevelDeleter(LevelRegistry registry)
        {
            this.registry = registry;
        }
        public bool DeleteLevel(LevelType levelType, int levelNumber)
        {
            if (!TryGetLevelFileName(levelType, levelNumber, out string fileName) || string.IsNullOrEmpty(fileName))
            {
                Debug.LogError("无法从注册表获取关卡名称");
                ShowAllName();
                return false;
            }
            string path = System.IO.Path.Combine(LevelConstants.LevelFolderPath, fileName + ".json");
            if (System.IO.File.Exists(path))
            {
                registry?.RemoveLevel(levelType, levelNumber);
                System.IO.File.Delete(path);
                InGameText.Instance?.ShowText("已删除关卡，请手动刷新关卡列表", 3f, -400f);
                return true;
            }
            InGameText.Instance?.ShowText(string.Format("文件不存在: {0}", path), 3f, -400f);
            return false;
        }
        private void ShowAllName()
        {
            if (registry == null || registry.DynamicLevels == null) return;
            foreach (var kv in registry.DynamicLevels)
            {
                if (kv.Value != null) Debug.Log(kv.Value.Name);
            }
        }
        private bool TryGetLevelFileName(LevelType levelType, int levelNumber, out string fileName)
        {
            fileName = null;
            if (registry != null && registry.DynamicLevels != null
                && registry.DynamicLevels.TryGetValue((levelType, levelNumber), out var data)
                && data is CustomLevelData custom)
            {
                fileName = !string.IsNullOrEmpty(custom.Name) ? custom.Name : custom.levelId;
                return !string.IsNullOrEmpty(fileName);
            }
            return false;
        }
    }
}
