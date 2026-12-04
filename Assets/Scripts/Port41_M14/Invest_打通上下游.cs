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

public class Invest_打通上下游 : InvestBuffData
{
    public override string Description => "我方小队获得10%幸运一击率，每一轮开始时，幸运一击率额外提高1%";

    public Invest_打通上下游()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)1008;
    public override void OnBoardStart(Board board)
    {
        if (TravelMgr.Instance == null) return;
        TravelMgr.Instance.luckyStrike += 0.1f;
        if (TravelMgr.Instance.data != null)
            TravelMgr.Instance.data.moreLuckyStrike += 0.01f;
    }
    public override void OnSelect(Board board) => OnBoardStart(board);
}
