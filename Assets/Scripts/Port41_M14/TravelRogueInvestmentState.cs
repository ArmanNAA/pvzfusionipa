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
public sealed class TravelRogueInvestmentState
{
    public int lastNode;
    public int lastBattleNode;
    public int lastBattleStart;
    public bool spentInNode;
    public int refreshCount;
    public int craftRewardsThisNode;
    public int upgradeCredit;
    public int freePurchases;
    public int supplyAllRemaining;
    public int extraSupplyReduction;
    public int battleStreak;
    public List<TravelRogueInvestmentProgress> progress = new List<TravelRogueInvestmentProgress>();
    public List<TravelRogueInvestmentChoice> choices = new List<TravelRogueInvestmentChoice>();

    public int BenchLimit
    {
        get
        {
            int bonus = 0;
            if (progress != null)
            {
                for (int i = 0; i < progress.Count; i++)
                {
                    if (progress[i] != null && progress[i].hex == HexType.节省工位 && progress[i].counter > 0)
                        bonus += 3;
                }
            }
            return 9 + bonus;
        }
    }

    public TravelRogueInvestmentState()
    {
    }
}
