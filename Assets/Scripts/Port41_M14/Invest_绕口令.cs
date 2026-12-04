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

public class Invest_绕口令 : InvestBuffData
{
    public override string Description => "每一轮开始时，每行最靠左的常规植物获得每行最靠右的常规植物最大生命值0.1%的攻击力加成，每行最靠右的常规植物获得每行最靠左的常规植物攻击力1000%的血量加成";

    public Invest_绕口令()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)1006;
    public override void OnBoardLateStart(Board board)
    {
        if (board == null) return;
        var plants = Lawnf.GetAllPlants(board);
        for (int r = 0; r < board.roadNum; r++)
        {
            var rowPlants = plants
                .Where(p => p != null && p.thePlantRow == r && !p.isFly && !p.isPot && !p.isPumpkin && !p.isLily)
                .OrderBy(p => p.thePlantColumn)
                .ToList();
            if (rowPlants.Count < 2) continue;
            var left = rowPlants[0];
            var right = rowPlants[rowPlants.Count - 1];
            var leftData = PlantDataManager.GetPlantData(left.thePlantType);
            var rightData = PlantDataManager.GetPlantData(right.thePlantType);
            left.ModifyDamage(PlantDamageAdder.Invest_绕口令, rightData.plantHealth * 0.001f);
            right.ModifyHealth(PlantHealthAdder.Invest_绕口令, leftData.attackDamage * 10f);
        }
    }
    public override void OnSelect(Board board) => OnBoardLateStart(board);
}
