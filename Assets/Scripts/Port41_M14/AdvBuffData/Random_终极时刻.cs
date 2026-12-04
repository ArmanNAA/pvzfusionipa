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
    public class Random_终极时刻 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10010;
        public override string Description => "终极时刻：植物造成的伤害翻倍";

        public Random_终极时刻()
        {
        }

        public override void OnSelect(Board board)
                {
                    var tm = TravelMgr.Instance;
                    if (tm == null || tm.data == null) return;
                    var pool = GameAPP.resourcesManager != null
                        ? GameAPP.resourcesManager.allPlants
                        : Lawnf.GetUltimatePlantTypes();
                    if (pool == null) return;
                    foreach (var pt in pool)
                    {
                        if (Lawnf.IsUltiPlant((int)pt))
                        {
                            tm.data.AddDamage(pt, 1f);
                        }
                    }
                }
    }
}
