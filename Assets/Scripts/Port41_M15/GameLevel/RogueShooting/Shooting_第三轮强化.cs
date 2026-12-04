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
    public class Shooting_第三轮强化 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10003;
        public override string Description => "第三轮回强化：第三轮回的僵尸血量提高60%，速度提高30%";
        public override int Point => 250;

        public Shooting_第三轮强化() { }

        public override void OnSelect(Board board)
        {
            if (ShootingManager.Instance != null)
            {
                ShootingManager.Instance.healthMultiplier3 *= 1.6f;
                ShootingManager.Instance.speedMultiplier3 *= 1.3f;
                ShootingManager.Instance.UpdateRoundData();
            }
        }
    }
}