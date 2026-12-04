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

public class Invest_完美开局 : InvestBuffData
{
    private bool cleared;
    public override string Description => "在关卡进度前50%时，植物攻击力增加40%";

    public Invest_完美开局()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)0;
    public override void OnBoardStart(Board board)
    {
        cleared = false;
        Listen(GameEvent.BoardWaveAdd, () =>
        {
            if (cleared || board == null) return;
            if (board.theWave > board.theMaxWave / 2)
            {
                cleared = true;
                foreach (var p in Lawnf.GetAllPlants(board))
                    p?.ModifyDamage(PlantDamageAdder.Invest_完美开局, 0f);
            }
        });
    }
    public override void OnSelect(Board board) => OnBoardStart(board);
    public override void ReinforcePlant(Board board, Plant plant)
    {
        if (board != null && board.theWave <= board.theMaxWave / 2)
            plant?.ModifyDamage(PlantDamageAdder.Invest_完美开局, 0.4f);
    }
}
