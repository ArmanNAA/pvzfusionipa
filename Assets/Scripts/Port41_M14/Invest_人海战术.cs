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

public class Invest_人海战术 : InvestBuffData
{
    public override string Description => "我方小队获得20%攻击力加成，每一轮开始时，若我方小队的植物数量大于200，全场植物获得50%攻击力加成";

    public Invest_人海战术()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)1009;
    public override void OnBoardStart(Board board)
    {
        var all = Lawnf.GetAllPlants(board);
        if (all != null && all.Count > 200)
        {
            foreach (var p in all)
                p?.ModifyDamage(PlantDamageAdder.Invest_人海战术, 0.5f);
        }
    }
    public override void OnSelect(Board board) => OnBoardStart(board);
    public override void ReinforcePlant(Board board, Plant plant)
    {
        plant?.ModifyDamage(PlantDamageAdder.Invest_人海战术, 0.2f);
    }
}
