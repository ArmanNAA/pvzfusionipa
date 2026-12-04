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

public class CamaraFollowMouse : MonoBehaviour
{
    public static CamaraFollowMouse Instance;
    public float moveSpeed;
    public Vector2 minPosition;
    public Vector2 maxPosition;
    private Vector3 lastMousePosition;
    [SerializeField]
    private bool isFollowing;
    private Camera Camera;
    private bool pinching;
    private Vector2 lastPinchCenter;
    private float lastPinchDistance;

    public CamaraFollowMouse()
    {
    }
    public void AdjustCameraPosition()
    {
        if (Camera == null) Camera = Camera.main;
        if (Camera == null) return;
        if (minPosition == Vector2.zero && maxPosition == Vector2.zero) return;
        Vector3 p = Camera.transform.position;
        float halfH = Camera.orthographicSize;
        float halfW = halfH * Camera.aspect;
        float minX = minPosition.x + halfW;
        float maxX = maxPosition.x - halfW;
        float minY = minPosition.y + halfH;
        float maxY = maxPosition.y - halfH;
        p.x = minX <= maxX ? Mathf.Clamp(p.x, minX, maxX) : (minPosition.x + maxPosition.x) * 0.5f;
        p.y = minY <= maxY ? Mathf.Clamp(p.y, minY, maxY) : (minPosition.y + maxPosition.y) * 0.5f;
        Camera.transform.position = p;
    }
    private void Awake()
    {
        Instance = this;
        Camera = Camera.main;
        if (moveSpeed <= 0f) moveSpeed = 10f;
    }
    public void ResetCamera()
    {
        if (Camera == null) Camera = Camera.main;
        if (Camera == null) return;
        Camera.orthographicSize = 5.4f;
        Camera.transform.position = new Vector3(0f, 0f, -10f);
        isFollowing = false;
        pinching = false;
    }
    private void Update()
    {
        if (Camera == null) Camera = Camera.main;
        if (Camera == null || !Camera.orthographic) return;
        if (Input.touchCount >= 2)
        {
            UnityEngine.Touch t0 = Input.GetTouch(0);
            UnityEngine.Touch t1 = Input.GetTouch(1);
            Vector2 center = (t0.position + t1.position) * 0.5f;
            float dist = Vector2.Distance(t0.position, t1.position);
            if (!pinching || t0.phase == TouchPhase.Began || t1.phase == TouchPhase.Began)
            {
                pinching = true;
                lastPinchCenter = center;
                lastPinchDistance = Mathf.Max(dist, 1f);
            }
            else
            {
                if (lastPinchDistance > 1f && dist > 1f)
                {
                    float scaleFactor = lastPinchDistance / dist;
                    Camera.orthographicSize = Mathf.Clamp(Camera.orthographicSize * scaleFactor, 3.5f, 12.5f);
                }
                Vector3 prevW = Camera.ScreenToWorldPoint(lastPinchCenter);
                Vector3 curW = Camera.ScreenToWorldPoint(center);
                Vector3 pan = prevW - curW;
                Camera.transform.position += new Vector3(pan.x, pan.y, 0f);
                lastPinchCenter = center;
                lastPinchDistance = Mathf.Max(dist, 1f);
            }
            AdjustCameraPosition();
            return;
        }
        pinching = false;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.0001f)
            Camera.orthographicSize = Mathf.Clamp(Camera.orthographicSize - scroll * 3f, 3.5f, 12.5f);
        if (Input.GetMouseButtonDown(2) || Input.GetMouseButtonDown(1))
        {
            isFollowing = true;
            lastMousePosition = Camera.ScreenToWorldPoint(Input.mousePosition);
        }
        else if (Input.GetMouseButtonUp(2) || Input.GetMouseButtonUp(1))
        {
            isFollowing = false;
        }
        if (isFollowing && (Input.GetMouseButton(2) || Input.GetMouseButton(1)))
        {
            Vector3 cur = Camera.ScreenToWorldPoint(Input.mousePosition);
            Vector3 delta = lastMousePosition - cur;
            Camera.transform.position += new Vector3(delta.x, delta.y, 0f);
        }
        AdjustCameraPosition();
    }
}
