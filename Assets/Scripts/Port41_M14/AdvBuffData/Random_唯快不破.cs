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
    public class Random_唯快不破 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10003;
        public override string Description => "唯快不破：将1+x株随机植物的速度增加1倍，x为你当前已拥有植物词条的数量";

        public Random_唯快不破()
        {
        }

        public override void OnSelect(Board board)
        {
            var data = TravelMgr.Instance?.data;
            if (data == null) return;
            var plants = Lawnf.GetAllPlants(board);
            if (plants.Count == 0) return;

            int picks = 1 + (data.advBuffs?.Count ?? 0) + (data.ultiBuffs?.Count ?? 0);
            for (int i = 0; i < picks; i++)
            {
                Plant plant = plants.GetRandom();
                if (plant == null) continue;
                plant.AddSpeed(1f);
                plant.attackSpeedAdder += 1f;
                plant.AddAttributeSpeed(1f);
            }
        }
    }
}
