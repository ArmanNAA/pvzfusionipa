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
    public class Shooting_天罚1 : BaseBuff<AdvBuff>
    {
        private readonly List<LightCloud> clouds = new List<LightCloud>();

        public override AdvBuff BuffType => AdvBuff.Shooting_天罚1;
        public override string Description => "护航-天罚：闪电将为你作战，间歇性对场上僵尸造成伤害";

        public Shooting_天罚1()
        {
        }

        public override async void OnSelect(Board board)
                {
                    if (board == null || Board.Instance != board) return;
                    var token = GetRuntimeToken(board);
                    while (board != null && Board.Instance == board && !token.IsCancellationRequested)
                    {
                        int threadCount = Lawnf.TravelAdvanced(AdvBuff.Shooting_天罚2) ? 8 : 5;
                        float interval = Lawnf.TravelAdvanced(AdvBuff.Shooting_天罚3) ? 2f : 3f;
                        var cloud = LightCloud.SetCloud(board, threadCount, 10f, interval);
                        clouds.RemoveAll(c => c == null);
                        if (cloud != null) clouds.Add(cloud);
                        try { await UniTask.Delay(20000, cancellationToken: token); }
                        catch (OperationCanceledException) { break; }
                    }
                }

                public override void OnRemoved(Board board)
                {
                    base.OnRemoved(board);
                    ReleaseClouds();
                }

                public override void EndRuntime()
                {
                    base.EndRuntime();
                    ReleaseClouds();
                }

                private void ReleaseClouds()
                {
                    foreach (var cloud in clouds)
                    {
                        if (cloud == null) continue;
                        cloud.enabled = false;
                        UnityEngine.Object.Destroy(cloud.gameObject);
                    }
                    clouds.Clear();
                }
    }
}
