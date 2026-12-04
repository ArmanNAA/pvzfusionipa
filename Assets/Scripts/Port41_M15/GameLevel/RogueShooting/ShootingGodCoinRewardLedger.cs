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
    public sealed class ShootingGodCoinRewardLedger
    {
        private readonly RogueShootingData data;
        private readonly Action persist;
        private readonly Func<RogueShootingData> resolveData;
        private bool settled;
        private bool saving;
        private int lastPaidRound;

        public int TotalAwarded { get; private set; }

        public ShootingGodCoinRewardLedger(RogueShootingData data, Action persist, Func<RogueShootingData> resolveData = null)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.persist = persist ?? throw new ArgumentNullException(nameof(persist));
            this.resolveData = resolveData;
        }
        private int Award(int requested, bool finishesRun, int completedRound)
        {
            bool prevSettled = settled;
            int prevLastPaidRound = lastPaidRound;
            int prevTotalAwarded = TotalAwarded;
            saving = true;
            RogueShootingData target = null;
            int prevGodCoins = 0;
            try
            {
                target = resolveData != null ? resolveData() : data;
                if (target == null)
                    throw new InvalidOperationException("Target RogueShootingData is null.");

                prevGodCoins = target.godCoins;
                int remainingTotal = Math.Max(0, int.MaxValue - prevTotalAwarded);
                int balance = Math.Max(0, prevGodCoins);
                int remainingBalance = int.MaxValue - balance;
                int granted = Math.Max(0, Math.Min(requested, Math.Min(remainingBalance, remainingTotal)));
                if (granted > 0)
                {
                    target.godCoins = balance + granted;
                    TotalAwarded = prevTotalAwarded + granted;
                    persist();
                }

                settled = finishesRun;
                lastPaidRound = completedRound;
                return granted;
            }
            catch
            {
                if (target != null)
                    target.godCoins = prevGodCoins;
                TotalAwarded = prevTotalAwarded;
                settled = prevSettled;
                lastPaidRound = prevLastPaidRound;
                throw;
            }
            finally
            {
                saving = false;
            }
        }
        public int CompleteEndlessRound(int round, int wave)
        {
            if (settled || saving || round < 1 || wave < 100 || round <= lastPaidRound)
                return 0;
            return Award(ShootingGodCoinRewards.EndlessRoundReward, false, round);
        }
        public int Settle(GameResult result, int maxStage, bool hellMode, bool endless, int stage, int wave)
        {
            if (settled || saving || result == GameResult.None)
                return 0;

            int requested = 0;
            if (result == GameResult.Victory || result == GameResult.Defeat || result == GameResult.Timeout)
            {
                requested = ShootingGodCoinRewards.CalculateSettlement(
                    maxStage,
                    hellMode,
                    endless,
                    stage,
                    wave,
                    result == GameResult.Victory);
            }

            return Award(requested, true, lastPaidRound);
        }
    }
}
