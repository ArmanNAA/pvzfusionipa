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

public class Invest_究极支援 : InvestBuffData
{
    public override string Description => "立即获取10个随机究级植物";

    public Invest_究极支援()
    {
    }
    public override InvestBuff GetBuffType() => (InvestBuff)4;
    public override void OnSelect(Board board)
    {
        if (board == null || Board.Instance != board) return;
        var pool = Lawnf.GetUltimatePlantTypes().Where(pt => !TypeMgr.IsWaterPlant((int)pt)).ToList();
        if (pool.Count == 0) return;
        for (int i = 0; i < 10; i++)
            Lawnf.SetDroppedCard(Vector2.zero, (int)pool[UnityEngine.Random.Range(0, pool.Count)]);
    }
}
