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

public static class UIExtend
{
    public static void SetIcon(Image image, PlantType thePlantType, float theSize = 400, float scale = 0.18f)
    {
        if (image == null) return;
        var pv = GameAPP.prePlantPrefab[(int)thePlantType] ?? GameAPP.plantPrefab[(int)thePlantType];
        var sr = pv != null ? pv.GetComponentInChildren<SpriteRenderer>(true) : null;
        SetIcon(image, sr != null ? sr.sprite : null, theSize, scale);
    }
    public static void SetIcon(Image image, Sprite sprite, float theSize = 400, float scale = 0.18f)
    {
        if (image == null) return;
        image.sprite = sprite;
        image.enabled = sprite != null;
        image.preserveAspect = true;
        if (sprite != null && image.rectTransform != null)
        {
            Vector2 sz = sprite.rect.size;
            float maxDim = Mathf.Max(1f, Mathf.Max(sz.x, sz.y));
            float factor = Mathf.Min(theSize / maxDim, 1f) * scale;
            image.rectTransform.sizeDelta = sz * Mathf.Max(0.1f, factor);
        }
    }
}
