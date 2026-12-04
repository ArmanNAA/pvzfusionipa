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
    public class Random_草坪清理大师 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10014;
        public override string Description => "草坪清理大师：释放当前小推车，并重新获得一列小推车";

        public Random_草坪清理大师()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    if (board.mowerArray != null)
                    {
                        foreach (var go in board.mowerArray)
                        {
                            if (go != null && go.TryGetComponent<Mower>(out var mower))
                            {
                                mower.StartMove();
                            }
                        }
                        Array.Clear(board.mowerArray, 0, board.mowerArray.Length);
                    }
                    var init = board.GetComponent<InitBoard>();
                    if (init != null)
                        init.InitMower();
                    else
                        board.GetComponent<CreateMower>()?.SetMower(board.roadType);
                }
    }
}
