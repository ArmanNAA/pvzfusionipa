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
    public class WallNut : BaseConfig
    {
        public override PlantType PlantType => PlantType.WallNut;
        public override string Role => "输出/防御";
        public override List<BaseBuff> Buffs => new List<BaseBuff>
        {
            new UpgradeBuff(PlantType, (PlantType)1013),
            new UpgradeBuff(PlantType, (PlantType)1027),
            new UpgradeBuff(PlantType, (PlantType)1262),
            new UpgradeBuff(PlantType, (PlantType)1279),
            new UpgradeBuff(PlantType, PlantType.MachineNut),
            new UpgradeBuff(PlantType, PlantType.DoomNut),
        };

        public WallNut() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant == null) return;
        }
    }
}
