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
    public class Random_战力飙升 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)10008;
        public override string Description => "战力飙升：获得一个随机的究极植物，每一波僵尸出现时，该植物获得25%伤害加成，25%血量加成，10%速度加成";

        public Random_战力飙升()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    PlantType picked = (PlantType)900;
                    if (TravelDictionary.PlantInfo != null && TravelDictionary.PlantInfo.Count > 0)
                    {
                        var candidates = TravelDictionary.PlantInfo
                            .Where(kv => !TypeMgr.IsWaterPlant((int)kv.Key) && !TypeMgr.FlyingPlants((int)kv.Key))
                            .Select(kv => kv.Key)
                            .ToList();
                        if (candidates.Count > 0) picked = candidates.GetRandom();
                    }
                    Lawnf.SetDroppedCard(Vector2.zero, picked, 0, p =>
                    {
                        if (p == null) return;
                        Listen(GameEvent.BoardWaveAdd, () =>
                        {
                            if (p == null) return;
                            p.ModifyDamage(PlantDamageAdder.Random_战力飙升, 0.25f, true);
                            p.ModifyHealth(PlantHealthAdder.Random_战力飙升, 0.25f, true);
                            p.AddSpeed(0.1f);
                            p.attackSpeedAdder += 0.1f;
                            p.AddAttributeSpeed(0.1f);
                        });
                    });
                }
    }
}
