using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    public class CustomLevelData : LevelData
    {
        private readonly Dictionary<int, CustomPlantStats> plantStats = new Dictionary<int, CustomPlantStats>();
        private readonly Dictionary<int, int> plantCosts = new Dictionary<int, int>();
        public string levelId;
        public bool edit;

        public Action<Board> CustomOnAnimUIOver { get; set; }
        public Action<Board> CustomOnBoardAwake { get; set; }
        public Action<Board> CustomOnBoardStart { get; set; }
        public Action<Plant> CustomReinforcePlant { get; set; }
        public Action<Zombie> CustomReinforceZombie { get; set; }
        public override LevelType LevelType => (LevelType)11;
        public SerializedLevelData SerializedLevelData { get; set; }
        public override int StartSun => SerializedLevelData?.startSun ?? base.StartSun;
        public override IReadOnlyList<SavePlantData> InitialPlants =>
            (IReadOnlyList<SavePlantData>)SerializedLevelData?.plants ?? base.InitialPlants;
        public override Dictionary<int, int> PlantCostOverrides => plantCosts.Count > 0 ? plantCosts : null;

        public CustomLevelData() { }

        internal void SetPlantStats(List<CustomPlantStats> stats)
        {
            if (stats == null) return;
            foreach (var entry in stats)
            {
                if (entry == null || (int)entry.thePlantType < 0 || entry.maxHealth <= 0) continue;
                int id = (int)entry.thePlantType;
                if (plantStats.TryAdd(id, entry) && entry.cost >= 0)
                    plantCosts.Add(id, entry.cost);
            }
        }

        public override bool CustomSpawn(Board board)
        {
            if (board == null || board.createZombie == null || OrderedSpawns == null) return false;
            int authoredWave = UsesOneBasedSpawns() ? board.theWave : board.theWave - 1;
            var group = OrderedSpawns.FindLast(entry => entry != null && entry.wave == authoredWave
                && entry.Zombies.Count > 0);
            if (group == null) return false;

            board.boardEntity ??= new BoardEntity();
            var spawns = group.Zombies.ToArray();
            float progressHealth = 0f;
            foreach (var spawn in spawns)
            {
                if (spawn == null || (int)spawn.zombieType < 0) continue;
                int row = spawn.row;
                if (row < 0 || row >= board.roadNum)
                    row = SelectRandomSpawnRow(board, spawn.zombieType);
                if (row < 0) continue;
                var unit = board.SpawnWaveZombie((int)spawn.zombieType, row);
                if (unit == null || !unit.TryGetComponent<Zombie>(out var zombie)) continue;
                if (board.isEndless || board.boardTag.ultimateEndless)
                    board.SetHealthInTravel(zombie);
                if (board.isEndless)
                    board.GetPoint(Mathf.Min(1.5f, zombie.TotalAllHealth / 10000f), true);
                if (board.theWave % 10 == 0)
                    board.OnNaturalGoldLeader(zombie);
                if (zombie is global::BungiZombie bungee && board.boardTag.bungiBattle)
                {
                    if (UnityEngine.Random.Range(0, 10) != 1) bungee.SetZombie();
                }
                else
                    board.boardEntity.AddWaveZombie(board.theWave, zombie);
                board.zombieTotalHealth += (int)zombie.theHealth + zombie.theFirstArmorHealth + zombie.theSecondArmorHealth;
                progressHealth += zombie.CurrentFirstHealth + zombie.theFirstArmorHealth * 0.2f;
            }
            board.zombieCurrentWaveHealth = board.isEndless ? progressHealth * 0.35f
                : (board.theWave + 1) % 10 != 0 ? progressHealth * UnityEngine.Random.Range(0.4f, 0.65f) : 0f;
            if (board.boardTag.bungiBattle)
            {
                board.zombieSpawnHealth = 1f;
                board.zombieCurrentWaveHealth = 0f;
            }
            return true;
        }

        private bool UsesOneBasedSpawns()
        {
            switch (SerializedLevelData?.orderedSpawnWaveIndex)
            {
                case OrderedSpawnWaveIndex.OneBased: return true;
                case OrderedSpawnWaveIndex.ZeroBased: return false;
            }
            // Live's editor writes zero-based waves. The PC editor can write MaxWave itself.
            return MaxWave > 0 && OrderedSpawns.Exists(entry => entry != null && entry.wave == MaxWave)
                && !OrderedSpawns.Exists(entry => entry != null && (entry.wave == 0
                    || (entry.zombies?.Count > 0 && entry.zombiesWithRow?.Count > 0)));
        }

        private static int SelectRandomSpawnRow(Board board, ZombieType zombieType)
        {
            if (board.roadType == null) return -1;
            int id = (int)zombieType;
            bool canSwim = CreateZombie.CanSpawnOnWater(id);
            bool requiresWater = (id == 14 || id == 17 || id == 19 || id == 200 || TypeMgr.WaterZombie(zombieType))
                && !TypeConfiguration.ToLand.ContainsKey(id);
            int chosen = -1;
            int available = 0;
            int rowCount = Math.Min(board.roadNum, board.roadType.Length);
            for (int row = 0; row < rowCount; row++)
            {
                if (board.disAllowSetZombie != null && row < board.disAllowSetZombie.Length && board.disAllowSetZombie[row])
                    continue;
                int terrain = board.roadType[row];
                if (terrain == 7 || (terrain == 1 && !canSwim)
                    || (terrain != 1 && terrain != 5 && requiresWater)
                    || (terrain == 5 && TypeMgr.IsDriverZombie(zombieType)))
                    continue;
                if (UnityEngine.Random.Range(0, ++available) == 0)
                    chosen = row;
            }
            return chosen;
        }

        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            CustomOnAnimUIOver?.Invoke(board);
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            CustomOnBoardAwake?.Invoke(board);
            if (edit) SetupEditorMode(board);
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            CustomOnBoardStart?.Invoke(board);
            if (edit) SetupEditorUI(board);
        }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant != null && plantStats.TryGetValue(plant.thePlantType, out var stats))
            {
                var state = plant.GetExtraState();
                if (state.customLevelMaxHealth != stats.maxHealth)
                {
                    float health = plant.thePlantMaxHealth > 0 ? (float)plant.thePlantHealth / plant.thePlantMaxHealth : 1f;
                    state.customLevelMaxHealth = stats.maxHealth;
                    plant.thePlantMaxHealth = stats.maxHealth;
                    plant.thePlantHealth = Mathf.Clamp(Mathf.RoundToInt(health * stats.maxHealth), 0, stats.maxHealth);
                }
                if (stats.attackDamage >= 0) state.baseAttackDamageOverride = stats.attackDamage;
                if (stats.attackInterval >= 0f && !float.IsInfinity(stats.attackInterval))
                    plant.thePlantAttackInterval = stats.attackInterval;
                if (stats.produceInterval >= 0f && !float.IsInfinity(stats.produceInterval))
                    plant.thePlantProduceInterval = stats.produceInterval;
            }
            base.ReinforcePlant(plant);
            CustomReinforcePlant?.Invoke(plant);
        }

        public override void ReinforceZombie(Zombie zombie)
        {
            base.ReinforceZombie(zombie);
            CustomReinforceZombie?.Invoke(zombie);
        }

        private void SetupEditorMode(Board board)
        {
            if (board == null) return;
            board.boardTag.customEdit = true;
            board.boardTag.disableSelectCard = false;
        }

        private void SetupEditorUI(Board board)
        {
            if (board == null) return;
            board.freeCD = true;
            InGameText.Instance?.ShowText("在这里种植的植物会在关卡开始时直接出现\n设置词条可在关卡开始时获得这些词条", 15f, -400f);
            SetupLevelEndSave(board);
        }

        private void SetupLevelEndSave(Board board)
        {
            if (board == null) return;
            var saver = new LevelSaver(LevelManager.registry ?? new LevelRegistry());
            board.DieEvent.AddListener(() =>
            {
                if (SerializedLevelData == null) return;
                try
                {
                    saver.SaveLevel(SerializedLevelData);
                }
                catch (Exception error) when (error is IOException || error is InvalidDataException
                    || error is UnauthorizedAccessException || error is NotSupportedException)
                {
                    Debug.LogWarning("无法保存自定义关卡：" + error.Message);
                }
            });
        }
    }
}
