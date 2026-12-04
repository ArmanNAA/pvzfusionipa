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

public class Invest_沙里淘金 : InvestBuffData
{
    public override string Description => "每次融合，获得一个随机礼盒";

    public Invest_沙里淘金()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)1012;
    public override void OnBoardStart(Board board)
    {
        if (board == null) return;

        ListenWithData(GameEvent.OnPlantMix, obj =>
        {
            if (Board.Instance != board || !(obj is Plant plant) || plant == null || plant.board != board)
                return;

            Vector2 position = plant.shadow != null ? (Vector2)plant.shadow.transform.position : (Vector2)plant.transform.position;
            Lawnf.SetDroppedCard(position + Vector2.up * 0.5f, 256);
        });
    }
    public override void OnSelect(Board board) => OnBoardStart(board);
}
