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

public class Invest_固定理财 : InvestBuffData
{
    public override string Description => "现在以及每一轮开始，获得1500积分和1次额外刷新次数";

    public Invest_固定理财()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)1010;
    public override void OnBoardStart(Board board)
    {
        board?.GetPoint(1500f);
        if (TravelMgr.Instance != null && TravelMgr.Instance.data != null)
            TravelMgr.Instance.data.extraRefreshCount += 1;
    }
    public override void OnSelect(Board board) => OnBoardStart(board);
}
