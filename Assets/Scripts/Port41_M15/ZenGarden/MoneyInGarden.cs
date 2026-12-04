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

namespace ZenGarden
{
    public class MoneyInGarden : MonoBehaviour
    {
        private const float FlightTime = 1f;
        private const float MoveSpeed = 4f;
        private const float MaxLifetime = 15f;

        public ItemType theCoinType;
        public int treasureCost;
        private float timer;
        private float horizontalSpeed;
        private float verticalSpeed;
        private float startY;
        private GardenUI garden;
        private Garden treasureGarden;

        public MoneyInGarden()
        {
        }

        private void Awake()
        {
            horizontalSpeed = UnityEngine.Random.Range(-2f, 3f);
            verticalSpeed = UnityEngine.Random.Range(1.5f, 3f);
            if (TryGetComponent<Coin>(out var boardCoin))
                boardCoin.enabled = false;
        }

        private void Start()
        {
            startY = transform.position.y;
            garden = GetComponentInParent<GardenUI>();
            treasureGarden = GetComponentInParent<Garden>();
            GameAPP.PlaySound(1);
        }

        private void Update()
        {
            if (garden == null && treasureGarden == null && GameAPP.theGameStatus != 0) return;

            float delta = Time.deltaTime;
            timer += delta;
            if (timer < FlightTime)
            {
                verticalSpeed -= 9.8f * delta;
                transform.Translate(new Vector3(horizontalSpeed, verticalSpeed, 0f) * delta);
                if (transform.position.y < startY - 0.5f && verticalSpeed < 0f) verticalSpeed = 0f;
                return;
            }

            Transform target = garden != null ? garden.coinTarget : null;
            if (treasureGarden != null && GardenMoney.Instance != null)
                target = GardenMoney.Instance.pos;
            Vector3 position = transform.position;
            Vector3 destination = target != null ? target.position : new Vector3(-6.5f, -3.5f, position.z);
            destination.z = position.z;

            if ((position - destination).sqrMagnitude <= 0.15f * 0.15f || timer >= MaxLifetime)
            {
                if (treasureGarden != null)
                    CollectTreasureCoin(theCoinType);
                else
                    EvolutionEconomy.AddMoney(treasureCost > 0 ? treasureCost : DefaultWalletValue(theCoinType));
                Destroy(gameObject);
                return;
            }

            float step = Mathf.Clamp01(delta * MoveSpeed);
            transform.position = Vector3.Lerp(position, destination, step);
            if ((position - destination).sqrMagnitude < 1f)
                transform.localScale = Vector3.Lerp(transform.localScale, Vector3.zero, step);
        }

        internal static void CollectTreasureCoin(ItemType type)
        {
            int amount = type == ItemType.DiamondCoin ? 100 : type == ItemType.GoldCoin ? 50 : 10;
            TreasureData.treasureMoney = (int)Math.Min(int.MaxValue, (long)TreasureData.treasureMoney + amount);
            TreasureData.SaveLocalProgress();
        }

        private static int DefaultWalletValue(ItemType type)
            => type == ItemType.DiamondCoin ? 1000 : type == ItemType.GoldCoin ? 100 : 10;
    }
}
