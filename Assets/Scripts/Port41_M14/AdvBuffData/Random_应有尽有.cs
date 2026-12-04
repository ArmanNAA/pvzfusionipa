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
    public class Random_应有尽有 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10005;
        public override string Description => "应有尽有：获得一个南瓜箱子，里面装有非常多的究极植物";

        public Random_应有尽有()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    Lawnf.SetDroppedCard(Vector2.zero, (PlantType)1410, 0, plant =>
                    {
                        if (!(plant is Pumpiner pumpiner)) return;
                        if (TravelDictionary.PlantInfo == null) return;
                        foreach (var kv in TravelDictionary.PlantInfo)
                        {
                            pumpiner.Add(kv.Key, true, false);
                        }
                    });
                }
    }
}
