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
    public class Random_鱼丸护体 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10001;
        public override string Description => "鱼丸护体：立即获得3个超级机械保龄球卡牌，该植物拥有64万初始血量";

        public Random_鱼丸护体()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    for (int i = 0; i < 3; i++)
                    {
                        Lawnf.SetDroppedCard(Vector2.zero, (PlantType)1151, 0, p =>
                        {
                            if (p == null) return;
                            p.thePlantMaxHealth = 640000;
                            p.thePlantHealth = 640000;
                            p.FlashOnce();
                        });
                    }
                }
    }
}
