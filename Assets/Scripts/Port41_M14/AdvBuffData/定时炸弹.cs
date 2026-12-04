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
    public class 定时炸弹 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)2009;
        public override string Description => "定时炸弹：魅惑僵尸死亡时，对附近释放爆炸对附近僵尸造成150%生命值上限的伤害";

        public 定时炸弹()
        {
        }

        public override void OnSelect(Board board)
        {
            OnBoardStart(board);
        }

        public override void OnBoardStart(Board board)
        {
            if (board == null) return;
            ListenWithData(GameEvent.ZombieDeath, obj =>
            {
                if (!(obj is Zombie zombie) || zombie == null || zombie.board != board || !zombie.isMindControlled)
                    return;
                Vector3 position = zombie.transform.position.Add(y: 0.7f);
                ParticleManager.Instance?.SetParticle(41, position, zombie.theZombieRow, true);
                GameAPP.PlaySound(43, 1f, 1f);
                int damage = (int)Math.Min(int.MaxValue, zombie.TotalAllHealth * 1.5d);
                var hitZombies = new HashSet<Zombie>();
                foreach (var collider in Physics2D.OverlapCircleAll(position, 1.5f, LayerMask.GetMask("Zombie")))
                {
                    if (collider != null && collider.TryGetComponent<Zombie>(out var target) && target != null
                        && target.board == board && Lawnf.InLandStatus(target) && hitZombies.Add(target))
                        target.TakeSourcedDamage(DamageType.NormalAll, damage, PlantType.Synergy_魅惑僵尸);
                }
            });
        }
    }
}
