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

namespace GameLevel.RogueShooting
{
    [Serializable]
    public class RogueShootingData
    {
        public int godCoins;
        public List<PlantType> unlockedPlants = new List<PlantType>();
        public List<string> unlockedRoutes = new List<string>();
        public List<string> unlockedTacticMaxEntries = new List<string>();
        public int unlockVersion;
        public bool hasPurchasedAlmanacUnlock;
        public ShootingLegacyCompensationState legacyGodCoinCompensation;
        public int victoryTimes;
        public List<DataRecord<PlantType>> plant = new List<DataRecord<PlantType>>();
        public List<DataRecord<int>> difficultyWin = new List<DataRecord<int>>();
        public List<DataRecord<int>> stageWins = new List<DataRecord<int>>();
        public List<TravelDebuff> randomDebuffs = new List<TravelDebuff>();
        public int maxStage;

        public RogueShootingData()
        {
        }
        public string DifficultyDescription(int difficulty)
        {
            int count = GetValue(difficultyWin, difficulty);
            return count > 0 ? string.Format("该难度已经通关了{0}次", count) : "该难度下还没有通关过";
        }
        public List<TravelDebuff> GetRandomZombieBuffs()
        {
            if (randomDebuffs == null) randomDebuffs = new List<TravelDebuff>();
            if (randomDebuffs.Count > 0) return randomDebuffs;

            var pool = Enum.GetValues(typeof(TravelDebuff))
                .Cast<TravelDebuff>()
                .Where(d => (int)d >= 10000)
                .ToList();
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }
            randomDebuffs = pool.Take(5).ToList();
            return randomDebuffs;
        }
        public static List<TravelDebuff> GetRandomZombieBuffs(int count)
        {
            var pool = Enum.GetValues(typeof(TravelDebuff))
                .Cast<TravelDebuff>()
                .Where(d => (int)d >= 10000)
                .ToList();
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }
            return count > 0 ? pool.Take(count).ToList() : pool;
        }
        public int GetValue<T>(List<DataRecord<T>> saves, T element)
        {
            if (saves == null) return 0;
            var rec = saves.FirstOrDefault(r => r != null && EqualityComparer<T>.Default.Equals(r.element, element));
            return rec != null ? rec.victoryTimes : 0;
        }
        public void OnBoardWin(ShootingManager manager)
        {
            victoryTimes++;
            if (randomDebuffs == null) randomDebuffs = new List<TravelDebuff>();
            randomDebuffs.Clear();
            if (manager == null) return;

            if (manager.YourPlants != null)
            {
                foreach (var p in manager.YourPlants)
                    Record(plant, p);
            }
            Record(difficultyWin, manager.difficulty);
            Record(stageWins, manager.maxStage);
        }
        private void Record<T>(List<DataRecord<T>> saves, T element)
        {
            if (saves == null) return;
            var rec = saves.FirstOrDefault(r => r != null && EqualityComparer<T>.Default.Equals(r.element, element));
            if (rec == null)
            {
                rec = new DataRecord<T> { element = element, victoryTimes = 0 };
                saves.Add(rec);
            }
            rec.victoryTimes++;
        }
        public string StageDescription(int difficulty)
        {
            int count = GetValue(stageWins, difficulty);
            return count > 0 ? string.Format("该难度已经通关了{0}次", count) : "该难度下还没有通关过";
        }
    }
}
