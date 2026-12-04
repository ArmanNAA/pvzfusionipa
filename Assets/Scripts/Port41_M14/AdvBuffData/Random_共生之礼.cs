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
    public class Random_共生之礼 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10017;
        public override string Description => "共生之礼：当你首次获得两个一样的植物时，额外获得一个该植物卡牌";

        public Random_共生之礼()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    var remaining = GameAPP.resourcesManager != null
                        ? GameAPP.resourcesManager.allPlants.ToHashSet()
                        : new HashSet<PlantType>();
                    ListenWithData(GameEvent.OnPlantCreate, obj =>
                    {
                        if (!(obj is Plant plant) || plant == null) return;
                        PlantType pt = (PlantType)plant.thePlantType;
                        if (remaining.Remove(pt))
                        {
                            Lawnf.SetDroppedCard(plant.transform.position.Add(y: 0.5f), pt, 0);
                        }
                    });
                }
    }
}
