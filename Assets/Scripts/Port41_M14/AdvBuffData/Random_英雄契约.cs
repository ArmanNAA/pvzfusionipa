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
    public class Random_英雄契约 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10013;
        public override string Description => "英雄契约：现在获得一张多功能南瓜卡牌，如果种下他则视为接受挑战：\n在接下来的20波内，全体僵尸的数量翻倍\n随后将该植物所在格的全部植物升至3星";

        public Random_英雄契约()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    InGameText.Instance?.ShowText(Description, 10f, -400f);
                    Lawnf.SetDroppedCard(Vector2.zero, (PlantType)935, 0, p => StartContractAsync(board, p).Forget());
                }

                private async UniTaskVoid StartContractAsync(Board board, Plant p)
                {
                    if (board == null || Board.Instance != board || p == null) return;
                    int targetWave = board.theWave + 20;
                    InGameText.Instance?.ShowText($"挑战开始，坚持到第{targetWave}波以获取奖励", 5f, -400f);
                    var token = p.GetCancellationTokenOnDestroy();
                    while (board != null && Board.Instance == board && p != null && board.theWave < targetWave && !token.IsCancellationRequested)
                    {
                        try { await UniTask.Yield(token); }
                        catch (OperationCanceledException) { return; }
                    }
                    if (!token.IsCancellationRequested && p != null && board != null
                        && Board.Instance == board && board.theWave >= targetWave)
                    {
                        foreach (var cellPlant in Lawnf.Get1x1Plants(p.thePlantColumn, p.thePlantRow))
                        {
                            if (cellPlant != null) cellPlant.Upgrade(2);
                        }
                        GameAPP.PlaySound(125, 0.5f, 1f);
                    }
                }
    }
}
