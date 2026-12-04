using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NewPVZ.GameLevel
{
    public sealed class DaytimeProgress
    {
        public sealed class Reward
        {
            public Level Level { get; }
            public PlantType? NewPlant { get; }
            public int PickCount { get; }
            public IReadOnlyList<PlantFusionRecipes.Recipe> Options { get; }

            internal Reward(Level level, PlantType? newPlant, int pickCount, List<PlantFusionRecipes.Recipe> options)
            {
                Level = level;
                NewPlant = newPlant;
                PickCount = pickCount;
                Options = (options ?? new List<PlantFusionRecipes.Recipe>()).AsReadOnly();
            }
        }

        internal const int mainLevelCount = 10;
        private const int maxOffers = 5;

        private static readonly PlantType[] baseOrder = new[]
        {
            PlantType.Peashooter,
            PlantType.Sunflower,
            PlantType.CherryBomb,
            PlantType.Wallnut,
            PlantType.PotatoMine,
            PlantType.Chomper,
        };

        private static readonly PlantType[] initialRecipeResults = new[]
        {
            PlantType.Repeater,
            PlantType.GatlingPea,
        };

        private static readonly IReadOnlyList<PlantType> basicPlants = Array.AsReadOnly(baseOrder);
        private static readonly Level[] levelOrder = (Level[])Enum.GetValues(typeof(Level));

        private readonly PlantType[] plantOrder;
        private readonly List<PlantFusionRecipes.Recipe>[] recipeGroups;
        private readonly Dictionary<Level, LevelData> levelsById;
        private readonly Dictionary<Level, PlantType> fixedUnlocks;
        private readonly HashSet<PlantType> fixedRecipeRewards;
        private readonly Dictionary<PlantType, List<PlantFusionRecipes.Recipe>> recipesByResult;
        private readonly HashSet<PlantType> unlockedPlants;
        private readonly HashSet<PlantType> unlockedRecipes;
        private readonly NewPlayerSave save;
        private readonly List<Level> completedLevels;
        private readonly List<Level> rewardedLevels;
        private bool canSave;

        internal IReadOnlyList<PlantType> BasePlantCatalog { get; }
        public static IReadOnlyList<PlantType> BasicPlants => basicPlants;
        internal static IReadOnlyList<PlantType> AllBasePlants => basicPlants;
        internal GameConfig Config { get; }
        public Reward PendingReward { get; private set; }

        public int ClearedCount => completedLevels.Count;

        public Level CurrentLevel
        {
            get
            {
                for (int i = 0; i < levelOrder.Length; i++)
                {
                    if (!completedLevels.Contains(levelOrder[i]))
                        return levelOrder[i];
                }
                return levelOrder.Length > 0 ? levelOrder[levelOrder.Length - 1] : Level.Day1;
            }
        }

        internal Level? NextMainLevel
        {
            get
            {
                int limit = Math.Min(mainLevelCount, levelOrder.Length);
                for (int i = 0; i < limit; i++)
                {
                    if (!completedLevels.Contains(levelOrder[i]))
                        return levelOrder[i];
                }
                return null;
            }
        }

        public DaytimeProgress()
            : this(NewPlayerSave.GetPlayerSaveDirectory(), LevelManager.CreateLevelData().Values)
        {
        }

        internal DaytimeProgress(string saveDirectory)
            : this(saveDirectory, LevelManager.CreateLevelData().Values)
        {
        }

        internal DaytimeProgress(string saveDirectory, IEnumerable<LevelData> levels)
        {
            recipesByResult = new Dictionary<PlantType, List<PlantFusionRecipes.Recipe>>();
            unlockedPlants = new HashSet<PlantType> { PlantType.Peashooter };
            unlockedRecipes = new HashSet<PlantType>();
            completedLevels = new List<Level>();
            rewardedLevels = new List<Level>();
            canSave = true;
            Config = new GameConfig();
            save = new NewPlayerSave(saveDirectory);

            List<LevelData> levelList = levels != null ? levels.ToList() : new List<LevelData>();
            levelsById = levelList.Where(l => l != null).ToDictionary(l => l.Level);
            fixedUnlocks = levelList
                .Where(l => l != null && l.UnlockedReward.HasValue)
                .ToDictionary(l => l.Level, l => l.UnlockedReward.Value);

            PlantFusionRecipes recipeAsset = Resources.Load<PlantFusionRecipes>("second/data/PlantFusionRecipes");
            if (recipeAsset == null)
                throw new InvalidOperationException("缺少配方资源 Second/Data/PlantFusionRecipes");

            List<PlantFusionRecipes.Recipe> allRecipes = recipeAsset.recipes ?? new List<PlantFusionRecipes.Recipe>();
            HashSet<PlantType> recipeResults = new HashSet<PlantType>(allRecipes.Select(r => r.result));

            PlantType[] allPlantEnums = (PlantType[])Enum.GetValues(typeof(PlantType));
            IEnumerable<PlantType> extraBases = allPlantEnums
                .Where(p => !recipeResults.Contains(p) && p != PlantType.LoonNut && p != PlantType.LoonNut_explode)
                .OrderBy(p => (int)p);

            plantOrder = baseOrder.Concat(extraBases).Distinct().ToArray();
            BasePlantCatalog = Array.AsReadOnly(baseOrder);

            Dictionary<PlantType, int> orderIndex = new Dictionary<PlantType, int>();
            recipeGroups = new List<PlantFusionRecipes.Recipe>[plantOrder.Length];
            for (int i = 0; i < plantOrder.Length; i++)
            {
                orderIndex[plantOrder[i]] = i;
                recipeGroups[i] = new List<PlantFusionRecipes.Recipe>();
            }

            List<PlantFusionRecipes.Recipe> remaining = new List<PlantFusionRecipes.Recipe>(allRecipes);
            bool progressed = true;
            while (progressed && remaining.Count > 0)
            {
                progressed = false;
                for (int i = remaining.Count - 1; i >= 0; i--)
                {
                    PlantFusionRecipes.Recipe r = remaining[i];
                    if (!orderIndex.TryGetValue(r.basePlant, out int idxA) ||
                        !orderIndex.TryGetValue(r.targetPlant, out int idxB))
                    {
                        continue;
                    }

                    int tier = Math.Max(idxA, idxB);
                    if (!orderIndex.ContainsKey(r.result))
                        orderIndex[r.result] = tier;

                    if (!recipesByResult.TryGetValue(r.result, out List<PlantFusionRecipes.Recipe> routes))
                    {
                        routes = new List<PlantFusionRecipes.Recipe>();
                        recipesByResult[r.result] = routes;
                    }
                    routes.Add(r);

                    if (tier >= 0 && tier < recipeGroups.Length)
                        recipeGroups[tier].Add(r);

                    remaining.RemoveAt(i);
                    progressed = true;
                }
            }

            fixedRecipeRewards = new HashSet<PlantType>(fixedUnlocks.Values.Where(p => recipesByResult.ContainsKey(p)));
            unlockedRecipes.UnionWith(GetInitialRecipes());

            if (save.Exists)
            {
                NewPlayerSave.Data loaded = save.Read();
                if (loaded == null)
                {
                    canSave = false;
                }
                else
                {
                    canSave = Restore(loaded.daytime);
                    if (loaded.gameConfig != null)
                        Config.gameSpeed = loaded.gameConfig.gameSpeed;
                    if (!canSave)
                        Debug.LogWarning("NewPVZ 存档的冒险数据无效：" + save.FilePath);
                }
            }
        }

        private IEnumerable<PlantType> GetInitialRecipes()
        {
            return initialRecipeResults.Where(r => !fixedRecipeRewards.Contains(r) && recipesByResult.ContainsKey(r));
        }

        public bool IsBaseUnlocked(PlantType plant) => unlockedPlants.Contains(plant);

        public bool IsLevelCompleted(Level level) => completedLevels.Contains(level);

        public bool IsLevelUnlocked(Level level)
        {
            if (completedLevels.Contains(level))
                return true;
            if (!levelsById.TryGetValue(level, out LevelData data) || data == null)
                return false;
            return !data.PrerequisiteLevel.HasValue || IsLevelCompleted(data.PrerequisiteLevel.Value);
        }

        public bool IsRecipeUnlocked(PlantType result)
        {
            return unlockedRecipes.Contains(result) || !recipesByResult.ContainsKey(result);
        }

        private bool HasMaterial(PlantType plant)
        {
            return unlockedPlants.Contains(plant) || unlockedRecipes.Contains(plant);
        }

        internal IEnumerable<PlantFusionRecipes.Recipe> GetRecipes()
        {
            for (int i = 0; i < recipeGroups.Length; i++)
            {
                List<PlantFusionRecipes.Recipe> grp = recipeGroups[i];
                if (grp == null) continue;
                for (int j = 0; j < grp.Count; j++)
                    yield return grp[j];
            }
        }

        internal IEnumerable<PlantFusionRecipes.Recipe> GetUnlockedRecipes()
        {
            return GetRecipes().Where(r => unlockedRecipes.Contains(r.result));
        }

        internal IReadOnlyList<PlantFusionRecipes.Recipe> GetRecipeRoutes(PlantType result)
        {
            return recipesByResult.TryGetValue(result, out List<PlantFusionRecipes.Recipe> routes)
                ? routes.AsReadOnly()
                : Array.AsReadOnly(Array.Empty<PlantFusionRecipes.Recipe>());
        }

        internal bool TryGetNextRewardLevel(out Level level)
        {
            for (int i = 0; i < levelOrder.Length; i++)
            {
                Level l = levelOrder[i];
                if (completedLevels.Contains(l) && !rewardedLevels.Contains(l))
                {
                    level = l;
                    return true;
                }
            }
            level = default;
            return false;
        }

        private bool TryGetAvailableRecipe(PlantType result, out PlantFusionRecipes.Recipe recipe)
        {
            if (recipesByResult.TryGetValue(result, out List<PlantFusionRecipes.Recipe> routes))
            {
                for (int i = 0; i < routes.Count; i++)
                {
                    PlantFusionRecipes.Recipe r = routes[i];
                    if (HasMaterial(r.basePlant) && HasMaterial(r.targetPlant))
                    {
                        recipe = r;
                        return true;
                    }
                }
            }
            recipe = default;
            return false;
        }

        private void AddAvailableRecipes(List<PlantFusionRecipes.Recipe> group, List<PlantFusionRecipes.Recipe> pool)
        {
            if (group == null) return;
            for (int i = 0; i < group.Count; i++)
            {
                PlantFusionRecipes.Recipe item = group[i];
                if (unlockedRecipes.Contains(item.result) || fixedRecipeRewards.Contains(item.result))
                    continue;
                if (TryGetAvailableRecipe(item.result, out PlantFusionRecipes.Recipe available) &&
                    !pool.Any(p => p.result == available.result))
                {
                    pool.Add(available);
                }
            }
        }

        private void UnlockFixedReward(PlantType reward, HashSet<PlantType> plants, HashSet<PlantType> recipes)
        {
            if (recipesByResult.ContainsKey(reward))
                recipes.Add(reward);
            else
                plants.Add(reward);
        }

        internal PlantType? RecordVictory(LevelData level)
        {
            if (level == null) return null;
            PlantType? unlock = level.UnlockedReward;
            PlantType? newlyUnlocked = unlock.HasValue && !HasMaterial(unlock.Value) ? unlock : null;
            if (!RecordCompletion(level))
                return null;
            PrepareReward(level);
            return newlyUnlocked;
        }

        internal bool RecordCompletion(LevelData level)
        {
            if (level == null) return false;
            bool alreadyCompleted = completedLevels.Contains(level.Level);
            PlantType? unlock = level.UnlockedReward;
            if (alreadyCompleted && (!unlock.HasValue || HasMaterial(unlock.Value)))
                return true;

            List<Level> nextCompleted = new List<Level>(completedLevels);
            if (!alreadyCompleted)
                nextCompleted.Add(level.Level);

            HashSet<PlantType> nextPlants = new HashSet<PlantType>(unlockedPlants);
            HashSet<PlantType> nextRecipes = new HashSet<PlantType>(unlockedRecipes);
            if (unlock.HasValue)
                UnlockFixedReward(unlock.Value, nextPlants, nextRecipes);

            if (!canSave) return false;
            if (!WriteProgress(nextCompleted, rewardedLevels, nextPlants, nextRecipes, PendingReward, Config))
                return false;

            if (!alreadyCompleted && !completedLevels.Contains(level.Level))
                completedLevels.Add(level.Level);
            unlockedPlants.UnionWith(nextPlants);
            unlockedRecipes.UnionWith(nextRecipes);
            return true;
        }

        internal bool PrepareReward(LevelData level)
        {
            if (PendingReward != null) return false;
            if (!TryGetNextRewardLevel(out Level nextRewardLevel)) return false;
            if (level == null || level.Level != nextRewardLevel) return false;

            PlantType? newPlant = level.UnlockedReward;
            int baseIdx = newPlant.HasValue ? Array.IndexOf(plantOrder, newPlant.Value) : -1;
            int lastBaseIdx = Array.FindLastIndex(baseOrder, p => unlockedPlants.Contains(p));
            if (lastBaseIdx < 0) lastBaseIdx = 0;

            List<PlantFusionRecipes.Recipe> pool = new List<PlantFusionRecipes.Recipe>();
            if (baseIdx < 0)
            {
                List<PlantFusionRecipes.Recipe> tierGroup = recipeGroups[lastBaseIdx];
                bool allBaseUnlocked = baseOrder.All(p => unlockedPlants.Contains(p));
                int alreadyUnlockedCount = tierGroup.Count(r => unlockedRecipes.Contains(r.result));
                if (allBaseUnlocked && alreadyUnlockedCount >= (tierGroup.Count + 1) / 2)
                {
                    for (int i = 0; i < recipeGroups.Length; i++)
                        AddAvailableRecipes(recipeGroups[i], pool);
                }
                else
                {
                    AddAvailableRecipes(tierGroup, pool);
                }
            }
            else if (baseIdx < recipeGroups.Length)
            {
                AddAvailableRecipes(recipeGroups[baseIdx], pool);
            }

            (int offered, int pick) = level.FusionReward;
            int offerCount = Math.Min(Math.Max(0, offered), Math.Min(pool.Count, maxOffers));
            int pickCount = Math.Min(Math.Max(0, pick), offerCount);

            if (pickCount == 0)
                return CommitReward(level.Level, Array.Empty<PlantType>());

            for (int i = 0; i < offerCount; i++)
            {
                int swapIdx = UnityEngine.Random.Range(i, pool.Count);
                PlantFusionRecipes.Recipe tmp = pool[i];
                pool[i] = pool[swapIdx];
                pool[swapIdx] = tmp;
            }

            Reward reward = new Reward(level.Level, newPlant, pickCount, pool.GetRange(0, offerCount));
            if (!canSave) return false;
            if (!WriteProgress(completedLevels, rewardedLevels, unlockedPlants, unlockedRecipes, reward, Config))
                return false;

            PendingReward = reward;
            return true;
        }

        internal bool ClaimReward(Reward reward, IReadOnlyCollection<PlantType> selected)
        {
            if (reward == null || PendingReward == null || !ReferenceEquals(reward, PendingReward))
                return false;
            if (selected == null || selected.Count != reward.PickCount)
                return false;

            HashSet<PlantType> optionSet = new HashSet<PlantType>(reward.Options.Select(o => o.result));
            foreach (PlantType p in selected)
            {
                if (!optionSet.Contains(p))
                    return false;
            }

            if (!CommitReward(reward.Level, selected))
                return false;

            PendingReward = null;
            return true;
        }

        private bool CommitReward(Level level, IEnumerable<PlantType> selected)
        {
            HashSet<PlantType> nextRecipes = new HashSet<PlantType>(unlockedRecipes);
            if (selected != null)
                nextRecipes.UnionWith(selected);

            List<Level> nextRewarded = new List<Level>(rewardedLevels);
            if (!nextRewarded.Contains(level))
                nextRewarded.Add(level);

            if (!canSave) return false;
            if (!WriteProgress(completedLevels, nextRewarded, unlockedPlants, nextRecipes, null, Config))
                return false;

            unlockedRecipes.UnionWith(nextRecipes);
            if (!rewardedLevels.Contains(level))
                rewardedLevels.Add(level);
            return true;
        }

        internal bool ResetProgress()
        {
            List<Level> emptyLevels = new List<Level>();
            PlantType[] defaultPlants = new[] { PlantType.Peashooter };
            IEnumerable<PlantType> defaultRecipes = GetInitialRecipes();
            GameConfig defaultConfig = new GameConfig();
            return ReplaceProgress(emptyLevels, defaultPlants, defaultRecipes, defaultConfig);
        }

        internal bool PassAll()
        {
            List<Level> allLevels = levelOrder.Where(l => levelsById.ContainsKey(l)).ToList();
            IEnumerable<PlantType> allRecipes = recipesByResult.Keys.Union(fixedRecipeRewards);
            return ReplaceProgress(allLevels, plantOrder, allRecipes, Config);
        }

        private bool ReplaceProgress(List<Level> levels, IEnumerable<PlantType> plants, IEnumerable<PlantType> recipes, GameConfig gameConfig)
        {
            if (!WriteProgress(levels, levels, plants, recipes, null, gameConfig))
                return false;

            canSave = true;
            completedLevels.Clear();
            completedLevels.AddRange(levels);
            rewardedLevels.Clear();
            rewardedLevels.AddRange(levels);
            unlockedPlants.Clear();
            unlockedPlants.UnionWith(plants);
            unlockedRecipes.Clear();
            unlockedRecipes.UnionWith(recipes);
            PendingReward = null;
            if (gameConfig != null && Config != null)
                Config.gameSpeed = gameConfig.gameSpeed;
            return true;
        }

        private bool Restore(NewPlayerSave.DaytimeData data)
        {
            if (data == null || data.completedLevels == null || data.rewardedLevels == null ||
                data.unlockedPlants == null || data.unlockedRecipes == null)
            {
                return false;
            }

            HashSet<PlantType> restoredPlants = new HashSet<PlantType>(data.unlockedPlants);
            if (!restoredPlants.Contains(PlantType.Peashooter) || !restoredPlants.IsSubsetOf(plantOrder))
                return false;

            HashSet<Level> completedSet = new HashSet<Level>(data.completedLevels);
            HashSet<Level> rewardedSet = new HashSet<Level>(data.rewardedLevels);
            if (data.completedLevels.Any(l => !Enum.IsDefined(typeof(Level), l)) ||
                data.rewardedLevels.Any(l => !Enum.IsDefined(typeof(Level), l)))
            {
                return false;
            }
            if (!rewardedSet.IsSubsetOf(completedSet))
                return false;

            HashSet<PlantType> restoredRecipes = new HashSet<PlantType>(data.unlockedRecipes.Where(recipesByResult.ContainsKey));

            foreach (Level lvl in completedSet)
            {
                if (fixedUnlocks.TryGetValue(lvl, out PlantType fixedReward))
                    UnlockFixedReward(fixedReward, restoredPlants, restoredRecipes);
            }
            restoredRecipes.UnionWith(GetInitialRecipes());

            completedLevels.Clear();
            foreach (Level l in data.completedLevels.Distinct())
                completedLevels.Add(l);

            rewardedLevels.Clear();
            foreach (Level l in data.rewardedLevels.Distinct())
                rewardedLevels.Add(l);

            unlockedPlants.Clear();
            unlockedPlants.UnionWith(restoredPlants);
            unlockedRecipes.Clear();
            unlockedRecipes.UnionWith(restoredRecipes);
            // Recipe availability depends on both restored unlock sets.
            PendingReward = RestorePendingReward(data.pendingReward);
            return true;
        }

        private Reward RestorePendingReward(NewPlayerSave.PendingData pending)
        {
            if (pending == null || !completedLevels.Contains(pending.level) || rewardedLevels.Contains(pending.level) ||
                pending.options == null || pending.options.Length > maxOffers ||
                pending.pickCount <= 0 || pending.pickCount > pending.options.Length)
                return null;

            HashSet<PlantType> seen = new HashSet<PlantType>();
            List<PlantFusionRecipes.Recipe> options = new List<PlantFusionRecipes.Recipe>(pending.options.Length);
            foreach (PlantType result in pending.options)
            {
                if (!seen.Add(result) || unlockedRecipes.Contains(result) || fixedRecipeRewards.Contains(result) ||
                    !TryGetAvailableRecipe(result, out PlantFusionRecipes.Recipe recipe))
                    return null;
                options.Add(recipe);
            }

            PlantType? newPlant = fixedUnlocks.TryGetValue(pending.level, out PlantType plant) ? plant : (PlantType?)null;
            return new Reward(pending.level, newPlant, pending.pickCount, options);
        }

        internal void SaveGameConfig()
        {
            if (!canSave) return;
            WriteProgress(completedLevels, rewardedLevels, unlockedPlants, unlockedRecipes, PendingReward, Config);
        }

        internal void SaveNow()
        {
            if (!canSave) return;
            WriteProgress(completedLevels, rewardedLevels, unlockedPlants, unlockedRecipes, PendingReward, Config);
        }

        private bool WriteProgress(
            List<Level> completed,
            List<Level> rewarded,
            IEnumerable<PlantType> plants,
            IEnumerable<PlantType> recipes,
            Reward reward,
            GameConfig gameConfig)
        {
            NewPlayerSave.PendingData pending = null;
            if (reward != null)
            {
                pending = new NewPlayerSave.PendingData
                {
                    level = reward.Level,
                    pickCount = reward.PickCount,
                    newPlant = reward.NewPlant,
                    options = reward.Options.Select(o => o.result).ToArray()
                };
            }

            NewPlayerSave.Data saveData = new NewPlayerSave.Data
            {
                gameConfig = gameConfig ?? Config ?? new GameConfig(),
                daytime = new NewPlayerSave.DaytimeData
                {
                    completedLevels = new List<Level>(completed),
                    rewardedLevels = new List<Level>(rewarded),
                    unlockedPlants = plants.OrderBy(p => (int)p).ToArray(),
                    unlockedRecipes = recipes.OrderBy(p => (int)p).ToArray(),
                    pendingReward = pending
                }
            };

            return save.TryWrite(saveData);
        }
    }
}
