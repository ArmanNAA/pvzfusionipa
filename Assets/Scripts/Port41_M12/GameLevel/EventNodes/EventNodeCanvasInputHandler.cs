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
    public static class EventNodeCanvasInputHandler
    {
        public static void BeginBoxSelection(EventNodeCanvas canvas, Vector2 startPosition)
        {
            if (canvas == null) return;
            canvas.isBoxSelecting = true;
            canvas.boxSelectionStart = startPosition;
            canvas.boxSelectionEnd = startPosition;
            if (canvas.selectionRect != null) canvas.selectionRect.gameObject.SetActive(true);
            canvas.UpdateSelectionBox();
        }
        public static void BeginPan(EventNodeCanvas canvas)
        {
            if (canvas != null) canvas.isDragging = true;
        }
        public static void EndBoxSelection(EventNodeCanvas canvas)
        {
            if (canvas == null) return;
            SelectNodesInBox(canvas);
            canvas.isBoxSelecting = false;
            if (canvas.selectionRect != null) canvas.selectionRect.gameObject.SetActive(false);
        }
        public static void EndPan(EventNodeCanvas canvas)
        {
            if (canvas != null) canvas.isDragging = false;
        }
        private static string GetNodeTypeFromAsset(VariableAsset asset)
        {
            if (asset is BoolVariableAsset) return nameof(BoolVariableNode);
            if (asset is IntVariableAsset) return nameof(IntVariableNode);
            if (asset is FloatVariableAsset) return nameof(FloatVariableNode);
            if (asset is StringVariableAsset) return nameof(StringVariableNode);
            if (asset is ListVariableAsset) return nameof(ListVariableNode);
            return nameof(VariableNode);
        }
        public static Vector2 GetPositionOnCanvas(EventNodeCanvas canvas, PointerEventData eventData)
        {
            if (canvas == null || eventData == null || canvas.targetTransform == null) return Vector2.zero;
            Camera cam = eventData.pressEventCamera != null ? eventData.pressEventCamera : Camera.main;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas.targetTransform, eventData.position, cam, out Vector2 local);
            return local;
        }
        public static void HandleDropVariableAsset(EventNodeCanvas canvas, PointerEventData eventData)
        {
            if (canvas == null || canvas.editor == null || eventData == null || eventData.pointerDrag == null) return;
            var drag = eventData.pointerDrag.GetComponent<VariableItemDragHandler>();
            var asset = drag != null ? drag.GetDraggedAsset() : null;
            if (asset == null) return;
            Vector2 pos = GetPositionOnCanvas(canvas, eventData);
            var ui = canvas.editor.AddNode(GetNodeTypeFromAsset(asset), pos);
            if (ui != null && ui.Node is VariableNode vn)
            {
                vn.asset = asset;
                asset.RegisterNode(vn.nodeId);
                ui.RefreshLayout();
            }
        }
        public static void HandleLeftClick(EventNodeCanvas canvas, PointerEventData eventData)
        {
            if (canvas == null) return;
            if (canvas.contextMenu != null && canvas.contextMenu.isVisible) canvas.contextMenu.Hide();
            canvas.editor?.DeselectAllNodes();
        }
        public static void HandleRightClick(EventNodeCanvas canvas, PointerEventData eventData)
        {
            if (canvas == null || canvas.contextMenu == null || eventData == null) return;
            Vector2 pos = GetPositionOnCanvas(canvas, eventData);
            canvas.contextMenu.Show(pos);
        }
        public static void HandleScrollZoom(EventNodeCanvas canvas, PointerEventData eventData)
        {
            if (canvas == null || canvas.targetTransform == null || eventData == null) return;
            if (canvas.contextMenu != null && canvas.contextMenu.ContainsScreenPoint(eventData.position)) return;
            var target = canvas.targetTransform;
            float zoom = Mathf.Clamp(canvas.currentZoom + eventData.scrollDelta.y * Mathf.Max(0.02f, canvas.zoomSpeed),
                Mathf.Max(0.2f, canvas.minZoom), Mathf.Max(1f, canvas.maxZoom));
            if (Mathf.Approximately(zoom, canvas.currentZoom)) return;

            var camera = eventData.enterEventCamera != null ? eventData.enterEventCamera : eventData.pressEventCamera;
            bool anchored = RectTransformUtility.ScreenPointToLocalPointInRectangle(target, eventData.position, camera, out var local);
            Vector3 point = anchored ? target.TransformPoint(local) : Vector3.zero;
            canvas.currentZoom = zoom;
            target.localScale = Vector3.one * zoom;
            if (anchored) target.position += point - target.TransformPoint(local);
            canvas.panOffset = target.anchoredPosition;
            if (canvas.editor != null)
                foreach (var node in canvas.editor.nodeUIs.Values)
                    if (node != null) node.UpdateBounds();
        }
        public static bool IsDraggingOrBoxSelecting(EventNodeCanvas canvas)
        {
            return canvas != null && (canvas.isDragging || canvas.isBoxSelecting);
        }
        public static bool IsPointerOverUI(EventNodeCanvas canvas, PointerEventData eventData)
        {
            if (eventData == null) return false;
            if (canvas != null && canvas.contextMenu != null && canvas.contextMenu.ContainsScreenPoint(eventData.position))
                return true;
            if (canvas != null && canvas.transform is RectTransform rt)
                return RectTransformUtility.RectangleContainsScreenPoint(rt, eventData.position, eventData.pressEventCamera);
            return false;
        }
        public static Vector2 ScreenToTargetSpace(EventNodeCanvas canvas, Vector2 screenPosition, Camera eventCamera)
        {
            if (canvas == null || canvas.targetTransform == null) return Vector2.zero;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas.targetTransform, screenPosition, eventCamera, out var local);
            return local;
        }
        private static void SelectNodesInBox(EventNodeCanvas canvas)
        {
            if (canvas == null || canvas.editor == null) return;
            Vector2 min = Vector2.Min(canvas.boxSelectionStart, canvas.boxSelectionEnd);
            Vector2 max = Vector2.Max(canvas.boxSelectionStart, canvas.boxSelectionEnd);
            Rect box = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            canvas.editor.DeselectAllNodes();
            foreach (var kv in canvas.editor.nodeUIs)
            {
                var nui = kv.Value;
                if (nui == null || nui.RectTransform == null) continue;
                Vector2 np = nui.RectTransform.anchoredPosition;
                if (box.Contains(np)) canvas.editor.SelectNode(nui, true);
            }
        }
        public static void UpdateBoxSelection(EventNodeCanvas canvas, Vector2 endPosition)
        {
            if (canvas == null) return;
            canvas.boxSelectionEnd = endPosition;
            canvas.UpdateSelectionBox();
        }
        public static void UpdatePan(EventNodeCanvas canvas, Vector2 delta)
        {
            if (canvas == null) return;
            canvas.panOffset += delta;
            canvas.UpdatePan();
        }
    }
}
