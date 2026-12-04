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
    public class Random_小复制 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10016;
        public override string Description => "小复制：立即获得5张模仿者卡牌";

        public Random_小复制()
        {
        }

        public override void OnSelect(Board board)
        {
            if (board == null) return;
            for (int i = 0; i < 5; i++)
                Lawnf.SetDroppedCard(Vector2.zero, PlantType.Imitater, 0);
        }
    }
}
