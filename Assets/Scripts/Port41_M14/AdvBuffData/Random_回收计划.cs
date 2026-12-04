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
    public class Random_回收计划 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10019;
        public override string Description => "回收计划：立即获得10个超级黄金罐子卡牌，然后每一小波都获得1个，每一大波获得5个";

        public Random_回收计划()
        {
        }

        public override void OnSelect(Board board)
        {
            if (board == null) return;
            int column = board.columnNum - 1;
            int row = board.roadNum / 2;
            float x = board.SceneLayout?.WorldX(column) ?? Lawnf.GetBoxXFromColumn(column);
            float y = board.SceneLayout?.HeightAtX(row, x) ?? Lawnf.GetBoxYFromRow(row);
            var dropPosition = new Vector2(x, y);

            for (int i = 0; i < 10; i++)
                Lawnf.SetDroppedCard(dropPosition, PlantType.GoldScaryPot, 0);

            Listen(GameEvent.BoardWaveAdd, () =>
            {
                if (board == null || Board.Instance != board) return;
                int count = board.theWave % 10 == 0 ? 5 : 1;
                for (int i = 0; i < count; i++)
                    Lawnf.SetDroppedCard(dropPosition, PlantType.GoldScaryPot, 0);
            });
        }

        public override void OnBoardStart(Board board)
        {
            OnSelect(board);
        }
    }
}
