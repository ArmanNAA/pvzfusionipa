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
    public class Shooting_英雄退场 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10017;
        public override string Description => "英雄退场：每一波僵尸刷新时，词条数拿的最多的植物降低1%独立伤害增幅，最低为0";
        public override int Point => 150;

        public Shooting_英雄退场() { }

        public override void OnSelect(Board board)
        {
            Listen(GameEvent.BoardWaveAdd, () =>
            {
                var sm = ShootingManager.Instance;
                var td = TravelMgr.Instance != null ? TravelMgr.Instance.data : null;
                if (sm == null || td == null || sm.plantBuffRecords.Count == 0) return;
                var topPlant = sm.plantBuffRecords.Keys.OrderByDescending(pt => sm.GetPlantBuffsCount(pt)).FirstOrDefault();
                td.AddDamage(topPlant, -0.01f);
                if (td.GetDamageMultiplier(topPlant) < 0f)
                    td.SetDamage(topPlant, 0f);
            });
        }
    }
}