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

public class Follow : MonoBehaviour
{
    public Vector2 spacing;
    public bool freezingX;
    public bool freezingY;
    public float minX;
    public float maxX;
    public float minY;
    public float maxY;
    public float minScale;
    public float maxScale;
    private Vector2 startPosition;
    private bool moving;
    private float lastPinchDist;

    public Follow()
    {
    }
    private void PositionUpdate()
    {
        if (Input.touchCount >= 2 && maxScale > minScale && minScale > 0f)
        {
            float dist = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position);
            if (lastPinchDist > 1f && dist > 1f)
            {
                float ratio = dist / lastPinchDist;
                float s = Mathf.Clamp(transform.localScale.x * ratio, minScale, maxScale);
                transform.localScale = Vector3.one * s;
            }
            lastPinchDist = dist;
            return;
        }
        lastPinchDist = 0f;

        Camera cam = Camera.main;
        Vector2 screenPos = Input.touchCount == 1 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
        Vector3 worldMouse = cam != null ? cam.ScreenToWorldPoint(screenPos) : (Vector3)screenPos;
        Vector2 cur = new Vector2(worldMouse.x, worldMouse.y);

        bool down = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(2) || (Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Began);
        bool held = Input.GetMouseButton(0) || Input.GetMouseButton(2) || Input.touchCount == 1;
        if (down)
        {
            startPosition = cur;
            moving = true;
        }
        else if (moving && held)
        {
            Vector2 delta = cur - startPosition;
            Vector3 p = transform.position;
            if (!freezingX) p.x += delta.x;
            if (!freezingY) p.y += delta.y;
            if (maxX > minX) p.x = Mathf.Clamp(p.x, minX, maxX);
            if (maxY > minY) p.y = Mathf.Clamp(p.y, minY, maxY);
            transform.position = p;
            startPosition = cur;
        }
        else if (!held)
        {
            moving = false;
        }

        float wheel = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(wheel) > 0.0001f && maxScale > minScale && minScale > 0f)
        {
            float s = Mathf.Clamp(transform.localScale.x + wheel * 0.25f, minScale, maxScale);
            transform.localScale = Vector3.one * s;
        }
    }
                    private void Update()
    {
        PositionUpdate();
        if (transform is RectTransform rt)
        {
            Vector2 ap = rt.anchoredPosition;
            if (maxX > minX) ap.x = Mathf.Clamp(ap.x, minX * 100f, maxX * 100f);
            if (maxY > minY) ap.y = Mathf.Clamp(ap.y, minY * 100f, maxY * 100f);
            rt.anchoredPosition = ap;
        }
    }
}
