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
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;

namespace GameLevel.EventNodes
{
    public class EventNodeCanvas : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler, IScrollHandler, IPointerClickHandler, IDropHandler
    {
        [Header("变换目标")]
        public RectTransform targetTransform;
        [Header("设置")]
        public float minZoom = 0.2f;
        public float maxZoom = 3f;
        public float zoomSpeed = 0.1f;
        [Header("右键菜单")]
        public EventNodeContextMenu contextMenu;
        [Header("框选")]
        public RectTransform selectionRect;
        public Image selectionRectImage;
        public Color selectionColor;
        public RuntimeEventNodeEditor editor;
        internal float currentZoom;
        internal Vector2 panOffset;
        internal bool isDragging;
        private bool touchGesture;
        private bool suppressTouchClick;
        internal bool isBoxSelecting;
        internal Vector2 boxSelectionStart;
        internal Vector2 boxSelectionEnd;

        public EventNodeCanvas()
        {
        }
        public Vector2 GetPositionOnCanvas(PointerEventData eventData)
        {
            return EventNodeCanvasInputHandler.GetPositionOnCanvas(this, eventData);
        }
        private void InitializeSelectionRect()
        {
            if (currentZoom <= 0f) currentZoom = 1f;
            if (minZoom <= 0f) minZoom = 0.35f;
            if (maxZoom <= minZoom) maxZoom = 2.5f;
            if (zoomSpeed <= 0f) zoomSpeed = 0.1f;
            if (selectionRect != null) selectionRect.gameObject.SetActive(false);
        }
        public virtual void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.pointerId >= 0 && (Input.touchCount >= 2 || suppressTouchClick)) return;
            EventNodeInputHandler.Canvas.OnBeginDrag(this, eventData);
        }
        public virtual void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId >= 0 && (Input.touchCount >= 2 || suppressTouchClick)) return;
            EventNodeInputHandler.Canvas.OnDrag(this, eventData);
        }
        public virtual void OnDrop(PointerEventData eventData) => EventNodeInputHandler.Canvas.HandleDropVariableAsset(this, eventData);
        public virtual void OnEndDrag(PointerEventData eventData) => EventNodeInputHandler.Canvas.OnEndDrag(this, eventData);
        public virtual void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.pointerId >= 0 && (Input.touchCount >= 2 || suppressTouchClick)) return;
            EventNodeInputHandler.Canvas.OnPointerClick(this, eventData);
        }
        public virtual void OnScroll(PointerEventData eventData) => EventNodeInputHandler.Canvas.HandleScrollZoom(this, eventData);
        private void Start()
        {
            InitializeSelectionRect();
        }
        private bool OnCanvas(Vector2 screenPoint, Camera cam)
        {
            return transform is RectTransform rect && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, cam)
                && (contextMenu == null || !contextMenu.ContainsScreenPoint(screenPoint));
        }

        private void Update()
        {
            if (Input.touchCount == 0) suppressTouchClick = false;
            if (Input.touchCount != 2 || targetTransform == null || !(targetTransform.parent is RectTransform parent))
            {
                touchGesture = false;
                return;
            }
            if (!UIModalInput.CanReceive(this) || (editor != null && editor.ToolWindowVisible)) return;
            var a = Input.GetTouch(0);
            var b = Input.GetTouch(1);
            var owner = GetComponentInParent<UnityEngine.Canvas>();
            var cam = owner != null && owner.renderMode != RenderMode.ScreenSpaceOverlay ? owner.worldCamera : null;
            if (!touchGesture)
            {
                if (!OnCanvas(a.position - a.deltaPosition, cam) || !OnCanvas(b.position - b.deltaPosition, cam)) return;
                touchGesture = suppressTouchClick = true;
                isBoxSelecting = isDragging = false;
                if (selectionRect != null) selectionRect.gameObject.SetActive(false);
            }
            Vector2 previousA = a.position - a.deltaPosition;
            Vector2 previousB = b.position - b.deltaPosition;
            float oldDistance = Vector2.Distance(previousA, previousB);
            if (oldDistance < 1f) return;
            Vector2 previous = (previousA + previousB) * 0.5f;
            Vector2 center = (a.position + b.position) * 0.5f;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(targetTransform, previous, cam, out var anchor)
                || !RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, center, cam, out var world)) return;
            currentZoom = Mathf.Clamp(currentZoom * Vector2.Distance(a.position, b.position) / oldDistance, minZoom, maxZoom);
            targetTransform.localScale = Vector3.one * currentZoom;
            targetTransform.position += world - targetTransform.TransformPoint(anchor);
            panOffset = targetTransform.anchoredPosition;
            UpdatePan();
            editor?.UpdateConnectionPositions();
        }

        internal void UpdatePan()
        {
            if (targetTransform == null) return;
            targetTransform.anchoredPosition = panOffset;
            targetTransform.localScale = Vector3.one * Mathf.Clamp(currentZoom > 0f ? currentZoom : 1f, minZoom > 0f ? minZoom : 0.35f, maxZoom > 0f ? maxZoom : 2.5f);
            foreach (var nui in targetTransform.GetComponentsInChildren<RuntimeNodeUI>(true))
                nui.UpdateBounds();
        }
        internal void UpdateSelectionBox()
        {
            if (selectionRect == null) return;
            Vector2 min = Vector2.Min(boxSelectionStart, boxSelectionEnd);
            Vector2 max = Vector2.Max(boxSelectionStart, boxSelectionEnd);
            selectionRect.anchoredPosition = min;
            selectionRect.sizeDelta = max - min;
        }
    }
}
