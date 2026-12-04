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
    public class Random_超级高手 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10002;
        public override string Description => "超级高手：将1+x株随机植物升至1级，x为你当前已拥有植物词条的数量";

        public Random_超级高手()
        {
        }

        public override void OnSelect(Board board)
        {
            var data = TravelMgr.Instance?.data;
            int remaining = 1 + (data?.advBuffs?.Count ?? 0) + (data?.ultiBuffs?.Count ?? 0);
            var candidates = Lawnf.GetAllPlants(board).Where(p => p != null && p.GetLevel() < 1).ToList();
            while (remaining > 0 && candidates.Count > 0)
            {
                var plant = candidates.GetRandom();
                candidates.Remove(plant);
                if (plant != null && plant.GetLevel() < 1 && plant.Upgrade(1, free: true))
                    remaining--;
            }
        }
    }
}
