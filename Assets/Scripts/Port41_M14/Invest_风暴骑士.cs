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

public class Invest_风暴骑士 : InvestBuffData
{
    public override string Description => "每一轮开始时，每行最靠左的常规植物获得150%攻速加成，每一小波开始时，受到等同于生命值上限1000%的伤害";

    public Invest_风暴骑士()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)1005;
    public override void OnBoardStart(Board board)
    {
        if (board == null || Board.Instance != board) return;
        var targets = new List<Plant>();
        for (int r = 0; r < board.roadNum; r++)
        {
            foreach (var p in Lawnf.Get1x1Plants(0, r))
            {
                if (p == null || p.isFly || p.isPumpkin || p.isPot || p.isLily) continue;
                targets.Add(p);
                p.thePlantSpeed *= 1.5f;
                p.AddAttackSpeedAdder(1.5f);
            }
        }
        Listen(GameEvent.BoardWaveAdd, () =>
        {
            if (board == null || Board.Instance != board) return;

            for (int i = targets.Count - 1; i >= 0; i--)
            {
                var p = targets[i];
                if (p != null && p.board == board)
                    p.TakeDamage(p.thePlantMaxHealth * 10);
            }
        });
    }
    public override void OnSelect(Board board) => OnBoardStart(board);
}
