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
    public class Random_英雄登场 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10007;
        public override string Description => "英雄登场：获得一个超级寒冰机枪射手，他额外具有1500%伤害、血量加成，1000%速度加成，并获得一个极寒冰豆";

        public Random_英雄登场()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    Lawnf.SetDroppedCard(Vector2.zero, (PlantType)1165, 0, p =>
                    {
                        if (p == null) return;
                        p.ModifyDamage(PlantDamageAdder.Random_数这填, 15f);
                        p.ModifyHealth(PlantHealthAdder.Random_数这填, 15f);
                        p.thePlantSpeed += 9f;
                        p.attackSpeedAdder += 9f;
                    });
                    Lawnf.SetDroppedCard(Vector2.zero, (PlantType)241, 0);
                }
    }
}
