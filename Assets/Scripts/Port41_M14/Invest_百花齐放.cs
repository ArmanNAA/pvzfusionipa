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

public class Invest_百花齐放 : InvestBuffData
{
    public override string Description => "每一轮开始时，场上每有一种不同类型的植物，在场全体植物获得2%生命提高，3%伤害增幅";

    public Invest_百花齐放()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)1003;
    public override void OnBoardStart(Board board)
    {
        int typeCount = Lawnf.GetPlantTypes(board).Count;
        foreach (var p in Lawnf.GetAllPlants(board))
            p?.ModifyHealth(PlantHealthAdder.Invest_百花齐放, typeCount * 0.02f);
        if (TravelMgr.Instance != null)
            TravelMgr.Instance.damageAmplification += typeCount * 0.03f;
    }
    public override void OnSelect(Board board) => OnBoardStart(board);
}
