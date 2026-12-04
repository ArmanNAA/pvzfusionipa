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
    public class Shooting_木桩1 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_木桩1;
        public override string Description => "群攻-木桩：在场上生成一个木桩僵尸，木桩僵尸会把受到伤害的60%均摊给全场僵尸，可以使用僵尸手套移动木桩僵尸\n木桩会秒杀解除到的魅惑僵尸";

        public Shooting_木桩1()
        {
        }

        public override void OnSelect(Board board)
        {
            if (board == null || Board.Instance != board || board.createZombie == null) return;

            int col = Mathf.Max(0, board.columnNum / 2);
            int row = Mathf.Max(0, board.roadNum / 2);
            float x = Lawnf.GetBoxXFromColumn(col);
            if (board.createZombie.SetZombie(0, row, 54, x, false) != null)
                board.theCurrentNumOfZombieUncontroled = Mathf.Max(0, board.theCurrentNumOfZombieUncontroled - 1);
        }
    }
}
