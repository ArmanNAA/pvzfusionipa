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

public class Chess : MonoBehaviour
{
    public ChessManager chessManager;
    public ChessType chessType;
    public Plant plant;

    public int Column => plant != null ? plant.thePlantColumn : Lawnf.GetColumnFromX(transform.position.x);
    public int Row => plant != null ? plant.thePlantRow : Lawnf.GetRowFromY(transform.position.y);

    public Chess()
    {
    }
    public void CopyChessData(Chess chess)
    {
        if (chess == null) return;
        chessType = chess.chessType;
        chessManager = chess.chessManager;
    }
    public bool TryMove(int theColumn, int theRow)
    {
        if (chessManager == null || plant == null || plant.thePlantHealth <= 0
            || !chessManager.playerRound || chessManager.restMoveTimes <= 0 || !M16WorldPointer.CanPlay)
            return false;
        var board = chessManager.board;
        var layout = board != null ? board.SceneLayout : null;
        if (board != Board.Instance || plant.board != board || board.over || board.droppedAwardOrOver
            || layout == null || !layout.ContainsCell(theColumn, theRow)) return false;
        bool valid = chessType switch
        {
            ChessType.兵 => chessManager.Rule_兵(this, theColumn, theRow),
            ChessType.車 => chessManager.Rule_车(this, theColumn, theRow),
            ChessType.馬 => chessManager.Rule_马(this, theColumn, theRow),
            ChessType.炮 => chessManager.Rule_炮(this, theColumn, theRow),
            ChessType.相 => chessManager.Rule_象(this, theColumn, theRow),
            ChessType.士 => chessManager.Rule_士(this, theColumn, theRow),
            ChessType.将 => chessManager.Rule_将(this, theColumn, theRow),
            _ => true
        };
        if (!valid) return false;
        if (Lawnf.Get1x1Plants(theColumn, theRow).Count != 0) return false;

        int oldColumn = Column;
        Vector2 offset = layout.CellToWorld(theColumn, theRow) - layout.CellToWorld(oldColumn, Row);
        plant.thePlantColumn = theColumn;
        plant.thePlantRow = theRow;
        transform.position += (Vector3)offset;
        plant.startPos += (Vector3)offset;
        int orderOffset = (oldColumn - theColumn) * Mathf.Min(3000, 27000 / Mathf.Max(1, layout.Columns - 1));
        plant.baseLayer += orderOffset;
        string layerName = $"plant{board.VisualRow(theRow)}";
        UnitVisualEffectBridge.GetOrAdd(gameObject).SetSortingLayerAndOrder(layerName, orderOffset);
        foreach (var renderer in GetComponentsInChildren<ParticleSystemRenderer>(true))
        {
            renderer.sortingLayerName = layerName;
            renderer.sortingOrder += orderOffset;
        }
        board.EnsureGridSystem();
        chessManager.MoveNext();
        return true;
    }
}
