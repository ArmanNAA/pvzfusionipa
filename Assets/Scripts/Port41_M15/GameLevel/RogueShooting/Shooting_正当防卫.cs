using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using UI;

namespace GameLevel.RogueShooting
{
    public class Shooting_正当防卫 : BaseDebuff
    {
        private const int CurseProjectile = 229;
        private const float TriggerInterval = 0.02f;
        private float lastTime;
        public override TravelDebuff BuffType => (TravelDebuff)10018;
        public override string Description => "正当防卫：僵尸受到伤害时，原地生成一个僵尸方的诅咒子弹，伤害为自身攻击力的50%，最低100，0.02秒内最多触发1次";
        public override int Point => 600;

        public Shooting_正当防卫() { }

        public override void OnSelect(Board board)
        {
            lastTime = float.NegativeInfinity;
            ListenOnZombieTakeDamage(info =>
            {
                var zombie = info.zombie;
                if (board == null || board != Board.Instance || zombie == null || zombie.board != board
                    || zombie.isMindControlled || zombie.theStatus == 1 || CreateBullet.Instance == null
                    || Time.time - lastTime < TriggerInterval)
                    return;

                lastTime = Time.time;
                Vector3 position = zombie.transform.position;
                int damage = Mathf.Max(100, Lawnf.ToInt(Lawnf.MultiplyPercent((long)zombie.theAttackDamage, 50f)));
                var projectile = Port41BulletHelper.SpawnBullet(position.x, position.y + 0.7f,
                    zombie.theZombieRow, CurseProjectile, (int)BulletMoveWay.Left, damage);
                if (projectile != null && projectile.TryGetComponent<Bullet>(out var bullet))
                    bullet.isZombieBullet = true;
            });
        }
    }
}
