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

public class Invest_气氛组 : InvestBuffData
{
    public override string Description => "每一轮结束时，每有一种造成伤害为0的植物，获得300积分，最多计入10种";

    public Invest_气氛组()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)1;
    public override void OnBoardEnd(Board board)
    {
        var types = Lawnf.GetPlantTypes(board);
        int zeroDmgCount = types.Count(pt => board == null || board.damageReporter == null || board.damageReporter.GetDamage(pt) <= 0L);
        if (zeroDmgCount > 10) zeroDmgCount = 10;
        board?.GetPoint(zeroDmgCount * 300f);
    }
}
