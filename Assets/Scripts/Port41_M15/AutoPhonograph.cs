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

public class AutoPhonograph : GardenEquipment
{
    public AutoPhonograph()
    {
    }
    protected override void TimeUp()
    {
        if (garden == null || garden.plants == null) return;
        bool cared = false;
        foreach (var plant in garden.plants.Values)
        {
            if (plant == null) continue;
                if (plant.satisfied && plant.cultivateLevel < 6)
                    plant.satisfied = false;
            if (!plant.satisfied && plant.needTool == ToolType.Phonograph)
            {
                int previousLevel = plant.cultivateLevel;
                plant.Cultivated(ToolType.Phonograph);
                if (plant.cultivateLevel > previousLevel) cared = true;
            }
        }
        if (cared) GameAPP.PlaySound(20);
    }
}
