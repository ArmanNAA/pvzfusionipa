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
    public class Shooting_秽土转生 : BaseDebuff
    {
        private readonly HashSet<Zombie> revived = new HashSet<Zombie>();
        public override TravelDebuff BuffType => (TravelDebuff)10026;
        public override string Description => "秽土转生：僵尸死亡后有概率从本行最右侧复活为其他僵尸（对领袖和boss无效），概率随波次增加";
        public override int Point => 500;

        public Shooting_秽土转生() { }

        public override void OnSelect(Board board)
        {
            revived.Clear();
            ListenWithData(GameEvent.ZombieDeath, obj =>
            {
                if (!(obj is Zombie zombie) || zombie == null || revived.Remove(zombie)
                    || Shooting_成群结队.SpawnEffectInProgress
                    || board == null || board != Board.Instance || zombie.board != board
                    || board.createZombie == null || zombie is TrainingDummy || zombie.isMindControlled
                    || TypeMgr.IsBossZombie(zombie.theZombieType) || TypeMgr.IsLeaderZombie(zombie.theZombieType))
                    return;

                float chance = Mathf.Clamp(board.theWave * 0.005f, 0.05f, 0.3f);
                if (UnityEngine.Random.value > chance) return;

                Shooting_成群结队.SpawnEffectInProgress = true;
                try
                {
                    int zombieType = (int)ShootingManager.GetZombieType(board.theWave);
                    var replacement = board.createZombie.SetZombie(0, zombie.theZombieRow, zombieType,
                        CreateZombie.GetDefaultEntranceX(board), false);
                    if (replacement != null && replacement.TryGetComponent<Zombie>(out var spawned))
                        revived.Add(spawned);
                }
                finally
                {
                    Shooting_成群结队.SpawnEffectInProgress = false;
                }
            });
        }

        public override void EndRuntime()
        {
            base.EndRuntime();
            revived.Clear();
        }
    }
}
