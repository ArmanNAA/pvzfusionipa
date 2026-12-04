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

[Serializable]
public class HoverGardenPlantData
{
    public HoverGardenKind kind;
    public int quality;
    public int purchaseCost;
    public float work;
    public float replanting;
    public int recipe;
    public float coffee;
    public int coffeeQuality;
    public float coffeeCooldown;
    public float attackCountdown;
    public float attributeCountdown;
    public bool hasPending;
    public HoverGardenCardData pending;
    public bool harvestCharged;
    public int nurseryProducts;

    public HoverGardenPlantData()
    {
    }
    public HoverGardenPlantData Copy()
    {
        var copy = (HoverGardenPlantData)MemberwiseClone();
        copy.pending = pending?.Copy();
        return copy;
    }
}
