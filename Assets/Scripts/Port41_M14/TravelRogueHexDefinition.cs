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

public sealed class TravelRogueHexDefinition
{
    public HexType id;
    public TravelRogueHexTier tier;
    public int minStage;
    public int maxStage;
    public string name;
    public string description;
    public int sourceId;
    public int stageMask;
    public string sourceDescription;
    public string adaptationReason;

    public TravelRogueHexDefinition()
    {
    }
    public bool Available(int stage)
    {
        if (stage < minStage || stage > maxStage) return false;
        if (stageMask != 0 && stage >= 1 && stage <= 30)
            return (stageMask & (1 << (stage - 1))) != 0;
        return true;
    }
}
