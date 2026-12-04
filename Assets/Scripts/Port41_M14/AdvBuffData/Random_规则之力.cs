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
    public class Random_规则之力 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10006;
        public override string Description => "规则之力：将全场僵尸击退至底线，然后秒杀全场僵尸";

        public Random_规则之力()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    foreach (var z in Lawnf.GetAllZombies(board))
                    {
                        if (z == null) continue;
                        z.KnockBack(100f);
                        z.Warm();
                        z.TakeDamage(1, int.MaxValue);
                        z.Die(0);
                    }
                }
    }
}
