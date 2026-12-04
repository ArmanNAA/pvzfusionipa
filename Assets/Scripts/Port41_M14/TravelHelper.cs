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

public static class TravelHelper
{
    public static HashSet<TravelDebuff> LeaderArmor = new HashSet<TravelDebuff>
    {
        (TravelDebuff)4002,
        (TravelDebuff)4003,
        (TravelDebuff)4001,
        (TravelDebuff)4000,
        (TravelDebuff)4004,
    };

    public static HashSet<TravelDebuff> LeaderAppear = new HashSet<TravelDebuff>
    {
        (TravelDebuff)3000,
        (TravelDebuff)3002,
        (TravelDebuff)3004,
        (TravelDebuff)3006,
        (TravelDebuff)3008,
        (TravelDebuff)3010,
        (TravelDebuff)3012,
        (TravelDebuff)3014,
        (TravelDebuff)3016,
        (TravelDebuff)3018,
        (TravelDebuff)3020,
        (TravelDebuff)3022,
        (TravelDebuff)3024,
        (TravelDebuff)3026,
    };

    public static List<PlantType> GetAllUltimatePlantTypes(bool isStrongUltimate, bool withSub = true)
    {
        var result = new List<PlantType>();
        if (TravelDictionary.PlantInfo == null) return result;
        foreach (var kv in TravelDictionary.PlantInfo)
        {
            if (kv.Value.Item4 != isStrongUltimate) continue;
            result.Add(kv.Key);
            if (withSub && kv.Value.Item1.HasValue)
                result.Add(kv.Value.Item1.Value);
        }
        return result;
    }

    public static PlantType GetPlantTypeFromBuff(object buff)
    {
        if (buff == null || TravelDictionary.PlantInfo == null) return PlantType.Nothing;
        foreach (var kv in TravelDictionary.PlantInfo)
        {
            if (Equals(kv.Value.Item2, buff) || Equals(kv.Value.Item3, buff))
                return kv.Key;
        }
        return PlantType.Nothing;
    }
}
