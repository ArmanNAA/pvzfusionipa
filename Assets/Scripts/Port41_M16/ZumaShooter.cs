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
using BallType = ZumaBall.BallType;

public class ZumaShooter : MonoBehaviour
{
    private const int MaxActiveShots = 24;
    private const float ShotSpeed = 18f;
    public static ZumaShooter Instance;
    public List<ZumaBall> shootBallList = new List<ZumaBall>();
    private ZumaBall currentBall;
    private ZumaBall nextball;
    public Transform cannonPos;
    private Transform cannonPos2;
    public bool freeMouse;

    private int? pointer;
    private Vector2 aimStartWorld;
    private Vector2 aimDirection;
    private LineRenderer aimLine;
    private Camera view;
    private Zuma board;
    private Transform cannonModel;
    private Quaternion cannonRest;
    private readonly List<ZumaBall> ownedShots = new List<ZumaBall>(MaxActiveShots);

    public int? AimPointer => pointer;
    public Vector2 AimDirection => aimDirection;
    public bool AimVisible => aimLine != null && aimLine.enabled;
    private Vector2 AimCenter => transform.position;
    private Vector2 ShotOrigin => cannonPos != null ? (Vector2)cannonPos.position : AimCenter;
    private Vector2 WaitingPosition => cannonPos2 != null
        ? (Vector2)cannonPos2.position : AimCenter + Vector2.down * 0.5f;
    private bool CanAim => M16WorldPointer.CanPlay && !TouchSkillRouter.ModalOpen && (board == null || !board.gameOver);

    public ZumaShooter()
    {
    }

    private void AddToList(ZumaBall ball)
    {
        shootBallList.Add(ball);
        ownedShots.Add(ball);
    }

    private void Awake()
    {
        Instance = this;
        view = Camera.main;
        board = GetComponentInParent<Zuma>();
        if (cannonPos == null) cannonPos = transform.Find("Shoot");
        cannonPos2 = transform.Find("Wait");
        cannonModel = transform.Find("Cannon");
        if (cannonModel != null) cannonRest = cannonModel.localRotation;
    }

    private void Start() => EnsureLoadedBalls();

    private void EnsureLoadedBalls()
    {
        if (board == null) board = GetComponentInParent<Zuma>();
        if (board == null) return;
        if (currentBall == null && nextball != null)
        {
            currentBall = nextball;
            nextball = null;
        }
        if (currentBall == null)
            currentBall = board.CreateBall(ShotOrigin, Quaternion.identity, Zuma.GetShootBallType());
        SetBallSlot(currentBall, ShotOrigin);
        if (nextball == null)
            nextball = board.CreateBall(WaitingPosition, Quaternion.identity, Zuma.GetShootBallType());
        SetBallSlot(nextball, WaitingPosition);
    }

    private void SetBallSlot(ZumaBall ball, Vector2 position)
    {
        if (ball == null) return;
        ball.theBallStatus = ZumaBall.BallStatus.OnShooter;
        ball.transform.position = new Vector3(position.x, position.y, ball.transform.position.z);
        if (ball.rb != null)
        {
            ball.rb.velocity = Vector2.zero;
            ball.rb.gravityScale = 0f;
        }
        if (ball.TryGetComponent<Collider2D>(out var col)) col.enabled = false;
        if (ball.TryGetComponent<SortingGroup>(out var sg))
        {
            sg.sortingLayerName = "plant0";
            sg.sortingOrder = ball == currentBall ? 4 : 3;
        }
    }

    public void SwapBalls()
    {
        if (currentBall == null && nextball == null) return;
        (currentBall, nextball) = (nextball, currentBall);
        SetBallSlot(currentBall, ShotOrigin);
        SetBallSlot(nextball, WaitingPosition);
        GameAPP.PlaySound(19);
    }

    public bool BeginAim(int id, Vector2 world)
    {
        if (!CanAim || pointer.HasValue) return false;
        pointer = id;
        aimStartWorld = world;
        MoveAim(id, world);
        return true;
    }

    public bool MoveAim(int id, Vector2 world)
    {
        if (!CanAim || pointer != id) return false;
        Vector2 offset = world - AimCenter;
        if (offset.sqrMagnitude < 0.0001f)
        {
            if (aimLine != null) aimLine.enabled = false;
            aimDirection = Vector2.zero;
            return false;
        }

        aimDirection = offset.normalized;
        if (cannonModel != null)
        {
            Vector2 localAim = transform.InverseTransformDirection(aimDirection);
            cannonModel.localRotation = Quaternion.FromToRotation(Vector3.up, localAim) * cannonRest;
        }
        RenderAimLine(Mathf.Clamp(offset.magnitude, 0.4f, 8f));
        return true;
    }

    public bool ReleaseAim(int id, Vector2 world)
    {
        if (pointer != id) return false;
        if (!CanAim)
        {
            CancelAim();
            return false;
        }
        if (Vector2.Distance(aimStartWorld, AimCenter) <= 0.75f && Vector2.Distance(world, AimCenter) <= 0.35f)
        {
            CancelAim();
            SwapBalls();
            return false;
        }
        bool canShoot = MoveAim(id, world);
        Vector2 direction = aimDirection;
        CancelAim();
        return canShoot && Launch(direction, ShotSpeed);
    }

    public void CancelAim()
    {
        pointer = null;
        aimDirection = Vector2.zero;
        if (aimLine != null) aimLine.enabled = false;
        if (cannonModel != null) cannonModel.localRotation = cannonRest;
    }

    private void RenderAimLine(float length)
    {
        if (aimLine == null)
        {
            var line = new GameObject("Aim line", typeof(LineRenderer));
            line.transform.SetParent(transform, false);
            aimLine = line.GetComponent<LineRenderer>();
            var sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null) aimLine.sharedMaterial = sprite.sharedMaterial;
            aimLine.positionCount = 2;
            aimLine.startWidth = 0.055f;
            aimLine.endWidth = 0.018f;
            aimLine.startColor = new Color(0.9f, 1f, 0.85f, 0.8f);
            aimLine.endColor = new Color(0.9f, 1f, 0.85f, 0.3f);
            aimLine.sortingLayerName = "up";
        }

        Vector3 start = transform.position;
        aimLine.SetPosition(0, start);
        aimLine.SetPosition(1, start + (Vector3)(aimDirection * length));
        aimLine.enabled = true;
    }

    private void Shoot(Vector2 direction, float speed) => Launch(direction, speed);

    private bool Launch(Vector2 direction, float speed)
    {
        if (board == null || ownedShots.Count >= MaxActiveShots) return false;
        Vector2 origin = ShotOrigin;
        var ball = currentBall != null ? currentBall : board.CreateBall(origin, Quaternion.identity, Zuma.GetShootBallType());
        if (ball == null || ball.rb == null)
        {
            if (ball != null) Destroy(ball.gameObject);
            currentBall = null;
            EnsureLoadedBalls();
            return false;
        }
        currentBall = nextball;
        nextball = null;
        ball.transform.position = new Vector3(origin.x, origin.y, ball.transform.position.z);
        ball.theBallStatus = ZumaBall.BallStatus.Moving;
        if (ball.TryGetComponent<Collider2D>(out var col)) col.enabled = true;
        if (ball.TryGetComponent<SortingGroup>(out var sg)) sg.sortingLayerName = "plant0";
        ball.rb.gravityScale = 0f;
        ball.rb.velocity = direction.normalized * speed;
        AddToList(ball);
        EnsureLoadedBalls();
        GameAPP.PlaySound(10);
        return true;
    }

    private void Update()
    {
        if (view == null) view = Camera.main;
        EnsureLoadedBalls();
        DisposeOffscreenShots();
        if (!CanAim) { CancelAim(); return; }
        if (pointer.HasValue)
        {
            int id = pointer.Value;
            if (!M16WorldPointer.TryRead(id, out var screen, out var phase) || phase == TouchPhase.Canceled
                || (phase == TouchPhase.Ended && !M16WorldPointer.CanBegin(id, screen))
                || !M16WorldPointer.TryToWorld(view, screen, transform.position.z, out var world))
                CancelAim();
            else if (phase == TouchPhase.Ended)
                ReleaseAim(id, world);
            else
                MoveAim(id, world);
            return;
        }

        for (int index = 0; index < M16WorldPointer.TouchCount && !pointer.HasValue; index++)
        {
            UnityEngine.Touch touch = M16WorldPointer.GetTouch(index);
            if (touch.phase == TouchPhase.Began) BeginScreenAim(touch.fingerId, touch.position);
        }
        if (M16WorldPointer.TryGetMouseDown(out var mousePoint))
            BeginScreenAim(M16WorldPointer.MouseId, mousePoint);
    }

    private void BeginScreenAim(int id, Vector2 screen)
    {
        if (M16WorldPointer.CanBegin(id, screen)
            && M16WorldPointer.TryToWorld(view, screen, transform.position.z, out var world))
            BeginAim(id, world);
    }

    private void DisposeOffscreenShots()
    {
        for (int index = ownedShots.Count - 1; index >= 0; index--)
        {
            var shot = ownedShots[index];
            if (shot != null && shot.theBallStatus == ZumaBall.BallStatus.Moving && view != null)
            {
                Vector3 at = view.WorldToViewportPoint(shot.transform.position);
                if (at.z >= 0f && at.x >= -0.2f && at.x <= 1.2f && at.y >= -0.2f && at.y <= 1.2f) continue;
                shot.gameObject.SetActive(false);
                Destroy(shot.gameObject);
            }
            else if (shot != null && shot.theBallStatus == ZumaBall.BallStatus.Moving) continue;
            ownedShots.RemoveAt(index);
            shootBallList.Remove(shot);
        }
    }

    private void OnEnable() => UIModalInput.WorldInputBlocked += CancelAim;

    private void OnDisable()
    {
        UIModalInput.WorldInputBlocked -= CancelAim;
        CancelAim();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (currentBall != null) Destroy(currentBall.gameObject);
        if (nextball != null) Destroy(nextball.gameObject);
        foreach (var ball in ownedShots)
            if (ball != null && ball.theBallStatus == ZumaBall.BallStatus.Moving) Destroy(ball.gameObject);
        ownedShots.Clear();
        shootBallList.Clear();
    }

    private void OnApplicationFocus(bool focused) { if (!focused) CancelAim(); }
    private void OnApplicationPause(bool paused) { if (paused) CancelAim(); }
}
