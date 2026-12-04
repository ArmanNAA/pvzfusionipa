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

public class Invest_当头一棒 : InvestBuffData
{
    public override string Description => "每波僵尸出现时，对血量最高的僵尸造成1500%基础伤害";

    public Invest_当头一棒()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)8;
    public override void OnBoardStart(Board board)
    {
        if (board == null) return;

        Listen(GameEvent.SpawnOver, () =>
        {
            if (Board.Instance != board) return;

            var z = Lawnf.GetAllZombies(board)
                .Where(x => x != null && x.theStatus != 1 && !x.isMindControlled)
                .OrderByDescending(x => x.CurrentAllHealth)
                .FirstOrDefault();
            if (z != null && TravelMgr.Instance != null)
                z.TakeDamage(0, TravelMgr.Instance.BasicDamage * 15);
        });
    }
}
