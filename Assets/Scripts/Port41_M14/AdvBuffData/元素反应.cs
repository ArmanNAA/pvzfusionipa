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
    public class 元素反应 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)3009;
        public override string Description => "元素反应：究喷生成的雪爪改为黑曜石雪爪，火神攻击时还会附带黑曜石瓜，同时解锁冰火连携反应";

        public 元素反应()
        {
        }

        public static void Explode(Zombie zombie)
                {
                    if (zombie == null) return;
                    zombie.JalaedExplode(false, 300, true);
                }
    }
}
