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

public class WaterSpray : MonoBehaviour
{
    private static GameObject _prefab;
    public float liveTimer;
    private GameObject water;
    private Zombie zombie;
    private float coolTimer;
    public bool active;

    private static GameObject Prefab => _prefab != null ? _prefab : (_prefab = Resources.Load<GameObject>("zombies/WaterSpray"));

    public WaterSpray()
    {
    }
    public void Active()
    {
        active = true;
        if (liveTimer <= 0f) liveTimer = 3f;
    }
    private void Awake()
    {
        zombie = GetComponentInParent<Zombie>();
        if (zombie == null) zombie = GetComponent<Zombie>();
        if (zombie == null) { Destroy(this); return; }
        if (Prefab != null)
        {
            water = Instantiate(Prefab, zombie.transform.position, Quaternion.identity, zombie.transform);
            if (water.TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var sg))
                sg.sortingOrder += 5;
        }
        coolTimer = 0.7f;
    }
    private void OnDestroy()
    {
        if (water != null) Destroy(water);
    }
    private void Update()
    {
        if (zombie == null || zombie.theStatus == 1) { Destroy(this); return; }
        if (coolTimer > 0f) coolTimer -= Time.deltaTime;
        if (active)
        {
            liveTimer -= Time.deltaTime;
            if (liveTimer <= 0f) Destroy(this);
        }
    }
}
