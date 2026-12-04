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
    public class StarUpBuff : BaseBuff
    {
        private readonly PlantType targetType;

        public override float AppearWeight => 0.003f;
        public override string Description => $"{Lawnf.GetName(targetType)}升级成星辉形态";
        public override int MaxCount => 1;
        public override Quality Rarity => Quality.iridescent;
        public override PlantType ShowType => targetType;
        public override string Title => "超进化：星辉";

        public StarUpBuff(PlantType target)
        {
            targetType = target;
        }
        public override void OnGet()
        {
            SafeModify(p =>
            {
                p.Recover(Mathf.Max(50, p.thePlantMaxHealth / 2));
                p.ModifyDamage(PlantDamageAdder.Shooting, 0.5f, true);
            });
            GameAPP.PlaySound(25);
        }
    }
}
