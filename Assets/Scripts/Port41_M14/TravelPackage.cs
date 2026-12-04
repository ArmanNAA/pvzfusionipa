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
using System.IO;
using System.Text.RegularExpressions;

public abstract class TravelPackage
{
    private readonly List<TravelDebuff> UniversalDebuffs = new List<TravelDebuff>();

    public virtual List<TravelDebuff> Debuffs => UniversalDebuffs;
    public virtual bool LandRoute => false;
    public virtual ZombieType RouteBossType => default(ZombieType);
    public virtual Dictionary<int, List<ZombieType>> Spawns => default(Dictionary<int, List<ZombieType>>);

    protected TravelPackage()
    {
        UniversalDebuffs.Clear();
        UniversalDebuffs.AddRange(new TravelDebuff[]
        {
            (TravelDebuff)1000, (TravelDebuff)1001, (TravelDebuff)1002, (TravelDebuff)1003,
            (TravelDebuff)1004, (TravelDebuff)1005, (TravelDebuff)1006, (TravelDebuff)1007,
            (TravelDebuff)1008, (TravelDebuff)1009, (TravelDebuff)1010, (TravelDebuff)1011,
            (TravelDebuff)1012, (TravelDebuff)1013, (TravelDebuff)1014, (TravelDebuff)1015,
            (TravelDebuff)1016, (TravelDebuff)1017, (TravelDebuff)28, (TravelDebuff)29, (TravelDebuff)20
        });
    }
    public virtual void Init()
    {
        var debuffs = Debuffs;
        if (debuffs == null) return;
        if (!ReferenceEquals(debuffs, UniversalDebuffs))
            foreach (var debuff in UniversalDebuffs)
                debuffs.TryAddUnique(debuff);

        var spawns = Spawns;
        if (spawns == null) return;
        foreach (var spawn in spawns)
        {
            if (spawn.Value == null) continue;
            foreach (var kv in TravelDictionary.debuffData)
            {
                if (spawn.Value.Contains(kv.Value.Item2))
                    debuffs.TryAddUnique(kv.Key);
            }
        }
    }
}
