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
    public class Shooting_幸运贷款 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10022;
        public override string Description => "幸运贷款：获得75幸运，但从第50波开始后每一波开始时，丢失1点幸运";
        public override int Point => 50;

        public Shooting_幸运贷款() { }

        public override void OnSelect(Board board)
        {
            if (ShootingManager.Instance != null)
                ShootingManager.Instance.Lucky += 0.75f;
            Listen(GameEvent.BoardWaveAdd, () =>
            {
                if (ShootingManager.Instance != null && Board.Instance != null && Board.Instance.theWave < 50)
                    ShootingManager.Instance.Lucky -= 0.01f;
            });
        }
    }
}