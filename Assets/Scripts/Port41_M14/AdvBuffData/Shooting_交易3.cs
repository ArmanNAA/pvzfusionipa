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
    public class Shooting_交易3 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_交易3;
        public override string Description => "幸运-交易：获得一次1500幸运的词条抽取机会，随后扣除你75幸运";

        public Shooting_交易3()
        {
        }

        public override async void OnSelect(Board board)
                {
                    var shooting = ShootingManager.Instance;
                    if (board == null || Board.Instance != board || shooting == null) return;
                    var token = GetRuntimeToken(board);
                    try { await UniTask.Delay(100, cancellationToken: token); }
                    catch (OperationCanceledException) { return; }
                    if (token.IsCancellationRequested || board == null || Board.Instance != board
                        || shooting == null || ShootingManager.Instance != shooting) return;
                    shooting.LuckyShow(15f);
                    shooting.Lucky -= 0.75f;
                }
    }
}
