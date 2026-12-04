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

public class Invest_恢复生机 : InvestBuffData
{
    public override string Description => "每有一个领袖僵尸死亡，全体植物回复10%最大生命值";

    public Invest_恢复生机()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)5;
    public override void OnBoardStart(Board board)
    {
        if (board == null) return;

        ListenWithData(GameEvent.ZombieDeath, obj =>
        {
            if (Board.Instance != board || !(obj is Zombie zombie) || zombie == null
                || zombie.board != board || !TypeMgr.IsLeaderZombie(zombie.theZombieType))
                return;

            foreach (var plant in Lawnf.GetAllPlants(board))
            {
                if (plant != null && plant.thePlantHealth > 0 && plant.thePlantHealth < plant.thePlantMaxHealth)
                    plant.Recover(Mathf.Max(1, plant.thePlantMaxHealth / 10));
            }
        });
    }
}
