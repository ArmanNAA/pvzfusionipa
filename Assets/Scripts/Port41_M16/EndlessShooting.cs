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

public class EndlessShooting : MonoBehaviour
{
    public static EndlessShooting Instance;
    public List<PlantType> cardOnBank = new List<PlantType>();
    private Board board;

    public EndlessShooting() { }

    private void Awake()
    {
        Instance = this;
        board = GetComponent<Board>();
        var saved = board != null ? SaveInfo.Instance?.GetSurvivalData(GameAPP.theBoardLevel) : null;
        int savedRound = saved?.boardData?.theCurrentSurvivalRound ?? 0;
        if (saved != null && saved.cardOnBank != null && saved.cardOnBank.Count > 0
            && savedRound > 1 && MatchesBoardRound(savedRound))
        {
            cardOnBank = new List<PlantType>(saved.cardOnBank);
        }
        else
        {
            GetCards();
        }
    }

    private bool MatchesBoardRound(int round)
    {
        if (board.theCurrentSurvivalRound == round) return true;
        // Ultimate Endless loads the legacy board after this component awakens.
        return GameAPP.theBoardType == (int)LevelType.Survival
            && GameAPP.theBoardLevel == (int)SurvivalLevel.UltimateEndless
            && SaveMgr.ExistSaves(GameAPP.theBoardLevel)
            && SaveMgr.boardData[2] == round;
    }

    private void LateUpdate()
    {
        ShootingManager.SortProjectiles(board);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void GetCards()
    {
        cardOnBank ??= new List<PlantType>();
        cardOnBank.Clear();
        var preferred = new List<PlantType>();
        var fallback = new List<PlantType>();
        if (GameAPP.plantPrefab != null)
        {
            foreach (int id in GameAPP.plantPrefab.GetRegisteredIds())
            {
                if (id < 0 || id == (int)PlantType.SunFlower || id == (int)PlantType.LilyPad || id == (int)PlantType.Present)
                    continue;
                if (!Enum.IsDefined(typeof(PlantType), id) || GameAPP.plantPrefab[id] == null)
                    continue;
                if (GameAPP.prePlantPrefab != null && GameAPP.prePlantPrefab[id] != null && CardUI.TryGetEvolutionStats(id, out _, out _))
                    preferred.Add((PlantType)id);
                else
                    fallback.Add((PlantType)id);
            }
        }
        var pool = preferred.Count >= 12 ? preferred : preferred.Concat(fallback).Distinct().ToList();
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }
        int take = Mathf.Min(12, pool.Count);
        for (int i = 0; i < take; i++)
            cardOnBank.Add(pool[i]);
        cardOnBank.Add(PlantType.Present);
        cardOnBank.Add(PlantType.LilyPad);
        GameAPP.PlaySound(19);
    }

    public void SetCard(int level)
    {
        GetCards();
    }
}
