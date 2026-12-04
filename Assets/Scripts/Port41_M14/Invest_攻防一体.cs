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

public class Invest_攻防一体 : InvestBuffData
{
    public override string Description => "我方小队获得25%伤害减免，且获得等同于伤害减免的幸运一击率";

    public Invest_攻防一体()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)2001;
    public override void OnBoardLateStart(Board board)
    {
        if (TravelMgr.Instance != null)
            TravelMgr.Instance.luckyStrike += TravelMgr.Instance.damageReduction;
    }
    public override void OnBoardStart(Board board)
    {
        if (TravelMgr.Instance != null)
            TravelMgr.Instance.damageReduction += 0.25f;
    }
    public override void OnSelect(Board board) => OnBoardStart(board);
}
