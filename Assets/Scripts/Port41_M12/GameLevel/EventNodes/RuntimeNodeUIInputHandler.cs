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
    public static class RuntimeNodeUIInputHandler
    {
        public static void BeginDragNode(RuntimeNodeUI nodeUI, PointerEventData eventData)
        {
            if (nodeUI == null || eventData == null || eventData.button != PointerEventData.InputButton.Left
                || IsPointerOverInputField(nodeUI, eventData) || IsPointerOverPort(nodeUI, eventData))
                return;
            if (!nodeUI.IsSelected)
                nodeUI.Editor?.SelectNode(nodeUI, IsModifierKeyPressed());
            nodeUI.isDragging = true;
            if (nodeUI.RectTransform != null) nodeUI.thisNodeInitialPosition = nodeUI.RectTransform.anchoredPosition;
        }
        private static Vector2 CalculateLocalDelta(RectTransform rectTransform, PointerEventData eventData)
        {
            if (rectTransform == null || eventData == null) return Vector2.zero;
            float scale = rectTransform.lossyScale.x > 0.001f ? rectTransform.lossyScale.x : 1f;
            return eventData.delta / scale;
        }
        private static void DragMultipleNodes(RuntimeNodeUI nodeUI, Vector2 localDelta)
        {
            if (nodeUI?.Editor == null) return;
            var ids = new HashSet<string>();
            foreach (var n in nodeUI.Editor.GetSelectedNodes())
            {
                if (n?.RectTransform != null)
                {
                    n.RectTransform.anchoredPosition += localDelta;
                    if (n.Node != null)
                    {
                        n.Node.position = n.RectTransform.anchoredPosition;
                        ids.Add(n.Node.nodeId);
                    }
                }
            }
            nodeUI.Editor.UpdateConnectionPositionsForNodes(ids);
        }
        public static void DragNode(RuntimeNodeUI nodeUI, PointerEventData eventData)
        {
            if (nodeUI?.RectTransform == null || eventData == null || !nodeUI.isDragging) return;
            Vector2 delta = CalculateLocalDelta(nodeUI.RectTransform, eventData);
            if (nodeUI.Editor != null && nodeUI.Editor.selectedNodes.Count > 1 && nodeUI.IsSelected)
            {
                DragMultipleNodes(nodeUI, delta);
                UpdateAllSelectedNodesGroupBounds(nodeUI);
            }
            else
            {
                nodeUI.RectTransform.anchoredPosition += delta;
                if (nodeUI.Node != null) nodeUI.Node.position = nodeUI.RectTransform.anchoredPosition;
                UpdateConnectionLines(nodeUI);
                UpdateNodeGroupBounds(nodeUI);
            }
        }
        public static void EndDragNode(RuntimeNodeUI nodeUI)
        {
            if (nodeUI == null || !nodeUI.isDragging) return;
            nodeUI.isDragging = false;
            UpdateNodeGroupBounds(nodeUI);
            nodeUI.Editor?.CaptureHistory();
        }
        private static void HandleLeftClick(RuntimeNodeUI nodeUI, PointerEventData eventData, bool isMultiSelect)
        {
            if (nodeUI?.Editor == null) return;
            if (isMultiSelect) nodeUI.Editor.ToggleNodeSelection(nodeUI);
            else nodeUI.Editor.SelectNode(nodeUI, false);
        }
        private static void HandleMiddleClick(RuntimeNodeUI nodeUI)
        {
            nodeUI?.Editor?.nodeInfoPanel?.ShowNodeInfo(nodeUI.Node);
        }
        public static void HandleNodeClick(RuntimeNodeUI nodeUI, PointerEventData eventData)
        {
            if (nodeUI == null || eventData == null || nodeUI.isDragging) return;
            bool multi = IsModifierKeyPressed();
            if (eventData.button == PointerEventData.InputButton.Left) HandleLeftClick(nodeUI, eventData, multi);
            else if (eventData.button == PointerEventData.InputButton.Right) HandleRightClick(nodeUI, eventData, multi);
            else if (eventData.button == PointerEventData.InputButton.Middle) HandleMiddleClick(nodeUI);
        }
        private static void HandleRightClick(RuntimeNodeUI nodeUI, PointerEventData eventData, bool isMultiSelect)
        {
            ShowContextMenuAtPosition(nodeUI, eventData);
        }
        private static bool IsModifierKeyPressed()
        {
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        }
        public static bool IsPointerOverInputField(RuntimeNodeUI nodeUI, PointerEventData eventData)
        {
            var go = eventData?.pointerCurrentRaycast.gameObject;
            return go != null && go.GetComponentInParent<TMP_InputField>() != null;
        }
        public static bool IsPointerOverPort(RuntimeNodeUI nodeUI, PointerEventData eventData)
        {
            if (nodeUI == null || eventData == null || nodeUI.Ports == null) return false;
            foreach (var p in nodeUI.Ports)
            {
                if (p != null && p.transform is RectTransform rt && RectTransformUtility.RectangleContainsScreenPoint(rt, eventData.position, eventData.pressEventCamera))
                    return true;
            }
            return false;
        }
        private static void ShowContextMenuAtPosition(RuntimeNodeUI nodeUI, PointerEventData eventData)
        {
            if (nodeUI?.Editor?.canvas?.contextMenu == null) return;
            Vector2 pos = nodeUI.Editor.canvas.GetPositionOnCanvas(eventData);
            if (nodeUI.group != null) nodeUI.Editor.canvas.contextMenu.ShowNodeInGroupContextMenu(pos, nodeUI);
            else nodeUI.Editor.canvas.contextMenu.Show(pos);
        }
        private static void UpdateAllSelectedNodesGroupBounds(RuntimeNodeUI nodeUI)
        {
            if (nodeUI == null || nodeUI.Editor == null) return;
            var updated = new HashSet<NodeGroupUI>();
            foreach (var n in nodeUI.Editor.GetSelectedNodes())
            {
                var g = nodeUI.Editor.GetNodeGroup(n);
                if (g != null && updated.Add(g)) g.UpdateBounds();
            }
        }
        private static void UpdateConnectionLines(RuntimeNodeUI nodeUI)
        {
            if (nodeUI == null || nodeUI.Editor == null) return;
            var ids = new HashSet<string>();
            if (!string.IsNullOrEmpty(nodeUI?.Node?.nodeId)) ids.Add(nodeUI.Node.nodeId);
            foreach (var n in nodeUI.Editor.GetSelectedNodes())
                if (!string.IsNullOrEmpty(n?.Node?.nodeId)) ids.Add(n.Node.nodeId);
            nodeUI.Editor.UpdateConnectionPositionsForNodes(ids);
        }
        private static void UpdateNodeGroupBounds(RuntimeNodeUI nodeUI)
        {
            nodeUI?.group?.UpdateBounds();
        }
    }
}
