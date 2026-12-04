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
    public class Random_融合召唤 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10018;
        public override string Description => "融合召唤：使用手套将一个植物移动到其他同星级同类型的植物上时，会将该植物提升1级";

        public Random_融合召唤()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    ListenWithData(GameEvent.PutPlantOnPlant, obj =>
                    {
                        if (!(obj is Mouse mouse) || mouse == null) return;
                        var plants = Lawnf.Get1x1Plants(mouse.theMouseColumn, mouse.theMouseRow);
                        foreach (var p in plants)
                        {
                            if (p == null) continue;
                            if (p.GetLevel() < 2) p.Upgrade(2);
                        }
                        GameAPP.PlaySound(125, 0.5f, 1f);
                    });
                }

                public override void OnBoardStart(Board board)
                {
                    OnSelect(board);
                }
    }
}
