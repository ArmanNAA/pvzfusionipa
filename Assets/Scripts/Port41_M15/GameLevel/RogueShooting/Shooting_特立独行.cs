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
    public class Shooting_特立独行 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10009;
        public override string Description => "特立独行：僵尸出现时，有概率立即消失，并使随机的一个其他僵尸获得自身80%生命值（对领袖和boss无效），概率随关卡波次提高";
        public override int Point => 1000;

        public Shooting_特立独行() { }

        public override void OnSelect(Board board)
        {
            ListenWithData(GameEvent.OnZombieSpawn, obj =>
            {
                if (board == null) return;
                float chance = Mathf.Clamp(board.theWave * 0.01f, 0.05f, 0.5f);
                if (UnityEngine.Random.value > chance) return;
                if (obj is Zombie z && !z.isMindControlled && !TypeMgr.IsBossZombie(z.theZombieType) && !(z is TrainingDummy))
                {
                    var peers = Lawnf.GetAllZombies(board).Where(a => a != null && a != z && !a.isMindControlled && !TypeMgr.IsBossZombie(a.theZombieType)).ToList();
                    if (peers.Count == 0) return;
                    var host = peers[UnityEngine.Random.Range(0, peers.Count)];
                    long bonus = (long)Lawnf.Multiply(Lawnf.ToInt(z.TotalAllHealth), 0.8f);
                    host.theMaxHealth = (int)Math.Min(int.MaxValue, host.theMaxHealth + bonus);
                    host.theHealth = Mathf.Min(int.MaxValue, host.theHealth + bonus);
                    z.Die(2);
                }
            });
        }
    }
}