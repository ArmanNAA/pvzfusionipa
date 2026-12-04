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

public class GardenBoundary : MonoBehaviour
{
    public GardenPlayer player;
    public Vector2 forceDirection;
    private bool playerIn;
    private float timer;

    public GardenBoundary()
    {
    }
    private void FixedUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        timer += Time.fixedDeltaTime;
        if (playerIn && player != null && player.rb != null)
            player.rb.AddForce(forceDirection * (10f + timer * 5f));
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<GardenPlayer>(out var p))
        {
            player = p;
            playerIn = true;
            timer = 0f;
            InGameText.Instance?.ShowText("前面的区域，以后再来探索吧", 3f);
        }
    }
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<GardenPlayer>(out var p) && p == player)
        {
            playerIn = false;
            timer = 0f;
        }
    }
}
