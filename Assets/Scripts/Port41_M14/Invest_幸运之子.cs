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

public class Invest_幸运之子 : InvestBuffData
{
    public override string Description => "我方小队的幸运一击率提高30%，当幸运一击率达到100%以上时，幸运一击伤害增加40%";

    public Invest_幸运之子()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)2005;
    public override void OnBoardLateStart(Board board)
    {
        if (TravelMgr.Instance != null && TravelMgr.Instance.LuckyStrike >= 1f)
            TravelMgr.Instance.luckyDamage += 0.4f;
    }
    public override void OnBoardStart(Board board)
    {
        if (TravelMgr.Instance != null)
            TravelMgr.Instance.luckyStrike += 0.3f;
    }
    public override void OnSelect(Board board) => OnBoardStart(board);
}
