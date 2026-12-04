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

public class RoofEntity : MonoBehaviour
{
    public int entityRow;
    public EntityType entityType;
    private Plant plant;
    private Zombie zombie;
    private Mower mower;
    private GridItem gridItem;
    private GameObject land;

    public RoofEntity()
    {
    }
    private void Awake()
    {
        plant = GetComponent<Plant>();
        zombie = GetComponent<Zombie>();
        mower = GetComponent<Mower>();
        gridItem = GetComponent<GridItem>();
        var tr = transform.Find("Shadow");
        if (tr != null) land = tr.gameObject;
    }
    private void Update()
    {
        if (Mouse.Instance == null) return;
        int row = plant != null ? plant.thePlantRow : (zombie != null ? zombie.theZombieRow : entityRow);
        float ly = Mouse.Instance.GetLandY(transform.position.x, row);
        Vector3 p = transform.position;
        if (Mathf.Abs(p.y - ly) > 0.001f && plant != null)
            transform.position = new Vector3(p.x, ly, p.z);
    }
}
