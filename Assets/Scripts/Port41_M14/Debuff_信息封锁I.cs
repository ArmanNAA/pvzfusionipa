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
using System.IO;
using System.Text.RegularExpressions;

public class Debuff_信息封锁I : BaseDebuff
{
    public override TravelDebuff BuffType => (TravelDebuff)1018;
    public override string Description => "信息封锁I：永久关闭植物显血";

    public Debuff_信息封锁I()
    {
    }
    public override void OnSelect(Board board) => Apply(board);

    public override void OnBoardStart(Board board) => Apply(board);

    public override void OnBoardLateStart(Board board)
    {
        if (board != null && Board.Instance == board) board.ShowPlantHealth(false);
    }

    private void Apply(Board board)
    {
        if (board == null || Board.Instance != board) return;
        board.showPlantHealth = 0;
        board.ShowPlantHealth(false);
        ListenWithData(GameEvent.OnPlantCreate, value =>
        {
            if (board == null || Board.Instance != board || !(value is Plant unit)
                || unit == null || unit.board != board) return;
            var slider = unit.GetComponentInChildren<HealthSlider>(true);
            if (slider != null) slider.gameObject.SetActive(false);
        });
    }
}
