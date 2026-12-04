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

public class FruitBlade : MonoBehaviour
{
    private const int MaxPointers = 10;

    private sealed class Stroke
    {
        public Transform Transform;
        public Collider2D Collider;
        public TrailRenderer Trail;
        public int? Pointer;
        public Vector2 PreviousPosition;
    }

    private Camera mainCamera;
    private Collider2D bladeCollider;
    private TrailRenderer trail;
    private FruitNinjaManager manager;
    public float minSliceVelocity;
    public bool auto;
    private readonly List<Stroke> strokes = new List<Stroke>(MaxPointers);
    private readonly RaycastHit2D[] sliceHits = new RaycastHit2D[24];
    private readonly ContactFilter2D sliceFilter = new ContactFilter2D { useTriggers = true };
    private Rect playBounds = new Rect(-8f, -4.5f, 16f, 9f);
    private float autoSpeed = 20f;
    private Vector2 autoDirection;
    private float autoMinX = -6f, autoMaxX = 8f, autoMinY = -4f, autoMaxY = 4f;
    private bool autoInitialized;
    private bool persistentCut;
    private Vector2? lastCutPosition;
    private Button persistentButton;
    private TMP_Text persistentLabel;

    public FruitBlade()
    {
    }

    public int ActiveStrokeCount
    {
        get
        {
            int count = 0;
            foreach (var stroke in strokes)
                if (stroke.Pointer.HasValue) ++count;
            return count;
        }
    }

    private bool CanSlice => M16WorldPointer.CanPlay && (manager == null || !manager.isGameOver);

    private void Awake()
    {
        mainCamera = Camera.main;
        bladeCollider = GetComponent<Collider2D>();
        trail = GetComponent<TrailRenderer>();
        FruitNinjaManager.ApplyForegroundSorting(gameObject, 60);
        manager = GetComponentInParent<FruitNinjaManager>();
        if (minSliceVelocity <= 0.01f) minSliceVelocity = 3f;
        var primary = new Stroke { Transform = transform, Collider = bladeCollider, Trail = trail };
        strokes.Add(primary);
        ClearStroke(primary);
    }

    internal void SetPlayBounds(Rect bounds)
    {
        if (bounds.width > 0f && bounds.height > 0f) playBounds = bounds;
    }

    public bool BeginStroke(int pointer, Vector2 world)
    {
        if (auto || !CanSlice || FindStroke(pointer) != null) return false;
        Stroke stroke = null;
        foreach (var candidate in strokes)
        {
            if (candidate.Pointer.HasValue) continue;
            stroke = candidate;
            break;
        }

        if (stroke == null)
        {
            if (strokes.Count == MaxPointers || !(bladeCollider is BoxCollider2D) || trail == null)
                return false;
            stroke = AddStrokeVisual();
        }

        if (ActiveStrokeCount == 0 && manager != null && !lastCutPosition.HasValue)
        {
            manager.combo = true;
            manager.comboCount = 0;
        }
        bool continueCut = persistentCut && ActiveStrokeCount == 0 && lastCutPosition.HasValue;
        stroke.Pointer = pointer;
        stroke.PreviousPosition = continueCut ? lastCutPosition.Value : Clamp(world);
        SetPosition(stroke, stroke.PreviousPosition);
        if (stroke.Trail != null)
        {
            if (!continueCut) stroke.Trail.Clear();
            stroke.Trail.emitting = true;
        }
        if (continueCut) MoveStroke(pointer, world, Time.unscaledDeltaTime);
        return true;
    }

    public bool MoveStroke(int pointer, Vector2 world, float deltaSeconds)
    {
        var stroke = FindStroke(pointer);
        if (stroke == null || !CanSlice) return false;
        Vector2 position = Clamp(world);
        Vector2 delta = position - stroke.PreviousPosition;
        bool slicing = delta.sqrMagnitude > 0.0000001f &&
            delta.sqrMagnitude >= Mathf.Pow(minSliceVelocity * Mathf.Max(deltaSeconds, 0.0001f), 2);
        SetPosition(stroke, position);
        if (stroke.Collider != null) stroke.Collider.enabled = slicing;
        if (slicing)
        {
            // Consecutive touch samples can jump across a whole fruit on Retina.
            SliceAlongSegment(stroke.PreviousPosition, position);
        }
        stroke.PreviousPosition = position;
        return slicing;
    }

    public void EndStroke(int pointer)
    {
        var stroke = FindStroke(pointer);
        if (stroke == null) return;
        if (persistentCut && ActiveStrokeCount == 1)
        {
            lastCutPosition = stroke.PreviousPosition;
            stroke.Pointer = null;
            if (stroke.Collider != null) stroke.Collider.enabled = false;
            return;
        }
        ClearStroke(stroke);
        if (!auto && ActiveStrokeCount == 0 && manager != null) manager.combo = false;
    }

    public bool TryGetStroke(int pointer, out Vector2 position, out bool slicing)
    {
        var stroke = FindStroke(pointer);
        position = stroke?.PreviousPosition ?? Vector2.zero;
        slicing = stroke?.Collider != null && stroke.Collider.enabled;
        return stroke != null;
    }

    public void CancelStrokes()
    {
        bool wasSwiping = !auto && (ActiveStrokeCount > 0 || lastCutPosition.HasValue);
        lastCutPosition = null;
        foreach (var stroke in strokes) ClearStroke(stroke);
        if (wasSwiping && manager != null) manager.combo = false;
    }

    private Stroke FindStroke(int pointer)
    {
        foreach (var stroke in strokes)
            if (stroke.Pointer == pointer) return stroke;
        return null;
    }

    private Stroke AddStrokeVisual()
    {
        var source = (BoxCollider2D)bladeCollider;
        var visual = new GameObject("Finger blade", typeof(BoxCollider2D), typeof(TrailRenderer));
        visual.layer = gameObject.layer;
        visual.tag = gameObject.tag;
        visual.transform.SetParent(transform.parent, false);
        visual.transform.localScale = transform.localScale;
        var contact = visual.GetComponent<BoxCollider2D>();
        contact.size = source.size;
        contact.offset = source.offset;
        contact.edgeRadius = source.edgeRadius;
        contact.isTrigger = source.isTrigger;
        contact.enabled = false;

        var strokeTrail = visual.GetComponent<TrailRenderer>();
        strokeTrail.sharedMaterials = trail.sharedMaterials;
        strokeTrail.time = trail.time;
        strokeTrail.widthMultiplier = trail.widthMultiplier;
        strokeTrail.widthCurve = trail.widthCurve;
        strokeTrail.colorGradient = trail.colorGradient;
        strokeTrail.minVertexDistance = trail.minVertexDistance;
        strokeTrail.numCornerVertices = trail.numCornerVertices;
        strokeTrail.numCapVertices = trail.numCapVertices;
        strokeTrail.sortingLayerName = "up1";
        strokeTrail.sortingOrder = 60;
        strokeTrail.emitting = false;

        var stroke = new Stroke { Transform = visual.transform, Collider = contact, Trail = strokeTrail };
        strokes.Add(stroke);
        return stroke;
    }

    private Vector2 Clamp(Vector2 world) =>
        new Vector2(Mathf.Clamp(world.x, playBounds.xMin, playBounds.xMax),
            Mathf.Clamp(world.y, playBounds.yMin, playBounds.yMax));

    private void SetPosition(Stroke stroke, Vector2 position) =>
        stroke.Transform.position = new Vector3(position.x, position.y, transform.position.z);

    private static void ClearStroke(Stroke stroke)
    {
        stroke.Pointer = null;
        if (stroke.Collider != null) stroke.Collider.enabled = false;
        if (stroke.Trail != null)
        {
            stroke.Trail.emitting = false;
            stroke.Trail.Clear();
        }
    }

    private void BindPersistentButton()
    {
        if (persistentButton != null || GameAPP.theBoardType != (int)LevelType.Challenge ||
            (GameAPP.theBoardLevel != (int)ChallengeLevel.FruitNinjia && GameAPP.theBoardLevel != (int)ChallengeLevel.FruitNinjia2))
            return;
        var hud = InGameUI.Instance;
        if (hud == null) return;
        persistentButton = EvolutionCardPanel.CreateToggle(hud.transform, "连续切割：关",
            new Vector2(-24f, -100f), TogglePersistentCut);
        UISafeAreaAdapter.EnsureTouchTarget(persistentButton.targetGraphic);
        persistentLabel = persistentButton.GetComponentInChildren<TMP_Text>(true);
    }

    private void TogglePersistentCut()
    {
        if (!CanSlice || TouchSkillRouter.ModalOpen) return;
        persistentCut = !persistentCut;
        if (!persistentCut) CancelStrokes();
        if (persistentLabel != null) persistentLabel.text = persistentCut ? "连续切割：开" : "连续切割：关";
    }

    private void Update()
    {
        if (auto)
        {
            UpdateAutoBlade();
            return;
        }
        BindPersistentButton();
        if (!CanSlice || TouchSkillRouter.ModalOpen) { CancelStrokes(); return; }
        if (M16WorldPointer.TouchCount == 0 && Input.GetMouseButtonDown(1))
            TogglePersistentCut();
        if (mainCamera == null) mainCamera = Camera.main;
        foreach (var stroke in strokes)
        {
            if (!stroke.Pointer.HasValue) continue;
            int pointer = stroke.Pointer.Value;
            if (!M16WorldPointer.TryRead(pointer, out var screen, out var phase)
                || phase == TouchPhase.Canceled
                || !M16WorldPointer.TryToWorld(mainCamera, screen, transform.position.z, out var world))
            {
                if (persistentCut && pointer == M16WorldPointer.MouseId && phase != TouchPhase.Canceled
                    && M16WorldPointer.CanBegin(pointer, screen)
                    && M16WorldPointer.TryToWorld(mainCamera, screen, transform.position.z, out var hover))
                {
                    MoveStroke(pointer, hover, Time.unscaledDeltaTime);
                    continue;
                }
                ClearStroke(stroke);
                lastCutPosition = null;
                if (ActiveStrokeCount == 0 && manager != null) manager.combo = false;
                continue;
            }
            if (phase == TouchPhase.Ended)
            {
                if (pointer >= 0 && M16WorldPointer.CanBegin(pointer, screen))
                    MoveStroke(pointer, world, Time.unscaledDeltaTime);
                EndStroke(pointer);
                continue;
            }
            MoveStroke(pointer, world, Time.unscaledDeltaTime);
        }

        for (int index = 0; index < M16WorldPointer.TouchCount; index++)
        {
            UnityEngine.Touch touch = M16WorldPointer.GetTouch(index);
            if (touch.phase == TouchPhase.Began) BeginScreenStroke(touch.fingerId, touch.position);
        }
        if (M16WorldPointer.TryGetMouseDown(out var mousePoint))
            BeginScreenStroke(M16WorldPointer.MouseId, mousePoint);
        else if (persistentCut && !Application.isMobilePlatform && M16WorldPointer.TouchCount == 0
            && FindStroke(M16WorldPointer.MouseId) == null)
            BeginScreenStroke(M16WorldPointer.MouseId, Input.mousePosition);
    }

    private void UpdateAutoBlade()
    {
        if (!autoInitialized)
        {
            manager = GetComponentInParent<FruitNinjaManager>() ?? FruitNinjaManager.Instance;
            transform.position = new Vector3(UnityEngine.Random.Range(autoMinX, autoMaxX),
                UnityEngine.Random.Range(autoMinY, autoMaxY), transform.position.z);
            autoDirection = Vector2.one.normalized;
            autoInitialized = true;
        }
        if (bladeCollider != null) bladeCollider.enabled = true;
        if (trail != null) trail.emitting = true;
        if (GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame || (manager != null && manager.isGameOver))
            return;

        Vector2 previous = transform.position;
        transform.Translate(autoDirection * (autoSpeed * Time.deltaTime), Space.World);
        Vector3 position = transform.position;
        if (position.x < autoMinX || position.x > autoMaxX)
        {
            position.x = Mathf.Clamp(position.x, autoMinX, autoMaxX);
            autoDirection.x = -autoDirection.x;
        }
        if (position.y < autoMinY || position.y > autoMaxY)
        {
            position.y = Mathf.Clamp(position.y, autoMinY, autoMaxY);
            autoDirection.y = -autoDirection.y;
        }
        transform.position = position;
        SliceAlongSegment(previous, position);
    }

    private void SliceAlongSegment(Vector2 from, Vector2 to)
    {
        int hitCount = Physics2D.Linecast(from, to, sliceFilter, sliceHits);
        for (int i = 0; i < hitCount; ++i)
        {
            var collider = sliceHits[i].collider;
            if (collider == null || !collider.gameObject.activeInHierarchy) continue;
            if (collider.GetComponentInParent<FruitObject>() is FruitObject fruit) fruit.Slice();
            else if (!auto && collider.GetComponentInParent<FruitBomb>() is FruitBomb bomb) bomb.Explode();
        }
    }

    private void BeginScreenStroke(int id, Vector2 screen)
    {
        if (M16WorldPointer.CanBegin(id, screen) &&
            M16WorldPointer.TryToWorld(mainCamera, screen, transform.position.z, out var world))
            BeginStroke(id, world);
    }

    private void OnEnable() => UIModalInput.WorldInputBlocked += CancelStrokes;

    private void OnDisable()
    {
        UIModalInput.WorldInputBlocked -= CancelStrokes;
        CancelStrokes();
    }

    private void OnDestroy()
    {
        if (persistentButton != null) Destroy(persistentButton.gameObject);
        for (int index = 1; index < strokes.Count; index++)
            if (strokes[index].Transform != null) Destroy(strokes[index].Transform.gameObject);
    }

    private void OnApplicationFocus(bool focused) { if (!focused) CancelStrokes(); }
    private void OnApplicationPause(bool paused) { if (paused) CancelStrokes(); }
}
