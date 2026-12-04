using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using PlantType = MixData.PlantType;
using BulletType = CreateBullet.BulletType;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;

namespace AdvBuffData
{
    public class Shooting_护盾保护 : BaseBuff<AdvBuff>
    {
        private CancellationTokenSource cts;

        public override AdvBuff BuffType => AdvBuff.Shooting_护盾保护;
        public override string Description => "护盾保护：持有护盾的植物每秒回复0.1%护盾量的生命值";

        public Shooting_护盾保护()
        {
        }

        public override void OnSelect(Board board)
        {
            EndRuntime();
            if (board == null || Board.Instance != board) return;
            cts = CancellationTokenSource.CreateLinkedTokenSource(GetRuntimeToken(board));
            ShieldLoopAsync(board, cts.Token).Forget();
        }

        public override void OnRemoved(Board board)
        {
            EndRuntime();
        }

        public override void EndRuntime()
        {
            if (cts != null)
            {
                cts.Cancel();
                cts.Dispose();
                cts = null;
            }
            base.EndRuntime();
        }

        private async UniTaskVoid ShieldLoopAsync(Board board, CancellationToken token)
        {
            while (board != null && Board.Instance == board && !token.IsCancellationRequested)
            {
                foreach (var plant in Lawnf.GetAllPlants(board))
                {
                    if (plant != null && plant.shieldHealth > 0)
                        plant.Recover(Mathf.Max(1, Lawnf.MultiplyPercent(plant.shieldHealth, 0.1f)));
                }

                try { await UniTask.Delay(1000, cancellationToken: token); }
                catch (OperationCanceledException) { return; }
            }
        }
    }
}
