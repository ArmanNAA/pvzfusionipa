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

public class JigsawClip : MonoBehaviour
{
    public int theColumn;
    public int theRow;
    public JigsawType jigsawType;
    public SpriteRenderer r;
    public List<Sprite> jigSprites = new List<Sprite>();
    private TextMeshPro description;
    private JigsawManager owner;

    public JigsawClip()
    {
    }

    private void Awake()
    {
        if (r == null) r = GetComponent<SpriteRenderer>();
        description = GetComponentInChildren<TextMeshPro>(true);
        SetDragging(false);
        OnTransformParentChanged();
        RefreshPreview();
    }

    internal void SetDragging(bool dragging)
    {
        string layer = dragging ? "up1" : "up";
        if (r != null) r.sortingLayerName = layer;
        if (description != null) description.sortingLayerID = SortingLayer.NameToID(layer);
    }

    private void Start()
    {
        RefreshPreview();
    }

    private void OnTransformParentChanged()
    {
        var parent = GetComponentInParent<JigsawManager>();
        if (owner == parent) return;
        if (owner != null) owner.Unregister(this);
        owner = parent;
        if (owner != null) owner.Register(this);
    }

    public void RefreshPreview()
    {
        if (r == null) r = GetComponent<SpriteRenderer>();
        if (description == null) description = GetComponentInChildren<TextMeshPro>(true);
        int index = JigsawManager.GetJigIndex(jigsawType);
        if (r != null)
        {
            if (index >= 0 && index < jigSprites.Count && jigSprites[index] != null)
                r.sprite = jigSprites[index];
            r.color = JigsawManager.GetJigColor(jigsawType);
        }
        if (description != null)
            description.text = JigsawManager.GetJigName(jigsawType);
    }

    private void OnDestroy()
    {
        if (owner != null) owner.Unregister(this);
    }
}
