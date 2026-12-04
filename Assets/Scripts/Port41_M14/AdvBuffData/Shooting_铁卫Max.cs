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
    public class Shooting_铁卫Max : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_铁卫Max;
        public override string Description => "铁卫-不灭之躯：植物在3格内造成伤害时可回复生命值和护盾（有上限）";

        public Shooting_铁卫Max()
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
                    float colW = Mathf.Max(0.5f, board.EnsureGridSystem().ColumnWidth);
                    float dx = (info.Zombie.transform.position.x - firstPlant.transform.position.x) / colW;
                    float dy = info.Zombie.theZombieRow - firstPlant.thePlantRow;
                    if (dx * dx + dy * dy <= 9f)
                    {
                        if (firstPlant.thePlantHealth < firstPlant.thePlantMaxHealth)
                            firstPlant.Recover(10);
                        else
                            firstPlant.shieldHealth = Mathf.Min(ShootingManager.ShieldHealth, firstPlant.shieldHealth + 30);
                    }
                }
    }
}
