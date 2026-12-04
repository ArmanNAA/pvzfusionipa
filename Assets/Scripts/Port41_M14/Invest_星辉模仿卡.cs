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

public class Invest_星辉模仿卡 : InvestBuffData
{
    public override string Description => "每一轮开始时，获得一张星辉模仿卡（模仿植物时，如果植物有星辉形态，则会生成一张星辉植物卡）";

    public Invest_星辉模仿卡()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)2010;
    public override void OnBoardStart(Board board)
    {
        var cardGo = Lawnf.SetDroppedCard(Vector2.zero, 245);
        if (cardGo != null && cardGo.TryGetComponent<CardUI>(out var card))
            card.plantAction += p => p?.StarUp();
    }
    public override void OnSelect(Board board) => OnBoardStart(board);
}
