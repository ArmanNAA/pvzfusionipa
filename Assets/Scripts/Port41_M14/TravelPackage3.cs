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

public class TravelPackage3 : TravelPackage
{
    private readonly List<TravelDebuff> _debuffs = new List<TravelDebuff> { (TravelDebuff)3005, (TravelDebuff)5000 };
    public override List<TravelDebuff> Debuffs => _debuffs;

    private readonly Dictionary<int, List<ZombieType>> _spawns = new Dictionary<int, List<ZombieType>>
    {
        { 1, new List<ZombieType> {  } },
        { 2, new List<ZombieType> { (ZombieType)202 } },
        { 3, new List<ZombieType> { (ZombieType)202, (ZombieType)225 } },
        { 4, new List<ZombieType> {  } },
        { 5, new List<ZombieType> { (ZombieType)207 } },
        { 6, new List<ZombieType> { (ZombieType)207, (ZombieType)209 } },
        { 7, new List<ZombieType> {  } },
        { 8, new List<ZombieType> { (ZombieType)237 } },
        { 9, new List<ZombieType> { (ZombieType)237, (ZombieType)203 } },
        { 10, new List<ZombieType> {  } },
        { 11, new List<ZombieType> { (ZombieType)200 } },
        { 12, new List<ZombieType> { (ZombieType)200, (ZombieType)236 } },
        { 13, new List<ZombieType> { (ZombieType)201 } },
        { 14, new List<ZombieType> { (ZombieType)240, (ZombieType)208 } },
        { 15, new List<ZombieType> { (ZombieType)240, (ZombieType)208, (ZombieType)201, (ZombieType)207 } },
        { 16, new List<ZombieType> { (ZombieType)200, (ZombieType)202 } },
        { 17, new List<ZombieType> { (ZombieType)200, (ZombieType)202, (ZombieType)237, (ZombieType)203 } },
        { 18, new List<ZombieType> { (ZombieType)200, (ZombieType)202, (ZombieType)237, (ZombieType)203, (ZombieType)240, (ZombieType)208, (ZombieType)201, (ZombieType)207 } },
        { 19, new List<ZombieType> { (ZombieType)208, (ZombieType)209 } },
        { 20, new List<ZombieType> { (ZombieType)208, (ZombieType)209, (ZombieType)225, (ZombieType)236 } },
        { 21, new List<ZombieType> { (ZombieType)208, (ZombieType)209, (ZombieType)225, (ZombieType)236, (ZombieType)200, (ZombieType)202, (ZombieType)237, (ZombieType)203, (ZombieType)240, (ZombieType)201, (ZombieType)207 } }
    };

    public override bool LandRoute => false;
    public override ZombieType RouteBossType => (ZombieType)222;
    public override Dictionary<int, List<ZombieType>> Spawns => _spawns;

    public TravelPackage3()
    {
    }
}
