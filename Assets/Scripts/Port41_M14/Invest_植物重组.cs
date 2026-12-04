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

public class Invest_植物重组 : InvestBuffData
{
    public override string Description => "将场上的植物变为随机植物，这一轮中手套不再有冷却，立即获得1000积分";

    public Invest_植物重组()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)3;
    public override void OnSelect(Board board)
    {
        if (board == null || Board.Instance != board) return;

        KeepGloveReady(board, GetRuntimeToken(board)).Forget();

        var factory = board.createPlant;
        var gift = GameAPP.plantPrefab[(int)PlantType.Present];
        if (factory != null && factory == CreatePlant.Instance && gift != null && gift.GetComponent<Present>() != null)
        {
            foreach (var plant in Lawnf.GetAllPlants(board))
            {
                if (Board.Instance != board) return;
                if (plant == null || plant.board != board) continue;
                int col = plant.thePlantColumn;
                int row = plant.thePlantRow;
                if (col < 0 || col >= board.boxType.GetLength(0) || row < 0 || row >= board.roadNum) continue;

                plant.Die(DieReason.ByShovel);
                if (Board.Instance != board || CreatePlant.Instance != factory) return;
                var replacement = factory.SetPlant(col, row, (int)PlantType.Present, isFreeSet: true);
                if (replacement != null && replacement.TryGetComponent<Present>(out var present))
                    present.SuperRandomPlant();
            }
        }
        if (Board.Instance == board) board.GetPoint(1000f);
    }

    public override void OnBoardStart(Board board)
    {
        if (board != null && Board.Instance == board)
            KeepGloveReady(board, GetRuntimeToken(board)).Forget();
    }

    private async UniTaskVoid KeepGloveReady(Board board, CancellationToken token)
    {
        GloveMgr glove = null;
        GameObject gloveBank = null;
        while (board != null && Board.Instance == board && !token.IsCancellationRequested)
        {
            var hud = InGameUI.Instance;
            var bank = hud != null ? hud.GloveBank : null;
            if (bank != gloveBank)
            {
                glove = null;
                gloveBank = bank;
            }
            if (glove == null && gloveBank != null)
                glove = gloveBank.transform.Find("Glove")?.GetComponent<GloveMgr>();
            if (glove != null && glove.defaultParent == gloveBank)
                glove.StartCooldown(0f);

            // Desktop placement runs in Update and touch placement runs in LateUpdate.
            if (await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate, token).SuppressCancellationThrow())
                return;
        }
    }
}
