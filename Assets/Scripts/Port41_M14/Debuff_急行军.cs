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

public class Debuff_急行军 : BaseDebuff
{
    public override TravelDebuff BuffType => (TravelDebuff)1011;
    public override string Description => "急行军：第一波僵尸到达时间降低至5秒，僵尸刷新间隔降低至15秒";

    public Debuff_急行军()
    {
    }
    public override void OnBoardStart(Board board)
    {
        if (board == null) return;
        board.newZombieWaveCountDown = 5f;
        board.nextZombieWaveCountDown = 15f;
        if (board.boardData != null) board.boardData.waveInterval = 15f;
    }
    public override void OnSelect(Board board)
    {
        if (board != null) OnBoardStart(board);
    }
}
