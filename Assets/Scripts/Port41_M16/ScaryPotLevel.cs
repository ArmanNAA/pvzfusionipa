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
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

public abstract class ScaryPotLevel : ChallengeLevelData
{
    private sealed class GloveUnlock
    {
        public bool Available;
    }

    private static readonly ConditionalWeakTable<Board, GloveUnlock> GloveUnlocks =
        new ConditionalWeakTable<Board, GloveUnlock>();

    internal static bool IsGloveUnlocked(Board board) =>
        GloveUnlocks.TryGetValue(board, out var unlock) && unlock.Available;

    internal static void ScheduleGloveUnlock(Board board)
    {
        if (board == null || !board.boardTag.isScaryPot || Lawnf.GetScaryPotNum(board) != 0
            || GloveUnlocks.TryGetValue(board, out _))
            return;
        var unlock = new GloveUnlock();
        GloveUnlocks.Add(board, unlock);
        board.StartCoroutine(UnlockGloveAfterDelay(board, unlock));
    }

    private static IEnumerator UnlockGloveAfterDelay(Board board, GloveUnlock unlock)
    {
        InGameText.Instance?.ShowText("已打开全部罐子，在45秒后给予手套", 3f, -400f);
        yield return new WaitForSeconds(45f);
        if (board == null || Board.Instance != board || board.droppedAwardOrOver) yield break;
        unlock.Available = true;
        var hud = InGameUI.Instance;
        if (hud == null) yield break;
        var manager = hud.GetComponent<InGameUIMgr>();
        if (manager != null) manager.RefreshToolBarVisibility();
        else if (hud.GloveBank != null) hud.GloveBank.SetActive(true);
    }

    public virtual int EmptyColumns => 0;
    public virtual int GreenCount => 0;
    public virtual int HypnoCount => 0;
    public override LevelType LevelType => LevelType.Challenge;
    public virtual int NumberOfColumns => 5;
    public virtual int NumberOfRows => 5;
    public virtual int ObsidianCount => 0;
    public virtual List<PlantType> Plants => new List<PlantType>();
    public override SceneType SceneType => (SceneType)1;
    public virtual List<ZombieType> Zombies => new List<ZombieType>();

    protected ScaryPotLevel() { }

    public override void OnBoardAwake(Board board)
    {
        base.OnBoardAwake(board);
        if (board == null) return;
        board.theSun = 0;
        board.boardTag.isScaryPot = true;
        board.boardTag.disableInInterlude = true;
        board.cardBank = false;
    }

    internal static bool TryHandleVictory(Board board)
    {
        if (board == null || Board.Instance != board || !board.boardTag.isScaryPot
            || GameAPP.theBoardType != (int)LevelType.Challenge
            || !LevelManager.TryGetLevelData(out var level) || !(level is ScaryPotLevel))
            return false;

        if (!board.over && !board.droppedAwardOrOver && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame
            && board.theCurrentNumOfZombieUncontroled <= 0 && Lawnf.GetScaryPotNum(board) == 0)
            board.droppedAwardOrOver = Lawnf.SetAward(board, Vector2.zero) != null;
        return true;
    }

    public override void OnBoardStart(Board board)
    {
        base.OnBoardStart(board);
        if (board == null) return;
        board.theWave = board.theMaxWave;
        ScaryPotManager.SetPots((ChallengeLevel)GameAPP.theBoardLevel);
    }
}
