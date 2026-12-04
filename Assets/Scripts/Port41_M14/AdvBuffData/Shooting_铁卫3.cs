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
    public class Shooting_铁卫3 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_铁卫3;
        public override string Description => "狂战-铁卫：立即获得碾压保护、爆炸保护，并使全体植物立即获得25000护盾";

        public Shooting_铁卫3()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null || Board.Instance != board) return;
                    TravelMgr.Instance?.GetNormalBuff(AdvBuff.Shooting_爆炸保护);
                    var manager = ShootingManager.Instance;
                    if (board == null || Board.Instance != board || manager == null || manager.board != board) return;
                    foreach (var p in Lawnf.GetAllPlants(board))
                    {
                        if (p == null) continue;
                        p.uncrashable = true;
                        p.GetShield(25000f);
                    }
                }
    }
}
