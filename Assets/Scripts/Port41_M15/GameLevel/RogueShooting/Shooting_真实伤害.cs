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
    public class Shooting_真实伤害 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10027;
        public override string Description => "真实伤害：植物受到伤害后，额外受到30%的真实伤害";
        public override int Point => 300;

        public Shooting_真实伤害() { }

        public override void OnSelect(Board board)
        {
            ListenWithData(GameEvent.OnPlantInjured, obj =>
            {
                if (obj is Plant p)
                {
                    int extra = Lawnf.ToInt(Lawnf.MultiplyPercent(p.thePlantMaxHealth, 30f));
                    if (extra > 0) p.RealTakeDamage(extra);
                }
            });
        }
    }
}