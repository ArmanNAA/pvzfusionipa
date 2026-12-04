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
    public class Shooting_成群结队 : BaseDebuff
    {
        internal static bool SpawnEffectInProgress { get; set; }
        public override TravelDebuff BuffType => (TravelDebuff)10008;
        public override string Description => "成群结队：僵尸出现时，有概率额外出现一次（领袖和boss除外），概率随关卡波次提高";
        public override int Point => 400;

        public Shooting_成群结队() { }

        public override void OnSelect(Board board)
        {
            ListenWithData(GameEvent.OnZombieSpawn, obj =>
            {
                if (SpawnEffectInProgress || board == null || board != Board.Instance || board.createZombie == null
                    || !(obj is Zombie zombie) || zombie == null || zombie.board != board || zombie.isMindControlled
                    || zombie.theStatus == 1 || zombie is TrainingDummy || zombie.theZombieType == 326
                    || zombie.theZombieType == 54 || TypeMgr.IsBossZombie(zombie.theZombieType)
                    || TypeMgr.IsLeaderZombie(zombie.theZombieType))
                    return;

                float chance = Mathf.Clamp(board.theWave * 0.01f, 0.05f, 0.5f);
                if (UnityEngine.Random.value > chance) return;

                SpawnEffectInProgress = true;
                try
                {
                    float x = zombie.transform.position.x + UnityEngine.Random.Range(0f, 0.5f);
                    board.createZombie.SetZombie(0, zombie.theZombieRow, zombie.theZombieType, x, false);
                }
                finally
                {
                    SpawnEffectInProgress = false;
                }
            });
        }
    }
}
