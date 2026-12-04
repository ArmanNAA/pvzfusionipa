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

public class CannonExplodeSplat : MonoBehaviour
{
    public int row;
    public int damage;
    public PlantType fromType;
    public Rigidbody2D rb;
    public Board board;

    public CannonExplodeSplat()
    {
    }
    private void Awake()
    {
        if (board == null) board = Board.Instance;
        rb = GetComponent<Rigidbody2D>();
    }
    private void FixedUpdate()
    {
        if (rb != null && rb.velocity.sqrMagnitude > 0.001f)
            rb.rotation = Mathf.Atan2(rb.velocity.y, rb.velocity.x) * Mathf.Rad2Deg;
    }
    private void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        float landY = Mouse.Instance != null ? Mouse.Instance.GetLandY(transform.position.x, row) : -4f;
        if ((rb == null || rb.velocity.y <= 0f) && transform.position.y <= landY + 0.5f)
        {
            if (board != null)
                board.boardAction.CreateCherryExplode(transform.position, row, damage: Mathf.Max(300, damage), fromType: (int)fromType);
            Destroy(gameObject);
        }
    }
}
