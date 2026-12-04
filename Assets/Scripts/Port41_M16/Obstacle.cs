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

public class Obstacle : MonoBehaviour
{
    public enum ObstacleType
    {
    FireBall = 0,
    IceBall = 1,
    SilverZombie = 2,
    GoldZombie = 3,
    BigWeapon = 4,
    }

    public ObstacleType obstacleType;
    public int theBallRow;
    protected float flashTime;
    private readonly List<SpriteRenderer> spriteRenderers = new List<SpriteRenderer>();

    public Obstacle()
    {
    }
    protected virtual void AddToList()
    {
        if (Board.Instance != null && gameObject != null)
            gameObject.transform.SetParent(Board.Instance.transform, true);
    }
    protected virtual void Awake()
    {
        GetSpriteRenderers(gameObject);
        AddToList();
    }
    public virtual void Die()
    {
        Destroy(gameObject);
    }
    private void FixedUpdate()
    {
        FlashUpdate();
    }
    private void FlashUpdate()
    {
        if (flashTime <= 0f) return;
        flashTime -= Time.fixedDeltaTime;
        SetBrightness(flashTime > 0f ? 1f + flashTime * 10f : 1f);
    }
    private void GetSpriteRenderers(GameObject obj)
    {
        if (obj == null) return;
        if (obj.TryGetComponent<SpriteRenderer>(out var sr) && !spriteRenderers.Contains(sr))
            spriteRenderers.Add(sr);
        for (int i = 0; i < obj.transform.childCount; i++)
            GetSpriteRenderers(obj.transform.GetChild(i).gameObject);
    }
    private void OnDestroy()
    {
        spriteRenderers.Clear();
    }
    protected void SetBrightness(float b)
    {
        foreach (var sr in spriteRenderers)
            if (sr != null) UnitVisualEffectBridge.GetOrAdd(sr.gameObject).SetBrightness(b);
    }
}
