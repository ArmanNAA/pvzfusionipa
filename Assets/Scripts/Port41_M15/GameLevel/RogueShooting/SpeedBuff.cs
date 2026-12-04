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
    public class SpeedBuff : GeneralBuff
    {
        private const float BaseSpeed = 0.2f;

        public override string Description
        {
            get
            {
                float cur = TravelMgr.Instance != null && TravelMgr.Instance.data != null
                    ? TravelMgr.Instance.data.GetSpeed(plantType)
                    : 0f;
                return DescribeBonus(BaseSpeed, cur, "速度增幅");
            }
        }
        public override int MaxCount => 50;
        public override string Title => "强化：速度";

        public SpeedBuff(PlantType type)
        {
            plantType = type;
            if (UnityEngine.Random.value < 0.05f)
                randomQuality = Quality.random;
            else if (ShootingManager.Instance != null)
                randomQuality = ShootingManager.Instance.GetRandomQuality(true, false);
            else
                randomQuality = Quality.Default;
        }
        public override void OnGet()
        {
            var range = GetAmountRange(BaseSpeed);
            float amt = range.Item1;
            if (Rarity == Quality.random)
            {
                amt = UnityEngine.Random.Range(range.Item1, range.Item2);
                if (InGameText.Instance != null)
                    InGameText.Instance.ShowText($"获得了{amt * 100f:F0}%速度增幅", 3f, -400f);
            }
            GrantedAmount = amt;
            if (TravelMgr.Instance != null && TravelMgr.Instance.data != null)
                TravelMgr.Instance.data.AddSpeed(plantType, amt);
            if (ShootingManager.Instance != null && ShootingManager.Instance.TryGetPlant(plantType, out var p) && p != null)
                p.AddSpeed(amt);
        }
    }
}
