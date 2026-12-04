using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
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
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

namespace GameLevel.Abyss
{
    public class AbyssManager : Singleton<AbyssManager>
    {
        public readonly Dictionary<ZombieBuff, ValueTuple<string, int>> ZombieBuffDescription =
            new Dictionary<ZombieBuff, ValueTuple<string, int>>();

        private static AbyssData data;
        private static EvolutionModeSaves dataStore;
        private readonly ConditionalWeakTable<Plant, object> reinforcedPlants = new ConditionalWeakTable<Plant, object>();
        private static readonly object Reinforced = new object();
        private Board activeBoard;
        private Board zombieBuffBoard;
        private Board rewardedBoard;
        private bool rewardNeedsSave;

        public static AbyssData Data
        {
            get
            {
                var current = EvolutionModeSaves.Current;
                if (dataStore != current)
                {
                    data = current.LoadAbyss();
                    dataStore = current;
                }
                return data;
            }
        }

        public bool SaveProgress() => data != null && dataStore == EvolutionModeSaves.Current && dataStore.SaveAbyss(data);

        internal static void ReleaseCachedData()
        {
            data = null;
            dataStore = null;
        }

        public AbyssManager()
        {
        }

        public void CreateItem()
        {
            var weights = new Dictionary<Quality, int>();
            int level = GameAPP.theBoardLevel;
            if (level >= 25)
            {
                weights[Quality.Default] = 20;
                weights[Quality.silver] = 50;
                weights[Quality.gold] = 20;
                weights[Quality.diamond] = 10;
            }
            else if (level >= 20)
            {
                weights[Quality.Default] = 25;
                weights[Quality.silver] = 55;
                weights[Quality.gold] = 10;
                weights[Quality.diamond] = 5;
            }
            else if (level >= 15)
            {
                weights[Quality.Default] = 30;
                weights[Quality.silver] = 60;
                weights[Quality.gold] = 10;
            }
            else if (level >= 10)
            {
                weights[Quality.Default] = 40;
                weights[Quality.silver] = 60;
            }
            else if (level >= 5)
            {
                weights[Quality.Default] = 80;
                weights[Quality.silver] = 20;
            }
            else
            {
                weights[Quality.Default] = 100;
            }

            Quality picked = weights.GetRandomKeyByWeight();
            string path = picked switch
            {
                Quality.silver => "ui/abyss/SilverTicket",
                Quality.gold => "ui/abyss/GoldTicket",
                Quality.diamond => "ui/abyss/DiamondTicket",
                _ => "ui/abyss/WoodenTicket"
            };
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null) return;
            Transform parent = Board.Instance != null ? Board.Instance.transform : null;
            var go = UnityEngine.Object.Instantiate(prefab, Vector3.zero, Quaternion.identity, parent);
            if (go == null) return;
            if (!go.TryGetComponent<DroppedItem>(out var dropped))
                dropped = go.AddComponent<DroppedItem>();
            if (!go.TryGetComponent<Collider2D>(out _))
                go.AddComponent<CircleCollider2D>().isTrigger = true;
            dropped.landY = -1f;
            dropped.onClick += item =>
            {
                if (item == null) return;
                item.onClick = null;
                ParticleManager.Instance?.SetParticle(ParticleType.PrizeSplat, (Vector2)item.transform.position, 11);
                GameAPP.PlaySound(66, 0.5f, 1f);
                InGameText.Instance?.ShowText("你获得了一张抽奖券", 3f, -400f);
                Data?.GetTicket(picked, 1);
                SaveProgress();
                SaveInfo.Instance?.SavePlayerData();
                item.Die();
            };
        }
        private void ApplyBuffEffect(Board board)
        {
            if (board == null) return;
            foreach (var p in Lawnf.GetAllPlants(board)) ReinforcePlant(p);
        }
        internal void ApplyZombieBuffs(Board board, int level)
        {
            if (board == null || board.config == null || ReferenceEquals(zombieBuffBoard, board)) return;
            zombieBuffBoard = board;
            UpdateZombieBuff();
            if (level <= 5 || Data == null) return;

            var config = board.config;
            foreach (var buff in Data.zombieBuffs)
            {
                switch (buff)
                {
                    case ZombieBuff.Health1:
                    case ZombieBuff.Health2:
                    case ZombieBuff.Health3:
                        config.zombieHealthMultiplier += (int)buff;
                        break;
                    case ZombieBuff.Damage1:
                    case ZombieBuff.Damage2:
                    case ZombieBuff.Damage3:
                        config.zombieDamageMultiplier += ((int)buff - (int)ZombieBuff.Damage1 + 1) * 2;
                        break;
                    case ZombieBuff.Speed1:
                    case ZombieBuff.Speed2:
                    case ZombieBuff.Speed3:
                        config.zombieSpeedMultiplier += (int)buff - (int)ZombieBuff.Speed1 + 1;
                        break;
                }
            }
        }

        internal static bool TryGetZombieBuffDescription(ZombieBuff buff, out ValueTuple<string, int> info)
        {
            switch (buff)
            {
                case ZombieBuff.Health1: info = ("强健体魄I：全体僵尸血量增加100%", 1); return true;
                case ZombieBuff.Health2: info = ("强健体魄II：全体僵尸血量增加200%", 2); return true;
                case ZombieBuff.Health3: info = ("强健体魄III：全体僵尸血量增加300%", 3); return true;
                case ZombieBuff.Damage1: info = ("怒不可遏I：全体僵尸攻击增加200%", 1); return true;
                case ZombieBuff.Damage2: info = ("怒不可遏II：全体僵尸攻击增加400%", 2); return true;
                case ZombieBuff.Damage3: info = ("怒不可遏III：全体僵尸攻击增加600%", 3); return true;
                case ZombieBuff.Speed1: info = ("迅捷如风I：全体僵尸速度增加100%", 1); return true;
                case ZombieBuff.Speed2: info = ("迅捷如风II：全体僵尸速度增加200%", 2); return true;
                case ZombieBuff.Speed3: info = ("迅捷如风III：全体僵尸速度增加300%", 3); return true;
                default: info = default; return false;
            }
        }

        private void InitializeZombieBuffDescriptions()
        {
            foreach (ZombieBuff buff in Enum.GetValues(typeof(ZombieBuff)))
            {
                if (TryGetZombieBuffDescription(buff, out var info))
                    ZombieBuffDescription[buff] = info;
            }
        }

        public void OnBoardStart(Board board)
        {
            if (board == null || ReferenceEquals(activeBoard, board)) return;
            activeBoard = board;
            InitializeZombieBuffDescriptions();
            ApplyZombieBuffs(board, GameAPP.theBoardLevel);
            ApplyBuffEffect(board);
            if (Application.isPlaying) board.StartCoroutine(PrepareLibrary(board));
        }

        private IEnumerator PrepareLibrary(Board board)
        {
            while (board == activeBoard && (SeedLibrary.Instance == null || SeedLibrary.Instance.board != board))
                yield return null;
            if (board != activeBoard) yield break;
            var library = SeedLibrary.Instance;
            var hud = board.theInGameUI?.GetComponent<InGameUIMgr>();
            if (hud != null)
                foreach (var card in hud.cardOnBank.ToArray())
                    if (card != null) hud.RemoveCardFromBank(card);
            library.DeleteCards("NormalCards");
            library.DeleteCards("ColorCards");
            var stock = Data?.currentPlants;
            if (stock == null || stock.Count == 0)
                library.LateCreateCardPage("abyssCards");
            else
                library.CreateNewTypeofCards("abyssCards", stock, OnCardCreate, false, "全部植物").Forget();
            library.ShowCards("abyssCards");
            var ui = InGameUI.Instance;
            if (ui != null)
            {
                if (ui.showCardLayout != null) ui.showCardLayout.gameObject.SetActive(false);
                if (ui.selectCardGroupLayout != null) ui.selectCardGroupLayout.gameObject.SetActive(false);
            }
        }

        internal void PrepareSelectedCards(Board board)
        {
            var hud = board?.theInGameUI?.GetComponent<InGameUIMgr>();
            if (hud == null) return;
            var remaining = new List<PlantType>(Data.currentPlants);
            foreach (var packet in hud.cardOnBank.ToArray())
            {
                if (packet == null || !packet.TryGetComponent<CardUI>(out var card)) continue;
                if (remaining.Remove((PlantType)card.theSeedType)) OnCardCreate(card);
                else hud.RemoveCardFromBank(packet);
            }
        }

        public void OnBoardEnd(Board board)
        {
            if (!ReferenceEquals(board, activeBoard)) return;
            EventManager.RemoveOwner(activeBoard);
            activeBoard = null;
            rewardedBoard = null;
            rewardNeedsSave = false;
            zombieBuffBoard = null;
            ZombieBuffDescription.Clear();
            ZombieBuffDescription.TrimExcess();
            ReleaseCachedData();
        }
        public void OnBoardWin(Board board)
        {
            if (board == null || (activeBoard != null && !ReferenceEquals(activeBoard, board))) return;
            if (ReferenceEquals(rewardedBoard, board))
            {
                if (rewardNeedsSave) rewardNeedsSave = !SaveProgress();
                return;
            }

            var progress = Data;
            if (progress == null) return;
            int wonLevel = GameAPP.theBoardLevel > 0 ? GameAPP.theBoardLevel : progress.arrivedLevel;
            bool firstClear = progress.arrivedLevel == wonLevel;
            progress.arrivedLevel = Mathf.Max(progress.arrivedLevel, wonLevel + 1);

            int rewards = (board.boardStatistics != null && board.boardStatistics.mowerUsedCount != 0) ? 1 : 3;
            if (wonLevel > 5 && progress.zombieBuffs != null)
            {
                foreach (var buff in progress.zombieBuffs)
                {
                    if (TryGetZombieBuffDescription(buff, out var info))
                        rewards += info.Item2;
                }
            }
            rewards += board.lockedDifficulty switch
            {
                3 => 1,
                4 => 3,
                5 => 5,
                _ => 0
            };

            if (Application.isPlaying)
            {
                for (int i = 0; i < rewards; i++) CreateItem();
                if (firstClear)
                {
                    int bonusDrops = Mathf.Max(rewards, 10);
                    for (int i = 0; i < bonusDrops; i++) CreateItem();
                }
            }
            else
            {
                progress.GetTicket(Quality.Default, 1);
                if (wonLevel > 0 && wonLevel % 5 == 0)
                    progress.GetTicket(Quality.silver, 1);
                if (wonLevel > 0 && wonLevel % 10 == 0)
                    progress.GetTicket(Quality.gold, 1);
            }
            rewardedBoard = board;
            rewardNeedsSave = true;
            UpdateZombieBuff(reroll: true);
            rewardNeedsSave = !SaveProgress();
        }
        private void OnCardCreate(CardUI card)
        {
            if (card == null) return;
            var pd = PlantDataManager.GetPlantData(card.theSeedType);
            int cost = Mathf.RoundToInt(pd.cardPrice);
            var record = Data?.reinforceDatas?.FirstOrDefault(entry =>
                entry != null && (int)entry.thePlantType == card.theSeedType);
            card.theSeedCost = record == null ? cost
                : Lawnf.MultiplyPercent(cost, 100 - record.TotalLevel);
            card.CD = card.fullCD = pd.coolDownTime;
            card.plantAction = plant =>
            {
                if (plant == null || plant.thePlantType == 12 || plant.thePlantType == 27) return;
                card.plantAction = null;
                var packet = card.gameObject;
                var hud = activeBoard?.theInGameUI?.GetComponent<InGameUIMgr>();
                if (hud != null) hud.RemoveCardFromBank(packet);
                else InGameUI.Instance?.RemoveCardFromBank(card, true);
                packet.SetActive(false);
                UnityEngine.Object.Destroy(packet);
            };
        }
        public void ReinforcePlant(Plant plant)
        {
            if (plant == null || plant.thePlantHealth <= 0 || reinforcedPlants.TryGetValue(plant, out _)) return;

            var reinforcement = Data?.reinforceDatas?.FirstOrDefault(entry => entry != null && (int)entry.thePlantType == plant.thePlantType);
            if (reinforcement == null) return;
            reinforcedPlants.Add(plant, Reinforced);
            if (reinforcement.healthLevel > 0)
            {
                int bonusHealth = Mathf.RoundToInt(plant.thePlantMaxHealth * reinforcement.Health);
                plant.thePlantMaxHealth += bonusHealth;
                plant.thePlantHealth += bonusHealth;
            }
            if (reinforcement.damageLevel > 0)
                EvoCompatExtensions.ModifyDamage(plant, PlantDamageAdder.AbyssBuff, reinforcement.Damage);
            if (reinforcement.speedLevel > 0 && plant.thePlantAttackInterval > 0.1f)
                plant.thePlantAttackInterval = Mathf.Max(0.15f, plant.thePlantAttackInterval / (1f + reinforcement.Speed));
        }
        public void StartNewAdventure()
        {
            UpdateZombieBuff(reroll: true);
            if (Data != null) SaveProgress();
        }

        private void UpdateZombieBuff(bool reroll = false)
        {
            var progress = Data;
            if (progress == null) return;

            progress.zombies = (progress.zombies ?? new List<ZombieType>()).Distinct().ToList();
            var candidates = Enum.GetValues(typeof(ZombieBuff)).Cast<ZombieBuff>()
                .Where(buff => buff != ZombieBuff.None).ToList();
            int count = Mathf.Clamp((progress.arrivedLevel - 1) / 5, 0, candidates.Count);
            var savedBuffs = (progress.zombieBuffs ?? new List<ZombieBuff>())
                .Where(candidates.Contains).Distinct().ToList();
            if (!reroll && savedBuffs.Count == count)
            {
                progress.zombieBuffs = savedBuffs;
                return;
            }

            for (int i = 0; i < count; i++)
            {
                int choice = UnityEngine.Random.Range(i, candidates.Count);
                (candidates[i], candidates[choice]) = (candidates[choice], candidates[i]);
            }
            progress.zombieBuffs = candidates.Take(count).ToList();
        }
    }
}
