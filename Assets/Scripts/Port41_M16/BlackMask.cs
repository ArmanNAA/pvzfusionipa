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

public class BlackMask : MonoBehaviour
{
    public static BlackMask Instance;
    private SpriteRenderer r;

    public BlackMask()
    {
    }
    public void Active(Action midAction)
    {
        StopAllCoroutines();
        StartCoroutine(ShowAndHide(midAction));
    }
    private void Awake()
    {
        Instance = this;
        r = GetComponent<SpriteRenderer>();
    }
    private IEnumerator ShowAndHide(Action midAction)
    {
        if (r == null) r = GetComponent<SpriteRenderer>();
        if (r == null)
        {
            midAction?.Invoke();
            yield break;
        }
        float alpha = 0f;
        while (alpha < 1f)
        {
            alpha = Mathf.Min(1f, alpha + Time.unscaledDeltaTime * 2f);
            Color c = r.color;
            r.color = new Color(c.r, c.g, c.b, alpha);
            yield return null;
        }
        r.color = Color.black;
        yield return new WaitForSecondsRealtime(0.2f);
        midAction?.Invoke();
        while (alpha > 0f)
        {
            alpha = Mathf.Max(0f, alpha - Time.unscaledDeltaTime * 2f);
            Color c = r.color;
            r.color = new Color(c.r, c.g, c.b, alpha);
            yield return null;
        }
        r.color = Color.clear;
    }
}
