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

public class LunarLine : MonoBehaviour
{
    public LineRenderer lineRenderer;
    public Plant plant;
    public Lunar lunar;
    public bool attack;

    public LunarLine()
    {
    }
    private void AttackUpdate()
    {
        if (lineRenderer != null && transform.childCount > 0)
        {
            if (lineRenderer.positionCount >= 2)
                transform.GetChild(0).position = (lineRenderer.GetPosition(0) + lineRenderer.GetPosition(1)) * 0.5f;
        }
    }
    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
    }
    private void NormalUpdate()
    {
        if (plant == null || lunar == null || plant.thePlantHealth <= 0)
        {
            Destroy(gameObject);
            return;
        }
        if (lineRenderer != null)
        {
            lineRenderer.SetPosition(0, lunar.transform.position);
            lineRenderer.SetPosition(1, plant.transform.position);
        }
    }
    private void Start()
    {
        if (lineRenderer != null && plant != null && lunar != null)
        {
            lineRenderer.positionCount = 2;
            lineRenderer.SetPosition(0, lunar.transform.position);
            lineRenderer.SetPosition(1, plant.transform.position);
        }
    }
                    private void Update()
    {
        if (plant == null || lunar == null || plant.thePlantHealth <= 0)
        {
            Destroy(gameObject);
            return;
        }
        NormalUpdate();
        if (attack) AttackUpdate();
    }
}
