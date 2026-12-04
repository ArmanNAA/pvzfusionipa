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
    public class Shooting_宝藏Max : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_宝藏Max;
        public override string Description => "宝藏-双倍幸运：立即使你当前幸运与幸运值上限翻倍\n若为负数则取绝对值后再翻倍，如-50幸运时：-50→100";

        public Shooting_宝藏Max()
        {
        }

        public override void OnSelect(Board board)
        {
            var shooting = ShootingManager.Instance;
            if (board == null || shooting == null || shooting.board != board) return;

            if (shooting.Lucky < 0f)
                shooting.Lucky = -shooting.Lucky;

            shooting.maxLucky *= 2f;
            shooting.Lucky *= 2f;
        }
    }
}
