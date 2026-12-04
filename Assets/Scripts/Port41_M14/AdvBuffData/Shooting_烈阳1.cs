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
    public class Shooting_烈阳1 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_烈阳1;
        public override string Description => "群攻-烈阳：在场上生成一个阳光反应器，周期性对全场僵尸造成伤害";

        public Shooting_烈阳1()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    var cm = board.GetComponent<CreateMower>();
                    if (cm == null) return;
                    for (int r = 0; r < board.roadNum; r++)
                    {
                        var mower = cm.SetMower(r, MowerType.SolarMower);
                        if (mower != null)
                        {
                            mower.transform.position = new Vector3(-6f, Lawnf.GetBoxYFromRow(r), 0f);
                        }
                    }
                }
    }
}
