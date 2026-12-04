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
    public static class ShootingLegacyCompensation
    {
        public const int Amount = 2000;

        private static bool HasCompleted(bool[] completed, ChallengeLevel level)
        {
            int idx = (int)level;
            return completed != null && idx >= 0 && idx < completed.Length && completed[idx];
        }
        public static int MigrateFile(PlatyerSettings save, string path)
        {
            return ProcessLoadedSave(save, () => SaveSnapshot(save, path));
        }
        public static int Process(RogueShootingData data, bool hasPriorVictory, Action persist)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            if (data.legacyGodCoinCompensation == ShootingLegacyCompensationState.Claimed ||
                data.legacyGodCoinCompensation == ShootingLegacyCompensationState.NotEligible)
                return 0;

            if (persist == null)
                throw new ArgumentNullException(nameof(persist));

            if (data.legacyGodCoinCompensation == ShootingLegacyCompensationState.NotChecked)
            {
                data.legacyGodCoinCompensation = hasPriorVictory
                    ? ShootingLegacyCompensationState.Pending
                    : ShootingLegacyCompensationState.NotEligible;
                if (!hasPriorVictory)
                {
                    persist();
                    return 0;
                }
            }

            if (data.legacyGodCoinCompensation != ShootingLegacyCompensationState.Pending)
                throw new InvalidOperationException("Unexpected legacy compensation state.");

            int prevCoins = data.godCoins;
            int granted = Math.Min(Amount, Math.Max(0, int.MaxValue - prevCoins));
            try
            {
                data.godCoins = prevCoins + granted;
                data.legacyGodCoinCompensation = ShootingLegacyCompensationState.Claimed;
                persist();
                return granted;
            }
            catch
            {
                data.godCoins = prevCoins;
                data.legacyGodCoinCompensation = ShootingLegacyCompensationState.Pending;
                throw;
            }
        }
        public static int ProcessLoadedSave(PlatyerSettings save, Action persist)
        {
            if (save == null)
                throw new ArgumentNullException(nameof(save));

            if (save.config == null)
                save.config = new GameConfig();

            if (save.config.shootingData == null)
                save.config.shootingData = new RogueShootingData();

            RogueShootingData data = save.config.shootingData;
            bool hasPriorVictory = data.victoryTimes > 0
                || (data.stageWins != null && data.stageWins.Any(r => r != null && r.victoryTimes > 0))
                || (data.difficultyWin != null && data.difficultyWin.Any(r => r != null && r.victoryTimes > 0))
                || (data.plant != null && data.plant.Any(r => r != null && r.victoryTimes > 0))
                || HasCompleted(save.clgLevelCompleted, ChallengeLevel.RogueShooting)
                || HasCompleted(save.clgLevelCompleted, ChallengeLevel.RogueShooting_hellMode);

            return Process(data, hasPriorVictory, persist);
        }
        private static void SaveSnapshot(PlatyerSettings save, string path)
        {
            string fullPath = System.IO.Path.GetFullPath(path);
            string tmpPath = fullPath + ".legacy-god-coins.tmp";
            string backupPath = fullPath + ".before-legacy-god-coins";
            string dir = System.IO.Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
                System.IO.Directory.CreateDirectory(dir);

            string json = JsonUtility.ToJson(save, true);
            System.IO.File.WriteAllText(tmpPath, json);
            try
            {
                if (!System.IO.File.Exists(fullPath))
                    System.IO.File.Move(tmpPath, fullPath);
                else
                    System.IO.File.Replace(tmpPath, fullPath, backupPath);
            }
            finally
            {
                if (System.IO.File.Exists(tmpPath))
                    System.IO.File.Delete(tmpPath);
            }
        }
    }
}
