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
    public class RogueShooting_hellMode : RogueShooting
    {
        private const int DebuffCount = 5;
        private Board selectionBoard;
        private int debuffsChosen;

        protected override ChallengeLevel Level => (ChallengeLevel)194;
        public override string Name => "诸神进化：炼狱";

        public RogueShooting_hellMode()
        {
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            var sm = ShootingManager.Instance ?? (board != null ? board.GetComponent<ShootingManager>() : null);
            if (sm != null)
            {
                sm.hellMode = true;
                sm.difficulty = 3;
            }
        }

        protected override void OnStarterReady(Board board)
        {
            if (board == null || board != Board.Instance || board == selectionBoard) return;
            selectionBoard = board;
            debuffsChosen = 0;
            SelectPlantCount();
        }

        private bool CanSelectDebuffs(Board board) =>
            board != null && board == selectionBoard && board == Board.Instance
            && TravelMgr.Instance != null && debuffsChosen < DebuffCount;

        private static bool IsAvailableDebuff(TravelDebuff debuff) =>
            (int)debuff >= 10000 && !Lawnf.TravelDebuff(debuff)
            && TravelMgr.DeBuffData.TryGetValue(debuff, out var implementation)
            && implementation is BaseDebuff;

        private static List<TravelDebuff> GetRandomDebuffOptions()
        {
            var pool = TravelMgr.Instance.GetDebuffPool().Where(IsAvailableDebuff).Distinct().ToList();
            int optionCount = Mathf.Min(DebuffCount, pool.Count);
            for (int index = 0; index < optionCount; index++)
            {
                int swapIndex = UnityEngine.Random.Range(index, pool.Count);
                (pool[index], pool[swapIndex]) = (pool[swapIndex], pool[index]);
            }
            return pool.GetRange(0, optionCount);
        }

        private bool ApplyDebuff(Board board, TravelDebuff debuff)
        {
            if (!CanSelectDebuffs(board) || !IsAvailableDebuff(debuff)) return false;
            TravelMgr.Instance.GetDebuff(debuff);
            if (board.TryGetComponent<ShootingManager>(out var manager)
                && TravelMgr.DeBuffData.TryGetValue(debuff, out var implementation)
                && implementation is BaseDebuff details)
            {
                manager.debuffPoint += details.Point;
            }
            debuffsChosen++;
            return true;
        }

        private void GetRandomZombieBuff(Board board)
        {
            if (!CanSelectDebuffs(board)) return;
            var savedOptions = ShootingManager.Data?.GetRandomZombieBuffs();
            if (savedOptions != null)
            {
                foreach (var debuff in savedOptions)
                    ApplyDebuff(board, debuff);
            }
            if (!CanSelectDebuffs(board)) return;
            foreach (var debuff in GetRandomDebuffOptions())
                ApplyDebuff(board, debuff);
        }

        private void FinishDebuffSelection(Board board)
        {
            if (board == null || board != Board.Instance) return;
            InGameText.Instance?.TimeOver();
        }

        private void SelectDebuff(Board board)
        {
            var pool = CanSelectDebuffs(board) ? GetRandomDebuffOptions() : null;
            if (pool == null || pool.Count == 0)
            {
                FinishDebuffSelection(board);
                return;
            }
            if (!board.TryGetComponent<ShootingManager>(out var manager) || !manager.TryOpenBuffMenu(out var menu))
            {
                GetRandomZombieBuff(board);
                FinishDebuffSelection(board);
                return;
            }
            menu.RegisterWindow(pool.Count);
            menu.SetCancelable(false);
            menu.SetRefreshable(false);
            InGameText.Instance?.ShowText($"炼狱难度需要选择：{debuffsChosen}/5个负面词条", 3f, -400f);
            foreach (var debuff in pool)
            {
                string text = TravelMgr.Instance.GetText(debuff);
                string title = Lawnf.Before(text, "：");
                string description = Lawnf.After(text, "：");
                if (string.IsNullOrEmpty(title)) title = debuff.ToString();
                if (string.IsNullOrEmpty(description)) description = text;
                menu.RegisterOption(title, description, () =>
                {
                    ApplyDebuff(board, debuff);
                    menu.PopMenu();
                    SelectDebuff(board);
                }, zombieType: (ZombieType)0);
            }
        }

        protected override void SelectPlantCount()
        {
            var board = selectionBoard;
            if (!CanSelectDebuffs(board)) return;
            if (!board.TryGetComponent<ShootingManager>(out var manager) || !manager.TryOpenBuffMenu(out var menu))
            {
                GetRandomZombieBuff(board);
                return;
            }
            menu.RegisterWindow(2);
            menu.SetCancelable(false);
            menu.SetRefreshable(false);
            menu.RegisterOption("自选词条", "共5轮，每轮从5个词条中自选一个僵尸词条", () =>
            {
                menu.PopMenu();
                SelectDebuff(board);
            }, zombieType: (ZombieType)0);
            menu.RegisterOption("随机词条", "随机获取5个僵尸词条", () =>
            {
                menu.PopMenu();
                GetRandomZombieBuff(board);
                FinishDebuffSelection(board);
            }, zombieType: (ZombieType)0);
        }
    }
}
