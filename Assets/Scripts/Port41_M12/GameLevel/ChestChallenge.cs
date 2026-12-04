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
    public class ChestChallenge : ChallengeLevelData
    {
        public class CommissionConfig
        {
            public int cost;
            public float cd;
            public int waves;
            public ZombieType zombieType;
        }

        public class GamblingConfig
        {
            public string name;
            public string description;
            public int cost;
            public float cd;
            public int chestCount;
            public int[] plantPool;
            public List<GamblingReward> rewards = new List<GamblingReward>();
            public GamblingConfig() { }
        }

        public class GamblingReward
        {
            public int matchCount;
            public string message;
            public int sound;
            public int count;
            public int sunValue;

            public GamblingReward(int matches, string prize, int sound, int count, int sunValue)
            {
                matchCount = matches;
                message = prize;
                this.sound = sound;
                this.count = count;
                this.sunValue = sunValue;
            }
        }

        private readonly Dictionary<string, SpecialCard> lockedCards = new Dictionary<string, SpecialCard>();
        private readonly HashSet<string> unlockedCards = new HashSet<string>();
        private int luckyLevel;
        private SpecialCard luckyInfoCard;
        private SpecialCard luckyUpgradeCard;

        protected override ChallengeLevel Level => (ChallengeLevel)191;
        public override int MaxWave => 100;
        public override string Name => "超级随机：随机箱子";
        public override SceneType SceneType => (SceneType)6;
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)105, (ZombieType)110, (ZombieType)215
        };

        public ChestChallenge() { }

        private void BuyChest(SpecialCard card, TreasureDifficulty difficulty)
        {
            var b = Board.Instance;
            if (b == null || card == null || b.over || b.droppedAwardOrOver || !M16WorldPointer.CanPlay) return;
            if (!CanPay(b, card.theSeedCost)) return;
            if (!CheckPositionAvailable()) return;
            const int chestPlantId = 1410;
            var template = GameAPP.plantPrefab[chestPlantId];
            if (b.createPlant == null || template == null || !template.TryGetComponent<Pumpiner>(out _))
                return;
            var go = b.createPlant.SetPlant(0, 0, chestPlantId);
            var pumpiner = go != null ? go.GetComponent<Pumpiner>() : null;
            if (pumpiner == null)
            {
                InGameText.Instance?.ShowText("当前无法放置箱子", 2f, -400f);
                return;
            }
            b.UseSun(card.theSeedCost);
            var effective = (TreasureDifficulty)Mathf.Min((int)TreasureDifficulty.Fate, (int)difficulty + luckyLevel / 3);
            var pool = TreasureData.GetLastPool(effective);
            int count = 2 + Mathf.Min(3, (int)difficulty + luckyLevel / 2);
            for (int i = 0; i < count && pool != null && pool.Count > 0; i++)
                pumpiner.Add(pool[UnityEngine.Random.Range(0, pool.Count)], ignoreStack: true);
            Vector3 pos = pumpiner.transform.position;
            CreateParticle.SetParticle(11, pos, 0);
            GameAPP.PlaySound(30, 0.6f, 1.0f);
            if (pool != null && pool.Count > 0)
                Lawnf.SetDroppedCard((Vector2)pos + new Vector2(0.3f, 0f), pool[UnityEngine.Random.Range(0, pool.Count)], 0);
        }

        private bool CheckPositionAvailable()
        {
            if (Lawnf.Get1x1Plants(0, 0).Count > 0)
            {
                InGameText.Instance?.ShowText("1-1被占用了，请先清空该格子的植物", 5f, -400f);
                return false;
            }
            return true;
        }

        private void CreateChestBuyingCards()
        {
            CreateInfoCard("购买木质箱子", 100, c => BuyChest(c, TreasureDifficulty.Normal), "购买木质箱子");
            CreateInfoCard("购买白银箱子", 500, c => BuyChest(c, TreasureDifficulty.Hard), "购买白银箱子");
            CreateInfoCard("购买黄金箱子", 1000, c => BuyChest(c, TreasureDifficulty.Hell), "购买黄金箱子");
            CreateInfoCard("购买钻石箱子", 1500, c => BuyChest(c, TreasureDifficulty.Upgrade), "购买钻石箱子");
        }

        private void CreateCommissionCards(Board board)
        {
            var easy = new CommissionConfig { cost = 500, cd = 7.5f, waves = 3, zombieType = (ZombieType)105 };
            var normal = new CommissionConfig { cost = 1000, cd = 30f, waves = 5, zombieType = (ZombieType)110 };
            var hard = new CommissionConfig { cost = 3000, cd = 50f, waves = 10, zombieType = (ZombieType)215 };
            CreateCoolCard("简单委托", -easy.cost, c => ExecuteCommission(c, board, easy), easy.cd);
            CreateCoolCard("普通委托", -normal.cost, c => ExecuteCommission(c, board, normal), normal.cd);
            CreateCoolCard("困难委托", -hard.cost, c => ExecuteCommission(c, board, hard), hard.cd);
        }

        private async void ExecuteCommission(SpecialCard card, Board board, CommissionConfig config)
        {
            if (board == null || board != Board.Instance || board.over || board.droppedAwardOrOver
                || board.createZombie == null || !M16WorldPointer.CanPlay) return;
            card.StartCooldown();
            board.GetSun(config.cost);
            GameAPP.PlaySound(97);
            for (int wave = 0; wave < config.waves; wave++)
            {
                for (int row = 0; row < board.roadNum; row++)
                {
                    var obj = board.createZombie.SetZombie(0, row, (int)config.zombieType, 9.9f);
                    if (obj != null && obj.TryGetComponent<Zombie>(out var zombie))
                    {
                        zombie.theFirstArmorHealth = 1;
                        bool dropSun = board.boardTag.zombieDropSun;
                        board.boardTag.zombieDropSun = false;
                        try { zombie.TakeDamage(0, 1); }
                        finally { board.boardTag.zombieDropSun = dropSun; }
                    }
                    await UniTask.Yield();
                    if (board == null || board != Board.Instance || board.over || board.droppedAwardOrOver) return;
                }
            }
        }

        private SpecialCard CreateCoolCard(string name, int cost, Action<SpecialCard> action, float cd)
        {
            var cardUI = InitBoard.Instance != null
                ? InitBoard.Instance.CreateCard(FunctionCardType.InfoCard)
                : SpecialCard.GetCard(FunctionCardType.InfoCard);
            var card = cardUI as SpecialCard;
            if (card == null) return null;
            ConfigureSpecialCard(card, name, cost, action);
            card.cool = true;
            card.DeferCooldown = true;
            card.fullCD = card.CD = cd;
            return card;
        }

        private void CreateGamblingCards()
        {
            var c1 = new GamblingConfig { name = "小赌一手", description = "送你一个箱子，如果里面有两个相同的植物则获得二等奖，有三个相同则获得一等奖", cost = 200, cd = 3f, chestCount = 3 };
            var c2 = new GamblingConfig { name = "开就别怕", description = "送你一个箱子，根据相同植物数量获得不同等级奖励", cost = 1000, cd = 7.5f, chestCount = 5 };
            var c3 = new GamblingConfig { name = "怕就别开", description = "高风险高回报赌箱", cost = 5000, cd = 15f, chestCount = 5 };
            var c4 = new GamblingConfig { name = "生死有命", description = "终极赌箱", cost = 20000, cd = 30f, chestCount = 5 };
            c1.plantPool = new[] { 0, 3, 1 };
            c1.rewards.Add(new GamblingReward(3, "一等奖！", 125, 30, 25));
            c1.rewards.Add(new GamblingReward(2, "二等奖！", 117, 10, 25));
            c2.plantPool = new[] { 1013, 1046, 1052, 1104, 1126 };
            c3.plantPool = c4.plantPool = new[] { 903, 904, 902, 913, 910 };
            foreach (var ticket in new[] { c2, c3, c4 })
            {
                int value = ticket == c2 ? 25 : ticket == c3 ? 125 : 500;
                ticket.rewards.Add(new GamblingReward(5, "一等奖！", 125, 1500, value));
                ticket.rewards.Add(new GamblingReward(4, "二等奖！", 117, 750, value));
                ticket.rewards.Add(new GamblingReward(3, "三等奖！", 117, 125, value));
            }
            CreateCoolCard(c1.name, c1.cost, card => SetupGamblingChest(card, c1), c1.cd);
            CreateCoolCard(c2.name, c2.cost, card => SetupGamblingChest(card, c2), c2.cd);
            CreateCoolCard(c3.name, c3.cost, card => SetupGamblingChest(card, c3), c3.cd);
            CreateCoolCard(c4.name, c4.cost, card => SetupGamblingChest(card, c4), c4.cd);
        }

        private SpecialCard CreateInfoCard(string name, int cost, Action<SpecialCard> action, string text = "")
        {
            var cardUI = InitBoard.Instance != null
                ? InitBoard.Instance.CreateCard(FunctionCardType.InfoCard)
                : SpecialCard.GetCard(FunctionCardType.InfoCard);
            var card = cardUI as SpecialCard;
            if (card == null) return null;
            ConfigureSpecialCard(card, name, cost, action);
            return card;
        }

        private void ConfigureSpecialCard(SpecialCard card, string name, int cost, Action<SpecialCard> action)
        {
            card.name = name;
            card.theSeedCost = cost;
            card.onClickedThis = action;
            var textTmp = card.transform.Find("Text")?.GetComponent<TMPro.TextMeshProUGUI>();
            if (textTmp != null) textTmp.text = name;
            var costTmp = card.transform.Find("Cost")?.GetComponent<TMPro.TextMeshProUGUI>();
            if (costTmp != null) costTmp.text = cost >= 0 ? cost.ToString() : $"+{-cost}";
            if (card.transform.parent != null && card.transform.parent != InGameUI.Instance?.transform)
                InGameHudControls.Pin(card.gameObject, card.transform.parent, new Vector2(0.5f, 0.5f), Vector2.zero, 0.45f);
            lockedCards[name] = card;
        }

        private void HideCard(string cardName)
        {
            if (lockedCards.TryGetValue(cardName, out var c) && c != null)
                c.gameObject.SetActive(false);
        }

        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            if (board != null) board.maxSun = 1000000;
            InGameText.Instance?.ShowText("点击南瓜可以打开箱子\n卡槽上有许多功能卡牌供你使用\n赚取一百万阳光以获取胜利", 10f, -400f);
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.isSuperRandom = true;
            board.boardTag.zombieDropSun = true;
            board.boardTag.disableNormalSun = true;
            board.boardTag.enableAllTravelPlant = true;
            board.boardTag.disableSelectCard = true;
            TravelMgr.Instance?.GetNormalBuff(1000);
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board == null) return;
            luckyLevel = 0;
            lockedCards.Clear();
            unlockedCards.Clear();
            CreateChestBuyingCards();
            CreateGamblingCards();
            CreateCommissionCards(board);
            luckyInfoCard = CreateInfoCard("查看幸运", 0, ShowLuckyInfo, "查看当前幸运值");
            luckyUpgradeCard = CreateInfoCard("升级幸运值", 300, UpgradeLucky, "提高稀有掉落概率");
            HideCard("购买白银箱子");
            HideCard("开就别怕");
            HideCard("简单委托");
            HideCard("购买黄金箱子");
            HideCard("怕就别开");
            HideCard("普通委托");
            HideCard("购买钻石箱子");
            HideCard("生死有命");
            HideCard("困难委托");
            SetupCardUnlockSystem(board);
        }

        private void ShowLuckyInfo(SpecialCard _)
        {
            if (luckyLevel >= 30)
            {
                InGameText.Instance?.ShowText("当前幸运等级：Lv.30（已满）", 3f, -400f);
                return;
            }
            int nextCost = 300 + 500 * luckyLevel;
            InGameText.Instance?.ShowText($"当前幸运等级：Lv.{luckyLevel}\n下次升级消耗：{nextCost} 阳光", 3f, -400f);
        }

        private async void SetupCardUnlockSystem(Board board)
        {
            if (board == null) return;
            var token = board.GetCancellationTokenOnDestroy();
            bool silverUnlocked = false;
            bool goldUnlocked = false;
            bool diamondUnlocked = false;
            try
            {
                while (board != null && !token.IsCancellationRequested)
                {
                    await UniTask.Delay(1000, false, PlayerLoopTiming.Update, token);
                    if (board == null || Board.Instance != board || board.over || board.droppedAwardOrOver) break;
                    if (!M16WorldPointer.CanPlay) continue;
                    if (!silverUnlocked && board.theWave > 8) board.theWave = 8;
                    else if (!goldUnlocked && board.theWave > 18) board.theWave = 18;
                    else if (!diamondUnlocked && board.theWave > 28) board.theWave = 28;
                    if (board.theWave > 98) board.theWave = 98;

                    int sun = board.theSun;
                    if (sun >= 2000 && !silverUnlocked)
                    {
                        UnlockCard("购买白银箱子");
                        UnlockCard("开就别怕");
                        UnlockCard("简单委托");
                        silverUnlocked = true;
                        InGameText.Instance?.ShowText("你已经有一定资本了，给你多开几个卡牌玩玩", 5f, -400f);
                    }
                    if (sun >= 10000 && !goldUnlocked)
                    {
                        UnlockCard("购买黄金箱子");
                        UnlockCard("怕就别开");
                        UnlockCard("普通委托");
                        goldUnlocked = true;
                        InGameText.Instance?.ShowText("赚取到了足够的资本，现在能够尝试更高级的挑战了", 5f, -400f);
                    }
                    if (sun >= 100000 && !diamondUnlocked)
                    {
                        UnlockCard("购买钻石箱子");
                        UnlockCard("生死有命");
                        UnlockCard("困难委托");
                        diamondUnlocked = true;
                        InGameText.Instance?.ShowText("所有功能已开放，加油获取胜利吧", 5f, -400f);
                    }
                    if (sun >= 1000000)
                    {
                        BoardVictory.Win(board);
                        break;
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void SetupGamblingChest(SpecialCard card, GamblingConfig config)
        {
            var b = Board.Instance;
            if (b == null || card == null || config == null || b.over || b.droppedAwardOrOver
                || !M16WorldPointer.CanPlay || !CanPay(b, config.cost)) return;
            var ticket = Lawnf.SetDroppedCard(Vector2.zero, (PlantType)1410, 0, plant =>
            {
                if (!(plant is Pumpiner chest)) return;
                for (int i = 0; i < config.chestCount; i++)
                {
                    int id = config.plantPool[UnityEngine.Random.Range(0, config.plantPool.Length)];
                    chest.contains.Add((PlantType)id);
                }
                chest.gambling = true;
                chest.onOpenChest ??= new UnityEvent<PumpinerChestMenu>();
                chest.onOpenChest.AddListener(menu => ProcessGamblingResult(menu, config));
            });
            if (ticket == null) return;
            b.UseSun(config.cost);
            card.StartCooldown();
            GameAPP.PlaySound(97);
        }

        private void UnlockCard(string cardName)
        {
            unlockedCards.Add(cardName);
            if (lockedCards.TryGetValue(cardName, out var c) && c != null)
                c.gameObject.SetActive(true);
            InGameText.Instance?.ShowText("解锁新卡牌：" + cardName, 2f, -400f);
        }

        private static bool CanPay(Board board, int cost)
        {
            int price = Mathf.RoundToInt(Lawnf.TravelDebuff(37) ? cost * 1.5f : cost);
            if (board.theSun >= price) return true;
            InGameText.Instance?.ShowText("阳光不足", 2f, -400f);
            GameAPP.PlaySound(26, 0.5f, 1.0f);
            return false;
        }

        private void UpgradeLucky(SpecialCard card)
        {
            var b = Board.Instance;
            if (luckyLevel >= 30)
            {
                InGameText.Instance?.ShowText("幸运等级已满", 2f, -400f);
                return;
            }
            int cost = card != null ? card.theSeedCost : 300 + 500 * luckyLevel;
            if (b == null || b.over || b.droppedAwardOrOver || !M16WorldPointer.CanPlay || !CanPay(b, cost))
                return;
            b.UseSun(cost);
            luckyLevel++;
            int nextCost = 300 + 500 * luckyLevel;
            if (card != null)
            {
                card.theSeedCost = nextCost;
                var costTmp = card.transform.Find("Cost")?.GetComponent<TMPro.TextMeshProUGUI>();
                if (costTmp != null) costTmp.text = nextCost.ToString();
            }
            GameAPP.PlaySound(30, 0.6f, 1.0f);
            CreateParticle.SetParticle(11, Vector3.zero, 2);
            InGameText.Instance?.ShowText($"幸运等级提升至 Lv.{luckyLevel}！", 3f, -400f);
        }
    
        private async void ProcessGamblingResult(PumpinerChestMenu menu, GamblingConfig config)
        {
            var chest = menu != null ? menu.pumpiner : null;
            if (chest == null || chest.board != Board.Instance || chest.contains.Count == 0) return;
            int matches = chest.contains.GroupBy(type => type).Max(group => group.Count());
            var prize = config.rewards.Find(reward => reward.matchCount == matches);
            // The menu already displays the symbols. Consume them before another tap can withdraw or settle them.
            chest.contains.Clear();
            InGameText.Instance?.ShowText(prize != null ? prize.message : "一无所有", 2.5f, -400f);
            GameAPP.PlaySound(prize != null ? prize.sound : 26);
            if (prize != null)
                SpawnItemsAsync(chest.board, chest.thePlantColumn, chest.thePlantRow, prize).Forget();
            await UniTask.Delay(1000, ignoreTimeScale: true);
            if (menu != null && menu.gameObject.activeInHierarchy) menu.PopMenu();
            if (chest != null) chest.Die();
        }

        private static async UniTask SpawnItemsAsync(Board board, int column, int row, GamblingReward prize)
        {
            for (int i = 0; i < prize.count; i++)
            {
                if (board == null || board != Board.Instance || board.over || board.droppedAwardOrOver) return;
                var obj = CreateItem.Instance?.SetCoin(column, row, 0, 0);
                if (obj != null && obj.TryGetComponent<Coin>(out var coin)) coin.sunPrice = prize.sunValue;
                if ((i + 1) % 20 == 0) await UniTask.Yield();
            }
        }
    }
}
