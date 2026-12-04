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
public class TravelRoguePrismaticInvestmentState
{
    public int lastNode;
    public int lastBattleStarted;
    public int lastBattleEnded;
    public int lastSupplyNode;
    public List<TravelRoguePrismaticInvestmentProgress> progress = new List<TravelRoguePrismaticInvestmentProgress>();
    public List<TravelRogueEquipmentId> endorsementChoices = new List<TravelRogueEquipmentId>();
    public TravelRogueEquipmentId endorsement;
    public List<string> privilegedSources = new List<string>();
    public List<string> battlePrivilegedSources = new List<string>();

    public TravelRoguePrismaticInvestmentState()
    {
    }
}
