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
using UI;

public class SpriteSlider : MonoBehaviour
{
    [Range(0, 1)]
    public float value;
    public Vector2 startPosition;
    public Vector2 originalSize;
    public SpriteRenderer spriteRenderer;

    public SpriteSlider()
    {
    }
    private void OnDrawGizmos()
    {
        UpdateSliderVisual();
    }
    private void Update()
    {
        UpdateSliderVisual();
    }

    private void UpdateSliderVisual()
    {
        if (spriteRenderer == null) return;
        float v = Mathf.Clamp01(value);
        spriteRenderer.size = new Vector2(originalSize.x * v, originalSize.y);
        transform.localPosition = new Vector3(startPosition.x - originalSize.x * (1f - v) * 0.5f, startPosition.y, transform.localPosition.z);
    }
}

