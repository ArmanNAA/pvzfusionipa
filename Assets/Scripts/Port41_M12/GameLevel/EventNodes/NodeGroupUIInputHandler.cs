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
    public static class NodeGroupUIInputHandler
    {
        public static void BeginDragGroup(NodeGroupUI groupUI, PointerEventData eventData)
        {
            if (groupUI != null) groupUI.isDragging = true;
        }
        private static Vector2 CalculateLocalDelta(RectTransform rectTransform, PointerEventData eventData)
        {
            if (rectTransform == null || eventData == null || !(rectTransform.parent is RectTransform parent)) return Vector2.zero;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position, eventData.pressEventCamera, out var current)
                || !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position - eventData.delta, eventData.pressEventCamera, out var previous))
                return Vector2.zero;
            return current - previous;
        }
        public static void DragGroup(NodeGroupUI groupUI, PointerEventData eventData)
        {
            if (groupUI == null || !groupUI.isDragging || groupUI.RectTransform == null || eventData == null) return;
            Vector2 delta = CalculateLocalDelta(groupUI.RectTransform, eventData);
            groupUI.RectTransform.anchoredPosition += delta;
            if (groupUI.Group != null) groupUI.Group.position = groupUI.RectTransform.anchoredPosition;
            SyncMoveGroupNodes(groupUI, delta);
        }
        public static void EndDragGroup(NodeGroupUI groupUI, PointerEventData eventData)
        {
            if (groupUI != null)
            {
                groupUI.isDragging = false;
                groupUI.editor?.CaptureHistory();
            }
        }
        public static void HandleDropNode(NodeGroupUI groupUI, PointerEventData eventData)
        {
            if (groupUI == null || eventData?.pointerDrag == null) return;
            var nui = eventData.pointerDrag.GetComponent<RuntimeNodeUI>();
            if (nui != null) groupUI.editor?.AddNodeToGroup(nui, groupUI);
        }
        public static void HandleGroupClick(NodeGroupUI groupUI, PointerEventData eventData)
        {
            if (groupUI == null || eventData == null) return;
            if (eventData.button == PointerEventData.InputButton.Right) ShowGroupContextMenu(groupUI, eventData);
            else ShowGroupInfo(groupUI);
        }
        private static void ShowGroupContextMenu(NodeGroupUI groupUI, PointerEventData eventData)
        {
            if (groupUI?.contextMenu == null || groupUI.Group == null || groupUI.editor?.canvas == null) return;
            groupUI.contextMenu.ShowGroupContextMenu(groupUI.editor.canvas.GetPositionOnCanvas(eventData), groupUI.Group.groupId);
        }
        private static void ShowGroupInfo(NodeGroupUI groupUI)
        {
            if (groupUI?.Group == null) return;
            groupUI.editor?.nodeInfoPanel?.ShowGroupInfo(groupUI.Group);
        }
        private static void SyncMoveGroupNodes(NodeGroupUI groupUI, Vector2 localDelta)
        {
            if (groupUI?.Group?.nodeIds == null || groupUI.editor == null) return;
            foreach (var id in groupUI.Group.nodeIds)
            {
                var nui = groupUI.editor.GetNodeUI(id);
                if (nui?.RectTransform != null)
                {
                    nui.RectTransform.anchoredPosition += localDelta;
                    if (nui.Node != null) nui.Node.position = nui.RectTransform.anchoredPosition;
                }
            }
            groupUI.editor.UpdateConnectionPositions();
        }
    }
}
