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

public class CoinSun : MonoBehaviour
{
    public int theMoveType;
    public int theCoinType;
    public int sunPrice;
    public int realCost;
    public bool save;
    public int followValue = -1;
    public Action<int> action;
    public Transform target;
    private bool isLand;
    private Vector2 velocity;
    private Vector2 startPosition;
    private Coin pickupProxy;
    private Board dropOwner;
    private bool retiring;

    public CoinSun()
    {
    }
    private void Awake()
    {
        SetTarget();
    }
    internal void BindGardenDrop(Board owner, int amount, Action<int> onCollect)
    {
        dropOwner = owner;
        sunPrice = amount;
        realCost = amount;
        action = onCollect;
        target = InGameUIMgr.Instance?.SeedBank?.transform.Find("SunPosition");

        // The board's touch router finds Coin in coinArray. Let the custom drop
        // run movement and credit while the original component handles selection.
        pickupProxy = GetComponent<Coin>();
        if (pickupProxy != null) pickupProxy.enabled = false;
    }

    public void Die()
    {
        if (retiring) return;
        retiring = true;
        if (pickupProxy != null)
            pickupProxy.Die();
        else
            Destroy(gameObject);
    }

    private void OnMouseDown()
    {
        if (pickupProxy != null && M16WorldPointer.TouchCount == 0
            && !EvolutionCardPanel.BlocksLegacyPointer
            && M16WorldPointer.CanBeginOnLawn(M16WorldPointer.MouseId, Input.mousePosition))
            pickupProxy.TryCollect();
    }
    private void MoveToPosition()
    {
        Vector3 dst = target != null ? target.position : new Vector3(-6.2f, 4.0f, transform.position.z);
        transform.position = Vector3.MoveTowards(transform.position, dst, 12f * Time.deltaTime);
        if ((transform.position - dst).sqrMagnitude <= 0.15f)
        {
            int amt = Mathf.Max(5, realCost > 0 ? realCost : sunPrice);
            if (dropOwner == null && action == null && Board.Instance != null) Board.Instance.GetSun(amt);
            Die();
            action?.Invoke(theMoveType == 2 && followValue >= 0 ? followValue : amt);
        }
    }
    private void PositionUpdate()
    {
        if (retiring || GameAPP.theGameStatus != 0 || Time.timeScale <= 0f) return;
        if (dropOwner != null && dropOwner != Board.Instance)
        {
            Die();
            return;
        }
        float dt = Time.deltaTime;
        if (theMoveType == 2 || pickupProxy != null && pickupProxy.theMoveType == 1)
        {
            MoveToPosition();
            return;
        }
        if (!isLand)
        {
            velocity.y -= 12f * dt;
            transform.position += (Vector3)(velocity * dt);
            if (velocity.y < 0f && transform.position.y <= startPosition.y - 0.5f)
            {
                isLand = true;
                SetTarget();
            }
        }
        else if (GameAPP.autoCollect || theMoveType == 1)
        {
            MoveToPosition();
        }
    }
    private void SetCost()
    {
        if (sunPrice <= 0)
            sunPrice = theCoinType == 1 ? 50 : (theCoinType == 2 ? 15 : 25);
        realCost = Lawnf.TravelAdvanced(2) ? Mathf.RoundToInt(sunPrice * 1.5f) : sunPrice;
    }
    private void SetTarget()
    {
        if (target != null) return;
        var go = GameObject.Find("SunText") ?? GameObject.Find("SunBank");
        if (go != null) target = go.transform;
    }
    private void Start()
    {
        startPosition = transform.position;
        velocity = new Vector2(UnityEngine.Random.Range(-1.5f, 1.5f), 2.5f);
        if (dropOwner == null) SetCost();
        SetTarget();
    }
    private void Update()
    {
        PositionUpdate();
    }
}
