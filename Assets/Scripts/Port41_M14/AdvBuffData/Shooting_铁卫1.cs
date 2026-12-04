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
    public class Shooting_铁卫1 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_铁卫1;
        public override string Description => "狂战-铁卫：植物在右4列时，对僵尸额外造成30%伤害";

        public Shooting_铁卫1()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null || Board.Instance != board) return;
                    ListenOnZombieTakeDamage(info => OnZombieTakeDamage(board, info));
                }

                private void OnZombieTakeDamage(Board board, DamageInfo info)
                {
                    if (board == null || Board.Instance != board || info.Zombie == null || info.Zombie.board != board) return;
                    var firstPlant = Lawnf.GetAllPlants(board).FirstOrDefault(p => p != null && p.thePlantType == (int)info.PlantType);
                    if (firstPlant == null) return;
                    if (firstPlant.thePlantColumn < board.columnNum - 4) return;
                    float pct = Lawnf.TravelAdvanced(AdvBuff.Shooting_铁卫2) ? 100f : 30f;
                    int bonus = Lawnf.ToInt(Lawnf.MultiplyPercent(info.Damage, pct));
                    if (bonus <= 0) return;
                    info.Zombie.ApplyDamage(DamageType.Shieldless, bonus);
                    board.EnsureDamageReporter()?.Report((PlantType)info.PlantType, bonus);
                }
    }
}
