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
    public class RogueShooting : ChallengeLevelData
    {
        private Board introBoard;

        public override int CardCount => 1;
        protected override ChallengeLevel Level => (ChallengeLevel)140;
        public override int MaxWave => 100;
        public override string Name => "诸神：进化，推荐难度0~3";
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)8, (ZombieType)5, (ZombieType)9,
            (ZombieType)16, (ZombieType)10, (ZombieType)35
        };

        public RogueShooting() { }

        private void CustomDifficulty()
        {
            var data = ShootingManager.Data;
            if (UIResourcesLoader.Push<MultipleChoiceMenu>(UIType.MultipleChoiceMenu, out var menu) == null)
            {
                CustomStage();
                return;
            }
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.InInterlude;
            menu.RegisterWindow(4);
            menu.SetCancelable(false);
            menu.SetRefreshable(false);
            string[] names = { "简单", "普通", "困难", "炼狱" };
            for (int i = 0; i < names.Length; i++)
            {
                int diff = i;
                string desc = data != null ? data.DifficultyDescription(diff) : names[i];
                menu.RegisterOption(names[i], desc, () =>
                {
                    if (ShootingManager.Instance != null)
                    {
                        ShootingManager.Instance.difficulty = diff;
                        ShootingManager.Instance.hellMode = diff >= 3;
                    }
                    menu.PopMenu();
                    CustomStage();
                });
            }
        }

        private void CustomStage()
        {
            var data = ShootingManager.Data;
            if (UIResourcesLoader.Push<MultipleChoiceMenu>(UIType.MultipleChoiceMenu, out var menu) == null)
            {
                BeginBattle(introBoard).Forget();
                return;
            }
            menu.RegisterWindow(5);
            menu.SetCancelable(false);
            menu.SetRefreshable(false);
            string[] names = { "诸神的挑战", "大帅的复仇", "僵王的复仇", "黄金僵王的复仇", "无尽的复仇" };
            for (int i = 0; i < names.Length; i++)
            {
                int stg = i;
                int stageLimit = stg == 4 ? int.MaxValue : stg;
                string desc = data != null ? data.StageDescription(stageLimit) : names[i];
                menu.RegisterOption(names[i], desc, () =>
                {
                    if (ShootingManager.Instance != null)
                    {
                        ShootingManager.Instance.endless = stg == 4;
                        ShootingManager.Instance.maxStage = stageLimit;
                    }
                    menu.PopMenu();
                    BeginBattle(introBoard).Forget();
                });
            }
        }

        public override void OnAnimUIOver(Board board)
        {
            if (board == null || board == introBoard || board != Board.Instance) return;
            introBoard = board;
            base.OnAnimUIOver(board);
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.InInterlude;
            if (Level == (ChallengeLevel)140)
            {
                RegisterEvolutionCards(board);
                SelectPlantCount();
            }
            else
            {
                BeginBattle(board).Forget();
            }
        }

        private static void RegisterEvolutionCards(Board board)
        {
            if (board == null) return;
            if (!board.TryGetComponent<GodManager>(out var god))
                god = board.gameObject.AddComponent<GodManager>();
            GodManager.LoadRoutes();
            var cards = InGameUIMgr.Instance != null ? InGameUIMgr.Instance.cardOnBank : null;
            if (cards == null) return;
            foreach (var slot in cards)
            {
                if (slot == null || !slot.TryGetComponent(out CardUI card) || card == null) continue;
                god.RegisterStageCard(card, GodEvolution.GetBasePlant(card.thePlantType));
            }
        }

        public override bool ClickCard(CardUI card)
        {
            if (card != null && GodManager.Instance != null && GodManager.Instance.HandlesCard(card))
            {
                GodManager.Instance.ClickCard(card);
                return true;
            }
            return base.ClickCard(card);
        }

        private async UniTask BeginBattle(Board board)
        {
            if (board == null || board != Board.Instance || !board.TryGetComponent(out ShootingManager manager)) return;
            if (await BeforeInInterlude(board).SuppressCancellationThrow() || board == null || board != Board.Instance)
                return;

            var hud = InGameUIMgr.Instance;
            var god = board.GetComponent<GodManager>();
            bool usesStageCards = Level == (ChallengeLevel)140 && god != null && hud != null && hud.cardOnBank != null
                && hud.cardOnBank.Any(slot => slot != null && slot.TryGetComponent<CardUI>(out var c) && god.HandlesCard(c));
            if (usesStageCards)
            {
                GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
                OnStarterReady(board);
                return;
            }

            PlantType starter = PlantType.Peashooter;
            if (hud != null && hud.cardOnBank != null)
            {
                foreach (var packet in hud.cardOnBank)
                {
                    if (packet == null || !packet.TryGetComponent(out CardUI card)) continue;
                    starter = (PlantType)card.theSeedType;
                    break;
                }
            }
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
            if (manager.SpawnStarter(starter))
            {
                if (hud != null && hud.SeedBank != null) hud.SeedBank.SetActive(false);
            }
            else
            {
                InGameText.Instance?.ShowText("初始植物载入失败", 3f, -400f);
            }
            OnStarterReady(board);
        }

        protected virtual void OnStarterReady(Board board) { }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.isShooting = true;
            board.boardTag.rogueShooting = true;
            if (!board.TryGetComponent<ShootingManager>(out _)) board.gameObject.AddComponent<ShootingManager>();
            if (Level == (ChallengeLevel)140)
            {
                if (!board.TryGetComponent<GodManager>(out _)) board.gameObject.AddComponent<GodManager>();
                GodManager.LoadRoutes();
            }
            if (TravelMgr.Instance != null)
            {
                TravelMgr.Instance.GetNormalBuff((AdvBuff)1000);
                TravelMgr.Instance.GetNormalBuff((AdvBuff)1018);
                TravelMgr.Instance.GetNormalBuff((AdvBuff)257);
            }
        }

        public override bool GameOver(Board board)
        {
            if (board != null && board.TryGetComponent<ShootingManager>(out var manager))
                manager.SettleGodCoins(GameResult.Defeat);
            return base.GameOver(board);
        }

        public virtual async UniTask BeforeInInterlude(Board board)
        {
            if (ShootingManager.Instance != null)
                await ShootingManager.Instance.SelectFirstRoundSettings();
        }

        public override async void ReinforcePlant(Plant plant)
        {
            var sm = ShootingManager.Instance;
            if (plant == null || sm == null || plant.board != sm.board) return;
            bool isNew = sm.TryBeginPlantReinforcement(plant, out float configurationSpeedBonus);
            base.ReinforcePlant(plant);
            if (isNew) plant.ModifyDamage(PlantDamageAdder.Shooting, 0.25f, true);
            PlantType type = (PlantType)plant.thePlantType;
            var travelData = TravelMgr.Instance?.data;
            float speed = travelData?.GetSpeed(type) ?? 0f;
            if (speed > 0f) plant.AddSpeed(speed);
            if (!isNew)
            {
                if (configurationSpeedBonus != 0f) plant.AddSpeed(configurationSpeedBonus);
                return;
            }
            sm.ReinforcePlant(plant);
            float damage = travelData?.GetDamageMultiplier(type) ?? 0f;
            if (damage > 0f) plant.ModifyDamage(PlantDamageAdder.Shooting, damage, true);
            await UniTask.Yield();
            if (plant == null || sm == null || !sm.IsPlayerPlant(plant)) return;
            if (sm.plantBuffRecords.TryGetValue(type, out var records)
                && GameLevel.RogueShooting.Config.configs.TryGetValue(type, out var cfg)
                && cfg.Buffs is List<BaseBuff> buffs)
            {
                foreach (var kv in records)
                {
                    string title = kv.Key;
                    int count = kv.Value;
                    if (title == "强化：速度" || title == "强化：力量" || title == "升级") continue;
                    foreach (var b in buffs)
                    {
                        if (b == null || b.Title != title || b.Passive) continue;
                        for (int i = 0; i < count; i++) b.OnGet();
                    }
                }
            }
        }

        public override void ReinforceZombie(Zombie zombie)
        {
            ShootingManager.Instance?.ApplyWaveSpawnRow(zombie);
            base.ReinforceZombie(zombie);
        }

        protected virtual void SelectPlantCount()
        {
            CustomDifficulty();
        }
    }
}
