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

public class Invest_超光速提拔 : InvestBuffData
{
    public override string Description => "每一轮开始时，使一个随机的非究常规植物升至3星";

    public Invest_超光速提拔()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)2004;
    public override void OnBoardStart(Board board)
    {
        var list = Lawnf.GetAllPlants(board)
            .Where(p => p != null && !Lawnf.IsUltiPlant(p.thePlantType) && !p.isFly && !p.isPot && !p.isPumpkin && !p.isLily)
            .ToList();
        if (list.Count > 0)
            list[UnityEngine.Random.Range(0, list.Count)]?.Upgrade(3, true);
    }
    public override void OnSelect(Board board) => OnBoardStart(board);
}
