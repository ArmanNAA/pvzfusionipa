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
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

[Serializable]
public class TravelRogueEquipmentPlantState
{
    public int node;
    public float rageUntil;
    public float pistolUntil;
    public int pistolStacks;
    public float pistolReady;
    public float lifeReady;
    public float healRemainder;
    public float shieldRemainder;
    public string wardSource;

    public TravelRogueEquipmentPlantState()
    {
    }
    public TravelRogueEquipmentPlantState Copy()
    {
        return new TravelRogueEquipmentPlantState
        {
            node = node,
            rageUntil = rageUntil,
            pistolUntil = pistolUntil,
            pistolStacks = pistolStacks,
            pistolReady = pistolReady,
            lifeReady = lifeReady,
            healRemainder = healRemainder,
            shieldRemainder = shieldRemainder,
            wardSource = wardSource
        };
    }
    public static TravelRogueEquipmentPlantState Fuse(IEnumerable<TravelRoguePlantData> materials)
    {
        if (materials == null) return null;
        TravelRogueEquipmentPlantState result = null;
        foreach (var mat in materials)
        {
            var s = mat?.combat;
            if (s == null) continue;
            if (result == null)
            {
                result = s.Copy();
                continue;
            }
            result.node = Mathf.Max(result.node, s.node);
            result.rageUntil = Mathf.Max(result.rageUntil, s.rageUntil);
            result.pistolUntil = Mathf.Max(result.pistolUntil, s.pistolUntil);
            result.pistolStacks += s.pistolStacks;
            result.pistolReady = Mathf.Max(result.pistolReady, s.pistolReady);
            result.lifeReady = Mathf.Max(result.lifeReady, s.lifeReady);
            result.healRemainder += s.healRemainder;
            result.shieldRemainder += s.shieldRemainder;
            if (string.IsNullOrEmpty(result.wardSource)) result.wardSource = s.wardSource;
        }
        return result;
    }
}
