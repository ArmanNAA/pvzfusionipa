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

public class Invest_降本增效 : InvestBuffData
{
    public override string Description => "铲除场上的全部植物，获得双倍阳光，在这一轮卡牌不再有冷却";

    public Invest_降本增效()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)1001;
    public override void OnSelect(Board board)
    {
        if (board == null || Board.Instance != board) return;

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

        var authoredHud = InGameUI.Instance;
        if (authoredHud != null)
        {
            foreach (var card in authoredHud.Cards)
            {
                if (card == null) continue;
                card.fullCD = 0f;
                card.CD = 0f;
            }
        }
        var legacyHud = InGameUIMgr.Instance;
        if (legacyHud != null && legacyHud.cardOnBank != null)
        {
            foreach (var go in legacyHud.cardOnBank)
            {
                if (go != null && go.TryGetComponent<CardUI>(out var card))
                {
                    card.fullCD = 0f;
                    card.CD = 0f;
                }
            }
        }
        board.GetSun(totalSun * 2f, true);
    }
}
