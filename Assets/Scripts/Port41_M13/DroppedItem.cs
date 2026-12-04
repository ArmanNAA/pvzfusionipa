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
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using RouteConfig = PlantEvolution.PlantEvolutionConfigLoader.RouteConfig;
using StageConfig = PlantEvolution.PlantEvolutionConfigLoader.StageConfig;
using NumberField = GameLevel.EventNodes.EventDataEditorWindow.NumberField;
using AlmanacDataLoader = AlmanacData.AlmanacDataLoader;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using Core.RightMenu;
using RhythmGame;
using RhythmGameEditor;
using ZenGarden;
using OpenBLive.Runtime;
using AutoChess;
using UI;
using ButtonState = MainMenu.ButtonState;
using Product = HoverGardenPanel.Product;
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class DroppedItem : MonoBehaviour, IPointerDownHandler, IEventSystemHandler
{
    private float minTargetScale;
    private float minSmallDist;
    private float minDieDist;
    private float moveSpeed;
    private Transform moveTarget;
    private bool movingToTarget;
    private Rigidbody2D rb;
    public bool land;
    public float landY;
    public Action<DroppedItem> onLand;
    public Action<DroppedItem> onUpdate;
    public Action<DroppedItem> onDeath;
    public Action<DroppedItem> onClick;

    public int Priority => 0;

    public DroppedItem()
    {
    }
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }
    public void Die()
    {
        onDeath?.Invoke(this);
        Destroy(gameObject);
    }
    private void FixedUpdate()
    {
        if (movingToTarget && moveTarget != null)
        {
            Vector3 dir = moveTarget.position - transform.position;
            float dist = dir.magnitude;
            if (dist <= minDieDist) { Die(); return; }
            transform.position += dir.normalized * (moveSpeed * Time.fixedDeltaTime);
            if (minSmallDist > 0f && dist < minSmallDist)
            {
                float s = Mathf.Lerp(minTargetScale, 1f, dist / minSmallDist);
                transform.localScale = new Vector3(s, s, 1f);
            }
            return;
        }
        if (!land && rb == null && transform.position.y > landY)
        {
            transform.position += Vector3.down * (3.5f * Time.fixedDeltaTime);
        }
        if (!land && transform.position.y <= landY)
        {
            land = true;
            if (rb != null) rb.simulated = false;
            onLand?.Invoke(this);
        }
    }
    public void MoveAndDie(Transform target, float speed, float minDistanceToDie = 0.1f, float minDistanceToSmall = 3, float minScale = 0.05f, float distanceToMove = 1)
    {
        moveTarget = target;
        moveSpeed = Mathf.Max(0.5f, speed);
        minDieDist = Mathf.Max(0.05f, minDistanceToDie);
        minSmallDist = minDistanceToSmall;
        minTargetScale = minScale;
        movingToTarget = target != null;
    }
    public virtual void OnPointerDown(PointerEventData eventData)
    {
        onClick?.Invoke(this);
    }
    private void Start()
    {
        if (landY == 0f) landY = transform.position.y - 0.6f;
    }
    private void Update()
    {
        onUpdate?.Invoke(this);
    }
}
