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

namespace OpenBLive.Runtime
{
    [Serializable]
    public class BLiveConfig
    {
        [Serializable]
        public class Record
        {
        public string openId;
        public long restTime;
        
        public Record() { }
        
        }

        public SpawnMode spawnMode;
        public int maxZombieCount;
        public int likePerSpawn;
        public int damMaxPerSpawn;
        public int baseBulletDamage;
        public List<Record> scTimes = new List<Record>();
        public bool scMode;

        public BLiveConfig()
        {
        }
        public void AddScCount(string openId, long count)
        {
            if (string.IsNullOrEmpty(openId) || count <= 0) return;
            scTimes ??= new List<Record>();
            int idx = scTimes.FindIndex(r => r != null && r.openId == openId);
            if (idx >= 0)
            {
                var record = scTimes[idx];
                long remaining = Math.Max(0L, record.restTime);
                record.restTime = remaining > long.MaxValue - count ? long.MaxValue : remaining + count;
            }
            else scTimes.Add(new Record { openId = openId, restTime = count });
        }
        public bool HasScCount(string openId)
        {
            if (string.IsNullOrEmpty(openId) || scTimes == null) return false;
            int idx = scTimes.FindIndex(r => r != null && r.openId == openId);
            return idx >= 0 && scTimes[idx].restTime > 0;
        }
        public void UseScCount(string openId, int count)
        {
            if (string.IsNullOrEmpty(openId) || count <= 0 || scTimes == null) return;
            int idx = scTimes.FindIndex(r => r != null && r.openId == openId);
            if (idx >= 0)
            {
                var record = scTimes[idx];
                record.restTime = Math.Max(0L, Math.Max(0L, record.restTime) - count);
            }
        }
    }
}
