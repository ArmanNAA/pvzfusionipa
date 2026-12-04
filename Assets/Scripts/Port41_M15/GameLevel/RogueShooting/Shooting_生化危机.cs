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
    public class Shooting_生化危机 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10014;
        public override string Description => "生化危机：植物消失时，在原地生成一只随机僵尸，该僵尸获得额外的血量和速度加成";
        public override int Point => 200;

        public Shooting_生化危机() { }

        public override void OnSelect(Board board)
        {
            if (board == null || Board.Instance != board) return;
            ListenWithData(GameEvent.OnPlantDeath, obj =>
            {
                if (!(obj is Plant plant) || plant == null || board == null || Board.Instance != board
                    || plant.board != board || board.createZombie == null) return;

                int wave = board.theWave;
                int zType = (int)ShootingManager.GetZombieType(wave);
                var go = board.createZombie.SpawnCombatZombie(plant.thePlantRow, zType, plant.transform.position.x, false);
                if (go != null && go.TryGetComponent<Zombie>(out var zombie))
                {
                    Lawnf.SetZombieHealth(zombie, 1f + wave / 5f);
                    zombie.theSpeed *= 1.5f;
                }
            });
        }
    }
}