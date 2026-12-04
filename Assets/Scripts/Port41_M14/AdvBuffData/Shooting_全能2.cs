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
    public class Shooting_全能2 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_全能2;
        public override string Description => "沉淀-全能：幸运提高50，全体伤害增幅提高20%，获得2次刷新机会，复活时间降低20%";

        public Shooting_全能2()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (ShootingManager.Instance != null)
                    {
                        ShootingManager.Instance.Lucky += 0.5f;
                        ShootingManager.Instance.reviveTimer *= 0.8f;
                        ShootingManager.Instance.refreshCount += 2;
                    }
                    if (TravelMgr.Instance != null)
                        TravelMgr.Instance.damageAmplification += 0.2f;
                }
    }
}
