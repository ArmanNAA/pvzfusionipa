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

public class PlayerController : MonoBehaviour
{
    public SortingGroup sortingGroup;
    private Rigidbody2D rb;
    private float moveSpeed;

    public PlayerController()
    {
    }
    private void Awake()
    {
        sortingGroup = GetComponent<UnityEngine.Rendering.SortingGroup>();
        rb = GetComponent<Rigidbody2D>();
        if (moveSpeed <= 0f) moveSpeed = 4.5f;
    }
    private void InputUpdate()
    {
        if (rb == null || GameAPP.theGameStatus != 0) return;
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        if (GameAPP.GetKey(KeyCode.A)) h = -1f;
        else if (GameAPP.GetKey(KeyCode.D)) h = 1f;
        if (GameAPP.GetKey(KeyCode.W)) v = 1f;
        else if (GameAPP.GetKey(KeyCode.S)) v = -1f;
        Vector2 dir = new Vector2(h, v);
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        rb.velocity = dir * moveSpeed;
    }
    private void Update()
    {
        InputUpdate();
    }
}
