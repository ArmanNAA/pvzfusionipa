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

public class Invest_野蛮成长 : InvestBuffData
{
    public override string Description => "每一轮开始时，每个植物有50%概率获得100%攻击力加成";

    public Invest_野蛮成长()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)2002;
    public override void OnBoardStart(Board board)
    {
        if (board == null) return;
        int boosted = 0;
        foreach (var p in Lawnf.GetAllPlants(board))
        {
            if (p != null && UnityEngine.Random.Range(0, 2) == 0)
            {
                p.ModifyDamage(PlantDamageAdder.Invest_野蛮成长, 1f);
                boosted++;
            }
        }
        if (boosted > 0) InGameText.Instance?.ShowText($"野蛮成长：{boosted}株植物伤害翻倍", 2.5f, -400f);
    }
}
