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
    public class Random_腐化契约 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10009;
        public override string Description => "腐化契约：现在获得一张究极忧郁菇卡牌，如果种下他则视为接受挑战：\n在每行召唤3~6个随机的究极僵尸（包含一切可能）\n全部击败后，获得词条【腐化】";

        public Random_腐化契约()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    InGameText.Instance?.ShowText(Description, 10f, -400f);
                    Lawnf.SetDroppedCard(Vector2.zero, (PlantType)910, 0, p => StartContractAsync(board, p).Forget());
                }

                private async UniTaskVoid StartContractAsync(Board board, Plant p)
                {
                    if (board == null || Board.Instance != board) return;
                    if (Lawnf.TravelAdvanced(AdvBuff.腐化))
                    {
                        InGameText.Instance?.ShowText("已拥有【腐化】词条，不再开启挑战", 5f, -400f);
                        return;
                    }
                    InGameText.Instance?.ShowText("挑战开始，击败这些领袖僵尸，以获得【腐化】词条", 5f, -400f);
                    var spawned = new List<Zombie>();
                    GameAPP.PlaySound(7, 0.5f, 1f);
                    var pool = TypeConfiguration.GetZombies(ZombieCategory.UltimateZombie).Select(i => (ZombieType)i).ToList();
                    for (int r = 0; r < board.roadNum; r++)
                    {
                        ZombieType zt = pool.Count > 0 ? pool.GetRandom() : Lawnf.GetRandomUltimateZombie();
                        GameObject go = CreateZombie.Instance != null ? CreateZombie.Instance.SetZombie(0, r, (int)zt, 9.9f, false) : null;
                        if (go != null && go.TryGetComponent<Zombie>(out var z))
                            spawned.Add(z);
                    }
                    var token = p != null ? p.GetCancellationTokenOnDestroy() : GetRuntimeToken(board);
                    while (spawned.Count > 0 && board != null && Board.Instance == board && !token.IsCancellationRequested)
                    {
                        spawned.RemoveAll(z => z == null || z.theStatus == 1);
                        if (spawned.Count == 0) break;
                        try { await UniTask.Yield(token); }
                        catch (OperationCanceledException) { return; }
                    }
                    if (spawned.Count == 0 && !token.IsCancellationRequested && board != null && Board.Instance == board)
                    {
                        TravelMgr.Instance?.GetNormalBuff(AdvBuff.腐化);
                        InGameText.Instance?.ShowText("已完成挑战，获得词条【腐化】", 5f, -400f);
                    }
                }
    }
}
