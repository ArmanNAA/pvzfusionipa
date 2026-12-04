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

public class UILine : MonoBehaviour
{
    private Image image;
    public Vector2 startPosition;
    public Vector2 endPosition;
    public float width;

    public UILine()
    {
    }
    private void Awake()
    {
        image = GetComponent<Image>();
    }
    public void SetColor(Color color)
    {
        if (image == null) image = GetComponent<Image>();
        if (image != null) image.color = color;
    }
                    public void UpdatePosition()
    {
        var rt = transform as RectTransform;
        if (rt == null) return;
        Vector2 delta = endPosition - startPosition;
        rt.anchoredPosition = (startPosition + endPosition) * 0.5f;
        rt.sizeDelta = new Vector2(delta.magnitude, Mathf.Max(2f, width));
        rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        rt.localScale = Vector3.one;
    }
    public void UpdateRectPosition()
    {
        var rt = transform as RectTransform;
        if (rt == null) return;
        Vector2 delta = endPosition - startPosition;
        rt.anchoredPosition = (startPosition + endPosition) * 0.5f;
        rt.sizeDelta = new Vector2(delta.magnitude, Mathf.Max(2f, width));
        rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }
}
