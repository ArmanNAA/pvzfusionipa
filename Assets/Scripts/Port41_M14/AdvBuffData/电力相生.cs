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
    public class 电力相生 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)2010;
        public override string Description => "电力相生：植物每有1%攻速加成，获得1%攻击力加成";

        public 电力相生()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    Checking(board).Forget();
                }

                private async UniTaskVoid Checking(Board board)
                {
                    var token = GetRuntimeToken(board);
                    while (board != null && Board.Instance == board && !token.IsCancellationRequested)
                    {
                        try { await UniTask.Delay(1000, cancellationToken: token); }
                        catch (OperationCanceledException) { break; }
                        if (token.IsCancellationRequested || board == null || Board.Instance != board) break;
                        foreach (var p in Lawnf.GetAllPlants(board))
                        {
                            if (p == null) continue;
                            p.ModifyDamage(PlantDamageAdder.电力相生, Mathf.Max(0f, p.attackSpeedAdder));
                        }
                    }
                }

                public override void OnRemoved(Board board)
                {
                    if (board == null)
                    {
                        base.OnRemoved(board);
                        return;
                    }
                    var plants = Lawnf.GetAllPlants(board);
                    if (plants != null)
                    {
                        foreach (var p in plants)
                        {
                            if (p != null) p.ModifyDamage(PlantDamageAdder.电力相生, 0f);
                        }
                    }
                    base.OnRemoved(board);
                }
    }
}
