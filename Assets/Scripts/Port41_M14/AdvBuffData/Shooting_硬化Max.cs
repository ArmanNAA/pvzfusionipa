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
    public class Shooting_硬化Max : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_硬化Max;
        public override string Description => "硬化-坚不可摧：全体植物受到的伤害降低90%，生命值降低时在原地发射一枚攻击力等同于自身最大生命值的豌豆子弹\n若拥有僵尸词条正当防卫则改为受到的伤害降低99%";

        public Shooting_硬化Max()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null || Board.Instance != board) return;
                    if (TravelMgr.Instance != null)
                        TravelMgr.Instance.damageReduction = Lawnf.TravelDebuff(TravelDebuff.Shooting_正当防卫) ? 0.99f : 0.9f;
                    ListenWithData(GameEvent.OnPlantInjured, obj => OnPlantInjured(board, obj));
                }

                private void OnPlantInjured(Board board, object obj)
                {
                    if (board == null || Board.Instance != board || !(obj is Plant p) || p == null || p.board != board
                        || !board.TryGetComponent<CreateBullet>(out var factory)) return;
                    if (Lawnf.TravelDebuff(TravelDebuff.Shooting_正当防卫)) return;
                    Vector3 pos = p.transform.position;
                    var bGo = factory.SetBullet(pos.x, pos.y + 0.5f, p.thePlantRow, 0, 0);
                    if (bGo != null && bGo.TryGetComponent<Bullet>(out var bullet))
                    {
                        bullet.Damage = p.thePlantMaxHealth;
                        bullet.fromType = (PlantType)p.thePlantType;
                    }
                }
    }
}
