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

public class CoinMoney : MonoBehaviour
{
    public int theCoinType;
    public int theMoveType;
    public int moneyPrice;
    private Transform target;
    private float moveSpeed;
    private bool isLand;
    public float horizontalSpeed;
    public float verticalSpeed;
    public float gravity;
    private Vector2 velocity;
    private Vector2 startPosition;

    public CoinMoney()
    {
    }
    public void Die()
    {
        Destroy(gameObject);
    }
    private void MoveToPosition()
    {
        Vector3 dst = target != null ? target.position : new Vector3(-6.5f, -3.5f, transform.position.z);
        transform.position = Vector3.MoveTowards(transform.position, dst, Mathf.Max(6f, moveSpeed) * Time.deltaTime);
        if ((transform.position - dst).sqrMagnitude <= 0.1f)
        {
            var board = Board.Instance;
            if (board == null)
                EvolutionEconomy.AddMoney(moneyPrice);
            else if (board.theMoney >= board.maxMoney && Lawnf.TravelAdvanced(13))
                board.GetSun(moneyPrice / 2, true);
            else
                board.GetMoney(moneyPrice, false);
            Die();
        }
    }
    private void Start()
    {
        startPosition = transform.position;
        if (Mathf.Approximately(gravity, 0f)) gravity = 9.8f;
        if (moveSpeed <= 0f) moveSpeed = 12f;
        velocity = new Vector2(
            Mathf.Approximately(horizontalSpeed, 0f) ? UnityEngine.Random.Range(-1.2f, 1.2f) : horizontalSpeed,
            Mathf.Approximately(verticalSpeed, 0f) ? 3.5f : verticalSpeed
        );
        switch (theCoinType)
        {
            case (int)ItemType.SilverCoin:
            case (int)ItemType.SmallGoldCoin:
                moneyPrice = 100;
                break;
            case (int)ItemType.GoldCoin:
                moneyPrice = 300;
                break;
            case (int)ItemType.DiamondCoin:
                moneyPrice = 1000;
                break;
            case (int)ItemType.SmallSilverCoin:
                moneyPrice = 25;
                break;
            default:
                if (moneyPrice <= 0) moneyPrice = theCoinType == 2 ? 1000 : (theCoinType == 1 ? 100 : 10);
                break;
        }
    }
    private void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        float dt = Time.deltaTime;
        if (!isLand)
        {
            velocity.y -= gravity * dt;
            transform.Translate((Vector3)(velocity * dt), Space.World);
            if (transform.position.y <= startPosition.y - 0.5f && velocity.y < 0f)
                isLand = true;
        }
        else if (GameAPP.autoCollect || theMoveType == 1)
        {
            MoveToPosition();
        }
    }
}
