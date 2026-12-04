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

public class FruitBomb : MonoBehaviour
{
    public GameObject explosionPrefab;
    public Rigidbody2D rb;

    public FruitBomb()
    {
    }
    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
    }
    internal void Explode()
    {
        GameAPP.PlaySound(40);
        if (explosionPrefab != null)
            Instantiate(explosionPrefab, transform.position, Quaternion.identity, transform.parent);
        if (FruitNinjaManager.Instance != null)
            FruitNinjaManager.Instance.LoseScore(50f);
        if (Board.Instance != null)
            new BoardAction(Board.Instance).CreateCherryExplode(transform.position, Lawnf.GetRowFromY(transform.position.y), damage: 10000);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
    private void OnBecameInvisible()
    {
        if (transform.position.y < -6f) Destroy(gameObject);
    }
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null) return;
        if (other.TryGetComponent<FruitBlade>(out var blade))
        {
            if (blade.auto) return;
            Explode();
        }
        else if (other.name == "Finger blade")
            Explode();
    }
}
