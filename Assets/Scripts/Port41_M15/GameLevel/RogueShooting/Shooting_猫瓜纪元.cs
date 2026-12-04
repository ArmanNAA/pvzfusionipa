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
    public class Shooting_猫瓜纪元 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10041;
        public override string Description => "猫瓜纪元：僵尸出现时，有概率立即消失，并在原地生成一个继承血量的猫瓜僵尸，概率随波次增加";
        public override int Point => 500;

        public Shooting_猫瓜纪元() { }

        public override void OnSelect(Board board)
        {
            ListenWithData(GameEvent.OnZombieSpawn, obj =>
            {
                if (Shooting_成群结队.SpawnEffectInProgress || board == null || board != Board.Instance
                    || board.createZombie == null || !(obj is Zombie zombie) || zombie == null || zombie.board != board
                    || zombie.isMindControlled || zombie.theStatus == 1 || zombie is TrainingDummy
                    || TypeMgr.IsBossZombie(zombie.theZombieType))
                    return;

                float chance = Mathf.Clamp(board.theWave * 0.01f, 0.05f, 0.5f);
                if (UnityEngine.Random.value > chance) return;

                Shooting_成群结队.SpawnEffectInProgress = true;
                try
                {
                    var replacement = board.createZombie.SetZombie(0, zombie.theZombieRow, 133,
                        zombie.transform.position.x, false);
                    if (replacement == null || !replacement.TryGetComponent<Zombie>(out var spawned)) return;
                    long health = zombie.TotalAllHealth;
                    spawned.theMaxHealth = Lawnf.ToInt(health);
                    spawned.theHealth = health;
                    zombie.Die(2);
                }
                finally
                {
                    Shooting_成群结队.SpawnEffectInProgress = false;
                }
            });
        }
    }
}
