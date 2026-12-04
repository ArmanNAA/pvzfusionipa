using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UI;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace GameLevel.RogueShooting
{
    public sealed class RogueShootingDuo : RogueShooting
    {
        protected override ChallengeLevel Level => (ChallengeLevel)203;

        public override string Name => "诸神进化：双人成行";

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            ShootingManager manager = ShootingManager.Instance;
            if (manager == null)
            {
                return;
            }

            manager.maxStage = 3;
            manager.difficulty = 4;
            manager.refreshCount += 2;
            manager.healthMultiplier1 = 4f;
            manager.UpdateRoundData();
        }

        protected override void SelectPlantCount()
        {
        }

        public override async UniTask BeforeInInterlude(Board board)
        {
            ShootingManager manager = ShootingManager.Instance;
            CancellationToken token = board != null ? board.GetCancellationTokenOnDestroy() : CancellationToken.None;
            var ready = new UniTaskCompletionSource();

            void Finish(ShootingRecord record)
            {
                if (token.IsCancellationRequested || ready.Task.Status.IsCompleted())
                {
                    return;
                }

                if (manager != null && !manager.SelectDuoRecord(record))
                {
                    InGameText.Instance?.ShowText("这条记录已不可用，请重新选择", 3f, -400f);
                    ShowRecords(manager, Finish, () => ShowMode(manager, Finish));
                    return;
                }

                if (manager != null)
                {
                    manager.healthMultiplier1 = record == null ? 4f : 8f;
                    manager.healthMultiplier2 = record == null ? 4f : 7f;
                    manager.healthMultiplier3 = record == null ? 28f : 49f;
                    manager.UpdateRoundData();
                }

                if (record != null && InGameUI.Instance != null && InGameUI.Instance.cards != null)
                {
                    var snapshot = new List<CardUI>(InGameUI.Instance.cards);
                    for (int i = 0; i < snapshot.Count; i++)
                    {
                        CardUI card = snapshot[i];
                        if (card != null && card.theSeedType == (int)record.basicPlant)
                        {
                            if (card.isSelected)
                            {
                                InGameUI.Instance.RemoveCardFromBank(card, true);
                            }
                            InGameUI.Instance.cards.Remove(card);
                            card.gameObject.SetActive(false);
                            UnityEngine.Object.Destroy(card.gameObject);
                        }
                    }
                }

                GameAPP.theGameStatus = (int)GameAPP.GameStatus.InInterlude;
                Time.timeScale = GameSpeedMgr.Normalize(GameAPP.gameSpeed);
                ready.TrySetResult();
            }

            ShowMode(manager, Finish);
            await ready.Task.AttachExternalCancellation(token);
            await UniTask.Yield(token);
            await base.BeforeInInterlude(board);
        }

        private static MultipleChoiceMenu OpenMenu(UIType type)
        {
            if (UIResourcesLoader.Push<MultipleChoiceMenu>(type, out MultipleChoiceMenu menu) == null || menu == null)
            {
                return null;
            }

            menu.confirmMode = true;
            menu.SetCancelable(false, true);
            menu.SetRefreshable(false, 0, false, false, true);
            Time.timeScale = 0f;
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.Pause;
            return menu;
        }

        private static void ShowMode(ShootingManager manager, Action<ShootingRecord> finish)
        {
            MultipleChoiceMenu menu = OpenMenu(UIType.MultipleChoiceMenu);
            if (menu == null)
            {
                finish?.Invoke(null);
                return;
            }

            bool withRecord = false;
            menu.RegisterOption(
                "双人成行",
                "曾经的你会帮助你作战",
                () => withRecord = true,
                (PlantType)254,
                (ZombieType)(-1),
                Quality.Default,
                true,
                null);
            menu.RegisterOption(
                "铭记此刻",
                "系统会记录你这一局选择的初始植物、进化路线、初始植物的词条选择和移动数据\n\n你可以将这些数据带到未来",
                () => withRecord = false,
                (PlantType)254,
                (ZombieType)(-1),
                Quality.Default,
                true,
                null);
            menu.RegisterWindow(2);
            menu.actionOnExit += () =>
            {
                if (!withRecord)
                {
                    finish?.Invoke(null);
                    return;
                }

                ShowRecords(manager, finish, () => ShowMode(manager, finish));
            };
        }

        private static void ShowRecords(ShootingManager manager, Action<ShootingRecord> finish, Action back)
        {
            IReadOnlyList<ShootingRecord> records = manager != null ? manager.DuoRecords : Array.Empty<ShootingRecord>();
            if (records == null || records.Count == 0)
            {
                InGameText.Instance?.ShowText("仓库暂无记录，本局将记录起手植物", 3f, -400f);
                finish?.Invoke(null);
                return;
            }

            MultipleChoiceMenu menu = OpenMenu(UIType.MultipleChoiceMenu2);
            if (menu == null)
            {
                finish?.Invoke(null);
                return;
            }

            menu.SetOrdered(true);
            var options = new Dictionary<MultipleChoiceMenu.OptionData, ShootingRecord>();
            ShootingRecord chosen = null;

            for (int i = 0; i < records.Count; i++)
            {
                ShootingRecord record = records[i];
                PlantType finalType = record.basicPlant;
                if (record.recordUpgrades != null && record.recordUpgrades.Count > 0)
                {
                    finalType = record.recordUpgrades[record.recordUpgrades.Count - 1].targetType;
                }

                int totalSec = Mathf.FloorToInt(record.recordDuring);
                int mins = totalSec / 60;
                int secs = totalSec % 60;
                int buffCount = record.buffs != null ? record.buffs.Count : 0;
                string desc = string.Format(
                    "起手：{0}\n最终：{1}\n战斗时长：{2}:{3:00}\n词条：{4}次",
                    Lawnf.GetName(record.basicPlant),
                    Lawnf.GetName(finalType),
                    mins,
                    secs,
                    buffCount);
                string title = string.Format("记录 {0}", i + 1);

                ShootingRecord captured = record;
                menu.RegisterOption(
                    title,
                    desc,
                    () => chosen = captured,
                    captured.basicPlant,
                    (ZombieType)(-1),
                    Quality.Default,
                    true,
                    null);

                if (i < menu.optionDatas.Count)
                {
                    options[menu.optionDatas[i]] = captured;
                }
            }

            menu.RegisterWindow(Mathf.Min(5, records.Count));
            menu.SetRefreshable(false, 0, false, false, records.Count > 5);
            menu.SetCancelable(true, true);

            if (menu.cancelButton != null)
            {
                TextMeshProUGUI cancelText = menu.cancelButton.GetComponentInChildren<TextMeshProUGUI>(true);
                if (cancelText != null)
                {
                    cancelText.text = "返回";
                }
            }

            if (menu.confirmButton != null)
            {
                TextMeshProUGUI confirmText = menu.confirmButton.GetComponentInChildren<TextMeshProUGUI>(true);
                if (confirmText != null)
                {
                    confirmText.text = "确定";
                }
                menu.confirmButton.transform.SetAsFirstSibling();
            }

            menu.RegisterButton("删除记录", (list, button) =>
            {
                if (list.currentSelect == null
                    || !list.windowOptionPairs.TryGetValue(list.currentSelect, out MultipleChoiceMenu.OptionData opt)
                    || !options.TryGetValue(opt, out ShootingRecord targetRecord))
                {
                    InGameText.Instance?.ShowText("请先选择一条记录", 3f, -400f);
                    return;
                }

                ConfirmDelete(manager, list, targetRecord, opt.title, () => ShowRecords(manager, finish, back));
            }, true, false);

            menu.actionOnExit += () =>
            {
                if (chosen != null)
                {
                    finish?.Invoke(chosen);
                }
                else
                {
                    back?.Invoke();
                }
            };
        }

        private static void ConfirmDelete(
            ShootingManager manager,
            MultipleChoiceMenu list,
            ShootingRecord record,
            string title,
            Action refresh)
        {
            MultipleChoiceMenu confirmMenu = OpenMenu(UIType.MultipleChoiceMenu);
            if (confirmMenu == null)
            {
                return;
            }

            bool delete = false;
            confirmMenu.RegisterOption(
                "确认删除",
                string.Concat("从仓库删除", title, "（", Lawnf.GetName(record.basicPlant), "）"),
                () => delete = true,
                record.basicPlant,
                (ZombieType)(-1),
                Quality.Default,
                true,
                null);
            confirmMenu.RegisterOption(
                "取消",
                "返回记录列表",
                () => delete = false,
                (PlantType)254,
                (ZombieType)(-1),
                Quality.Default,
                true,
                null);
            confirmMenu.RegisterWindow(2);
            confirmMenu.actionOnExit += () =>
            {
                if (!delete)
                {
                    GameAPP.theGameStatus = (int)GameAPP.GameStatus.Pause;
                    Time.timeScale = 0f;
                    return;
                }

                if (manager != null && !manager.DeleteDuoRecord(record))
                {
                    InGameText.Instance?.ShowText("记录未删除，已刷新仓库", 3f, -400f);
                }

                if (list != null)
                {
                    list.PopMenu();
                }
                refresh?.Invoke();
            };
        }
    }
}
