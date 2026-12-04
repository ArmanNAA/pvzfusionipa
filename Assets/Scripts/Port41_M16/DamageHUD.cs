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

public class DamageHUD : MonoBehaviour
{
    public Bullet follow;
    public TextMeshProUGUI text;

    public DamageHUD()
    {
    }
    private void Awake()
    {
        if (text == null) text = GetComponentInChildren<TextMeshProUGUI>(true);
    }
                    private void PositionUpdate()
    {
        if (follow == null) return;
        Vector3 p = follow.transform.position;
        transform.position = new Vector3(p.x, p.y + 0.45f, p.z);
        Vector3 lp = transform.localPosition;
        transform.localPosition = new Vector3(lp.x, lp.y, -0.5f);
    }
                    private void Update()
    {
        if (follow == null || !follow.gameObject.activeSelf)
        {
            if (text != null) text.enabled = false;
            return;
        }
        if (text != null)
        {
            text.enabled = true;
            text.text = follow.theBulletDamage.ToString();
        }
        PositionUpdate();
    }
}
