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
    public class Shooting_全能Max : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_全能Max;
        public override string Description => "全能-无懈可击：在场的全体植物获得500%生命值加成，300%独立伤害增幅，200%速度增幅，60%幸运一击率，150%幸运一击伤害";

        public Shooting_全能Max()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null || Board.Instance != board) return;
                    if (TravelMgr.Instance != null && TravelMgr.Instance.data != null)
                    {
                        var data = TravelMgr.Instance.data;
                        if (TravelDictionary.PlantInfo != null)
                        {
                            foreach (var pt in TravelDictionary.PlantInfo.Keys)
                            {
                                data.AddDamage(pt, 3f);
                                data.AddSpeed(pt, 2f);
                                data.AddHealth(pt, 5f);
                            }
                        }
                    }
                    foreach (var p in Lawnf.GetAllPlants(board))
                    {
                        if (p != null) p.AddSpeed(5f);
                    }
                    var manager = ShootingManager.Instance;
                    if (manager != null && manager.board == board)
                    {
                        manager.BaseDamageMultiplier += 1.5f;
                        manager.reviveTimer *= 0.6f;
                    }
                }
    }
}
