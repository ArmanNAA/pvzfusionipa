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

public class MouseSlide : MonoBehaviour
{
    private Vector2 startPosition;
    private bool moving;
    private float offsetY;
    public bool freezingX;
    public bool freezingY;
    public float minY;
    public float maxY;

    public MouseSlide()
    {
    }
    private void PositionUpdate()
    {
        Camera cam = Camera.main;
        Vector2 screenPos = Input.touchCount == 1 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
        Vector3 worldMouse = cam != null ? cam.ScreenToWorldPoint(screenPos) : (Vector3)screenPos;
        Vector2 cur = new Vector2(worldMouse.x, worldMouse.y);
        var rt = transform as RectTransform;

        bool down = Input.GetMouseButtonDown(0) || (Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Began);
        bool held = Input.GetMouseButton(0) || Input.touchCount == 1;
        if (down)
        {
            startPosition = cur;
            moving = true;
        }
        else if (moving && held)
        {
            Vector2 delta = cur - startPosition;
            if (rt != null)
            {
                Vector2 ap = rt.anchoredPosition;
                if (!freezingX) ap.x += delta.x * 80f;
                if (!freezingY) ap.y += delta.y * 80f;
                if (maxY > minY) ap.y = Mathf.Clamp(ap.y, minY, maxY);
                rt.anchoredPosition = ap;
            }
            else
            {
                Vector3 p = transform.position;
                if (!freezingX) p.x += delta.x;
                if (!freezingY) p.y += delta.y;
                if (maxY > minY) p.y = Mathf.Clamp(p.y, minY, maxY);
                transform.position = p;
            }
            startPosition = cur;
        }
        else if (!held)
        {
            moving = false;
        }

        float wheel = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(wheel) > 0.0001f && rt != null && maxY > minY)
        {
            Vector2 ap = rt.anchoredPosition;
            ap.y = Mathf.Clamp(ap.y - wheel * 160f * Mathf.Max(1f, Time.unscaledDeltaTime * 60f), minY, maxY);
            rt.anchoredPosition = ap;
        }
    }
    private void Update()
    {
        PositionUpdate();
    }
}
