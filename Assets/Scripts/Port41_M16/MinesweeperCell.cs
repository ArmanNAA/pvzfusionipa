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

public class MinesweeperCell : MonoBehaviour, ITouchSkillTarget
{
    private int row;
    private int col;
    private bool isMine;
    private int surroundingMines;
    private bool isRevealed;
    private ScaryPot scaryPot;
    private SpriteRenderer r;
    private bool isFlagged;
    private Color coveredColor;
    private TextMeshPro marker;

    public bool IsMine => isMine;
    public bool IsRevealed => isRevealed;
    public bool IsFlagged => isFlagged;
    public int SurroundingMines => surroundingMines;
    internal int Row => row;
    internal int Col => col;

    public MinesweeperCell()
    {
    }
    public void Initialize(int row, int col, bool isMine, int surroundingMines)
    {
        this.row = row;
        this.col = col;
        this.isMine = isMine;
        this.surroundingMines = surroundingMines;
        this.isRevealed = false;
        this.isFlagged = false;
        scaryPot = GetComponent<ScaryPot>();
        r = scaryPot != null && scaryPot.back != null ? scaryPot.back : GetComponent<SpriteRenderer>();
        if (TryGetComponent<SortingGroup>(out var potSorting)) potSorting.sortingLayerName = "up";
        if (r != null) coveredColor = r.color;
        RefreshAppearance();
    }
    public void ManualReveal()
    {
        if (isRevealed || isFlagged) return;
        var manager = scaryPot != null && scaryPot.board != null
            ? scaryPot.board.GetComponent<MinesweeperManager>()
            : MinesweeperManager.Instance;
        if (manager != null)
        {
            if (manager.IsFlagged(this)) return;
            manager.PrepareFirstReveal(row, col);
        }
        isRevealed = true;
        RefreshAppearance();
        if (!isMine) OnSafeHit();
        else if (manager == null) OnMineHit();
        manager?.OnCellRevealed(row, col, isMine);
        if (!isMine && surroundingMines == 0 && manager != null)
            RevealSurroundingCellsNow(manager);
    }

    void ITouchSkillTarget.OnTouchTap(Vector2 worldPos)
    {
        if (TryGetTouchManager(worldPos, out var manager)) manager.TapCell(this);
    }

    bool ITouchSkillTarget.OnTouchLongPress(Vector2 worldPos) =>
        !isRevealed && TryGetTouchManager(worldPos, out _);

    void ITouchSkillTarget.OnTouchAimDrag(Vector2 worldPos) { }

    void ITouchSkillTarget.OnTouchAimRelease(Vector2 worldPos)
    {
        if (!isRevealed && TryGetTouchManager(worldPos, out _)) ToggleFlag();
    }

    void ITouchSkillTarget.OnTouchAimCancel() { }

    private bool TryGetTouchManager(Vector2 worldPos, out MinesweeperManager manager)
    {
        manager = null;
        var ownerBoard = scaryPot != null ? scaryPot.board : null;
        if (ownerBoard == null || ownerBoard != Board.Instance || ownerBoard.over
            || ownerBoard.droppedAwardOrOver || !M16WorldPointer.CanPlay || TouchSkillRouter.ModalOpen)
            return false;
        manager = ownerBoard.GetComponent<MinesweeperManager>();
        if (manager == null || !manager.isActiveAndEnabled || manager.GetCell(row, col) != this)
            return false;
        foreach (var hitbox in GetComponentsInChildren<Collider2D>())
            if (hitbox.enabled && hitbox.OverlapPoint(worldPos)) return true;
        return false;
    }

    internal void ForceRevealMine()
    {
        if (isRevealed) return;
        isRevealed = true;
        RefreshAppearance();
    }

    internal void SetMineData(bool mine, int nearby)
    {
        isMine = mine;
        surroundingMines = nearby;
        if (isRevealed) RefreshAppearance();
    }

    internal void ToggleFlag()
    {
        if (isRevealed) return;
        isFlagged = !isFlagged;
        RefreshAppearance();
    }

    private void RefreshAppearance()
    {
        if (r != null)
            r.color = isRevealed ? new Color(0.54f, 0.57f, 0.56f, coveredColor.a)
                : isFlagged ? new Color(0.94f, 0.35f, 0.16f, coveredColor.a) : coveredColor;
        if (!isRevealed && !isFlagged)
        {
            if (marker != null) marker.gameObject.SetActive(false);
            return;
        }
        if (marker == null)
        {
            var text = new GameObject("Cell state", typeof(RectTransform));
            text.transform.SetParent(transform, false);
            text.transform.localPosition = new Vector3(0f, 0.48f, -0.08f);
            marker = text.AddComponent<TextMeshPro>();
            marker.fontSize = 5f;
            marker.alignment = TextAlignmentOptions.Center;
            marker.sortingOrder = 21;
        }
        marker.gameObject.SetActive(true);
        marker.text = isRevealed && !isMine
            ? surroundingMines.ToString(System.Globalization.CultureInfo.InvariantCulture) : "!";
    }
    private void OnMineHit()
    {
        GameAPP.PlaySound(40);
        if (Board.Instance != null && !Board.Instance.droppedAwardOrOver)
        {
            Board.Instance.droppedAwardOrOver = true;
            UIMgr.EnterLoseMenu("你踩到了地雷！");
        }
    }
    public void OnPotDestroyed()
    {
        ManualReveal();
    }
    private void RevealSurroundingCellsNow(MinesweeperManager manager)
    {
        var q = new Queue<(int r, int c)>();
        var visited = new HashSet<(int, int)> { (row, col) };
        q.Enqueue((row, col));
        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            for (int dr = -1; dr <= 1; dr++)
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    if (dr == 0 && dc == 0) continue;
                    int nr = cur.r + dr, nc = cur.c + dc;
                    if (!visited.Add((nr, nc))) continue;
                    var nb = manager.GetCell(nr, nc);
                    if (nb == null || nb.IsRevealed || nb.IsMine || manager.IsFlagged(nb)) continue;
                    nb.isRevealed = true;
                    nb.RefreshAppearance();
                    nb.OnSafeHit();
                    manager.OnCellRevealed(nr, nc, false);
                    if (nb.SurroundingMines == 0) q.Enqueue((nr, nc));
                }
            }
        }
    }
    private void Update()
    {
        if (GameAPP.theGameStatus != 0 || scaryPot == null) return;
        if (!isRevealed && r != null)
        {
            bool plantedNear = Lawnf.Get1x1Plants(col, row).Count > 0;
            r.color = isFlagged ? new Color(0.94f, 0.35f, 0.16f, coveredColor.a)
                : (plantedNear ? new Color(coveredColor.r * 0.61f, coveredColor.g * 0.61f, coveredColor.b * 0.61f, coveredColor.a) : coveredColor);
        }
    }

    private void OnSafeHit()
    {
        scaryPot?.RevealMinesweeperClue();
    }
}
