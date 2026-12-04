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

public class Invest_开源节流 : InvestBuffData
{
    public override string Description => "获得5000积分，如果上次在商店没有消耗积分，则每次进入新的一轮获得3000积分";

    public Invest_开源节流()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)2007;
    public override void OnBoardStart(Board board)
    {
        if (TravelMgr.Instance != null && TravelMgr.Instance.data != null && !TravelMgr.Instance.data.usePoint)
            board?.GetPoint(3000f);
    }
    public override void OnSelect(Board board)
    {
        board?.GetPoint(5000f);
    }
}
