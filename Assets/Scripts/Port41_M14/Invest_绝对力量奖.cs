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

public class Invest_绝对力量奖 : InvestBuffData
{
    public override string Description => "每一轮开始时，攻击力最高的6株植物获得30%伤害加成";

    public Invest_绝对力量奖()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)11;
    public override void OnBoardStart(Board board)
    {
        var top = Lawnf.GetAllPlants(board)
            .Where(p => p != null)
            .OrderByDescending(p => p.attackDamage)
            .Take(6)
            .ToList();
        foreach (var p in top)
            p.ModifyDamage(PlantDamageAdder.绝对力量奖, 0.3f);
    }
}
