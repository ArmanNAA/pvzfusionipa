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

public class Invest_基层贡献 : InvestBuffData
{
    public override string Description => "每一轮开始时，场上每有一种非究极植物，我方植物获得3%伤害减免，最多计入10种";

    public Invest_基层贡献()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)10;
    public override void OnBoardStart(Board board)
    {
        int count = Lawnf.GetPlantTypes(board).Count(pt => !Lawnf.IsUltiPlant((int)pt));
        if (count > 10) count = 10;
        if (TravelMgr.Instance != null)
            TravelMgr.Instance.damageReduction += count * 0.03f;
    }
    public override void OnSelect(Board board) => OnBoardStart(board);
}
