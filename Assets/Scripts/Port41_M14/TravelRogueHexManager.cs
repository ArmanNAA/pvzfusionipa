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

public class TravelRogueHexManager
{
    public Dictionary<HexType, TravelRogueHex> hexDictionaly = new Dictionary<HexType, TravelRogueHex>();

    public TravelRogueHexManager()
    {
        LoadHex();
    }
    private void LoadHex()
    {
        if (hexDictionaly == null) hexDictionaly = new Dictionary<HexType, TravelRogueHex>();
        var asm = typeof(TravelRogueHex).Assembly;
        foreach (var t in asm.GetTypes())
        {
            if (t != null && typeof(TravelRogueHex).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
            {
                if (Activator.CreateInstance(t) is TravelRogueHex inst && !hexDictionaly.ContainsKey(inst.HexType))
                    hexDictionaly.Add(inst.HexType, inst);
            }
        }
    }
}
