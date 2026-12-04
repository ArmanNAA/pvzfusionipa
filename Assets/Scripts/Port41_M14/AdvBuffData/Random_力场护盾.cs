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
    public class Random_力场护盾 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10011;
        public override string Description => "力场护盾：全场植物每秒获得50+2%最大生命值的护盾";

        public Random_力场护盾()
        {
        }

        public override async void OnSelect(Board board)
                {
                    if (board == null) return;
                    var token = GetRuntimeToken(board);
                    while (board != null && Board.Instance == board && !token.IsCancellationRequested)
                    {
                        try
                        {
                            await UniTask.Delay(1000, cancellationToken: token);
                        }
                        catch (OperationCanceledException)
                        {
                            break;
                        }
                        if (token.IsCancellationRequested || board == null) break;
                        foreach (var p in Lawnf.GetAllPlants(board))
                        {
                            if (p == null) continue;
                            float gain = 50f + p.thePlantMaxHealth * 0.02f;
                            p.GetShield(gain);
                        }
                    }
                }

                public override void OnBoardStart(Board board)
                {
                    OnSelect(board);
                }
    }
}
