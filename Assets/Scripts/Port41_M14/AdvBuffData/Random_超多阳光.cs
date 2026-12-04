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
    public class Random_超多阳光 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10000;
        public override string Description => "超多阳光：立即获得10万阳光，并使阳光上限增加10万";

        public Random_超多阳光()
        {
        }

        public override void OnSelect(Board board)
        {
            if (board == null) return;
            board.maxSun += 100000;
            board.GetSun(100000f, true);
        }
    }
}
