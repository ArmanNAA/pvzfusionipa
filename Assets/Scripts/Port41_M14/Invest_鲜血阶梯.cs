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

public class Invest_鲜血阶梯 : InvestBuffData
{
    public override string Description => "每有一个领袖僵尸死亡，我方小队永久获得8%伤害增幅";

    public Invest_鲜血阶梯()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)2003;
    public override void OnBoardStart(Board board)
    {
        if (board == null || Board.Instance != board) return;
        var manager = TravelMgr.Instance;
        var run = manager != null ? manager.data : null;
        if (run == null) return;

        ListenWithData(GameEvent.ZombieDeath, obj =>
        {
            if (board == null || Board.Instance != board || manager == null
                || TravelMgr.Instance != manager || manager.data != run
                || !(obj is Zombie zombie) || zombie == null || zombie.board != board
                || !TypeMgr.IsLeaderZombie(zombie.theZombieType))
                return;

            run.damageAmplification += 0.08f;
        });
    }
    public override void OnSelect(Board board) => OnBoardStart(board);
}
