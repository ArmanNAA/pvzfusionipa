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

public class Debuff_信息封锁II : BaseDebuff
{
    public override TravelDebuff BuffType => (TravelDebuff)1019;
    public override string Description => "信息封锁II：永久关闭僵尸显血";

    public Debuff_信息封锁II()
    {
    }
    public override void OnSelect(Board board) => Apply(board);

    public override void OnBoardStart(Board board) => Apply(board);

    public override void OnBoardLateStart(Board board)
    {
        if (board != null && Board.Instance == board) board.ShowZombieHealth(false);
    }

    private void Apply(Board board)
    {
        if (board == null || Board.Instance != board) return;
        board.ShowZombieHealth(false);
        ListenWithData(GameEvent.OnZombieSpawn, value =>
        {
            if (board == null || Board.Instance != board || !(value is Zombie unit)
                || unit == null || unit.board != board) return;
            var slider = unit.GetComponentInChildren<HealthSlider>(true);
            if (slider != null) slider.gameObject.SetActive(false);
        });
    }
}
