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
    public class Shooting_宝藏3 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_宝藏3;
        public override string Description => "幸运-宝藏：立即生成一波4倍血量和速度的僵尸，全部消灭后获得一次1500幸运的词条抽取机会";

        public Shooting_宝藏3()
        {
        }

        public override void OnSelect(Board board)
                {
                    Shooting_宝藏1.SummonAndAward(board, 4f, 15);
                }
    }
}
