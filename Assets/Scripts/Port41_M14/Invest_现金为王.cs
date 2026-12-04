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

public class Invest_现金为王 : InvestBuffData
{
    public override string Description => "铲除场上的全部植物，获得双倍阳光，之后每次进入战斗时，为我方全部植物提供护盾，护盾量为铲除植物的阳光数";

    public Invest_现金为王()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)1000;
    public override void OnBoardStart(Board board)
    {
        if (board == null || Board.Instance != board) return;
        var data = TravelMgr.Instance?.data;
        if (data == null) return;
        int shield = data.shieldCount;
        if (shield <= 0) return;
        foreach (var p in Lawnf.GetAllPlants(board))
            p?.GetShield(shield);
    }
    public override void OnSelect(Board board)
    {
        if (board == null || Board.Instance != board) return;
        var manager = TravelMgr.Instance;
        var data = manager != null ? manager.data : null;
        float totalSun = 0f;
        var plants = Lawnf.GetAllPlants(board);
        foreach (var p in plants)
        {
            if (p == null) continue;
            var pd = PlantDataManager.GetPlantData(p.thePlantType);
            totalSun += pd.cardPrice;
            p.Die(DieReason.ByShovel);
        }
        if (board == null || Board.Instance != board) return;

        if (data != null && manager != null && TravelMgr.Instance == manager && manager.data == data)
            data.shieldCount = Mathf.RoundToInt(totalSun);
        board.GetSun(totalSun * 2f, true);
    }
}
