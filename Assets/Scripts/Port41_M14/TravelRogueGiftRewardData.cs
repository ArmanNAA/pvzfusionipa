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
public class TravelRogueGiftRewardData
{
    [InspectorName("概率权重")]
    public int weight;
    [InspectorName("奖励类型")]
    public TravelRogueGiftRewardKind kind;
    [InspectorName("数量或积分")]
    public int amount;
    [InspectorName("最大数量（0为固定数量）")]
    public int maxAmount;
    [InspectorName("品质（装备1基础2进阶，卡牌1至5）")]
    public int quality;
    [InspectorName("道具")]
    public TravelRogueEquipmentId item;

    public TravelRogueGiftRewardData()
    {
    }
}
