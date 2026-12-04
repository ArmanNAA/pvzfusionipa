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

public class Invest_养精蓄锐 : InvestBuffData
{
    public override string Description => "消耗你当前的全部积分，每消耗1000点积分，为全场植物永久提高1%幸运一击率";

    public Invest_养精蓄锐()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)2012;
    public override void OnSelect(Board board)
    {
        if (board == null || Board.Instance != board) return;
        var data = TravelMgr.Instance?.data;
        if (data == null) return;

        float points = board.thePoints;
        board.thePoints = 0f;
        data.moreLuckyStrike += (points / 1000f) * 0.01f;
    }
}
