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

public class Invest_无伤通关 : InvestBuffData
{
    public override string Description => "每一轮结束时，若没有植物血量低于0，获得1500积分，全体植物血量增加5%";

    public Invest_无伤通关()
    {
    }
    private void Action(object obj)
    {
        if (TravelMgr.Instance != null)
            TravelMgr.Instance.plantZeroHealth = true;
    }
    public override InvestBuff GetBuffType() => (InvestBuff)2;
    public override void OnBoardEnd(Board board)
    {
        if (TravelMgr.Instance != null && !TravelMgr.Instance.plantZeroHealth)
            board?.GetPoint(1500f);
    }
    public override void OnBoardStart(Board board)
    {
        ListenWithData(GameEvent.PlantZeroHealth, Action);
    }
    public override void ReinforcePlant(Board board, Plant plant)
    {
        plant?.ModifyHealth(PlantHealthAdder.Invest_无伤通关, 0.05f);
    }
}
