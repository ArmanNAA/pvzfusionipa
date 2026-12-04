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

public class NumberPopManager
{
    public enum MoveType
    {
    Default = 0,
    }

    public class NumberPop
    {
    public Transform transform;
    public GameObject gameObject;
    public TextMeshPro tmp;
    
    public NumberPop() { }
    
    }

    private static NumberPopManager _instance;
    private readonly ObjectPool<NumberPop> pool;

    public static NumberPopManager Instance => _instance ?? (_instance = new NumberPopManager());

    public NumberPopManager()
    {
        pool = new ObjectPool<NumberPop>(CreatePop, GetBullet, ReleaseBullet, DestoryBullet, false, 16, 128);
    }
    private NumberPop CreatePop()
    {
        var pop = new NumberPop();
        CreateVisual(pop);
        return pop;
    }
    private static void CreateVisual(NumberPop pop)
    {
        var go = new GameObject("NumberPop");
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 4f;
        tmp.sortingOrder = 50;
        pop.gameObject = go;
        pop.transform = go.transform;
        pop.tmp = tmp;
    }
    private async void DefaultUpdate(NumberPop pop)
    {
        float elapsed = 0f;
        while (elapsed < 0.7f && pop.gameObject != null && pop.gameObject.activeInHierarchy)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            pop.transform.position += Vector3.up * (1.2f * dt);
            if (pop.tmp != null)
            {
                var c = pop.tmp.color;
                c.a = Mathf.Clamp01(1f - elapsed / 0.7f);
                pop.tmp.color = c;
            }
            await Cysharp.Threading.Tasks.UniTask.Yield();
        }
        pool.Release(pop);
    }
    private void DestoryBullet(NumberPop pop)
    {
        if (pop?.gameObject != null) UnityEngine.Object.Destroy(pop.gameObject);
    }
    private void GetBullet(NumberPop pop)
    {
        if (pop.gameObject == null) CreateVisual(pop);
        pop.gameObject.SetActive(true);
    }
    private void ReleaseBullet(NumberPop pop)
    {
        if (pop?.gameObject != null) pop.gameObject.SetActive(false);
    }
    public void SetPopUp(Board board, Vector2 position, string text, Color color, MoveType moveType = 0)
    {
        var pop = pool.Get();
        pop.transform.SetParent(board != null ? board.transform : null, true);
        pop.transform.position = new Vector3(position.x + UnityEngine.Random.Range(-0.2f, 0.2f), position.y + UnityEngine.Random.Range(0f, 0.25f), -0.1f);
        if (pop.tmp != null) { pop.tmp.text = text ?? string.Empty; pop.tmp.color = color; }
        DefaultUpdate(pop);
    }
}
