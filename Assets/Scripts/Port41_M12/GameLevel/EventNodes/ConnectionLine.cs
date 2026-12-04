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
    public class ConnectionLine : MaskableGraphic
    {
        [Header("设置")]
        public float lineThickness = 3f;
        private RuntimePortUI sourcePortUI;
        private RuntimePortUI targetPortUI;
        public Vector2 startPos;
        public Vector2 endPos;
        private Vector2 lastStartPos;
        private Vector2 lastEndPos;
        private Color normalColor;
        private Color highlightColor;
        private Color selectedColor;
        private Vector2 offset;

        public NodeConnection Connection { get; private set; }
        public RuntimeEventNodeEditor Editor { get; set; }
        private bool IsSelected => Editor != null && Editor.selectedLine == this;
        public bool IsTempLine { get; set; }

        public ConnectionLine()
        {
        }
        private Vector2 CalculateBezierPoint(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3)
        {
            float u = 1f - t;
            return (u * u * u) * p0 + (3f * u * u * t) * p1 + (3f * u * t * t) * p2 + (t * t * t) * p3;
        }
        private RuntimePortUI FindPortUI(RuntimeNodeUI nodeUI, string portName, bool isInput)
        {
            if (nodeUI == null) return null;
            var direct = nodeUI.GetPortUI(portName, isInput);
            if (direct != null) return direct;
            foreach (Transform child in nodeUI.transform)
            {
                if (child != null && child.TryGetComponent<RuntimePortUI>(out var pui) && pui.IsInput == isInput && pui.Port?.portName == portName)
                    return pui;
            }
            return null;
        }
        private Vector3 GetActualSourcePosition()
        {
            if (sourcePortUI != null)
            {
                var n = sourcePortUI.NodeUI;
                if (n != null && n.group != null && n.group.Group != null && n.group.Group.isFolded)
                    return GetGroupFoldedPosition(n.group, true);
                return sourcePortUI.transform.position;
            }
            return transform.TransformPoint(startPos);
        }
        private Vector3 GetActualTargetPosition()
        {
            if (targetPortUI != null)
            {
                var n = targetPortUI.NodeUI;
                if (n != null && n.group != null && n.group.Group != null && n.group.Group.isFolded)
                    return GetGroupFoldedPosition(n.group, false);
                return targetPortUI.transform.position;
            }
            return transform.TransformPoint(endPos);
        }
        private Vector3 GetGroupFoldedPosition(NodeGroupUI groupUI, bool isSource)
        {
            if (groupUI == null || groupUI.RectTransform == null) return Vector3.zero;
            var r = groupUI.RectTransform.rect;
            Vector3 local = new Vector3(isSource ? r.xMax : r.xMin, r.center.y, 0f);
            return groupUI.RectTransform.TransformPoint(local);
        }
        private Vector2 GetLocalPoint(Vector3 worldPos)
        {
            Vector3 local = rectTransform.InverseTransformPoint(worldPos);
            return new Vector2(local.x, local.y);
        }
        public void Initialize(NodeConnection conn, RuntimeEventNodeEditor editor)
        {
            Connection = conn;
            Editor = editor;
            IsTempLine = false;
            if (lineThickness <= 0f) lineThickness = 3f;
            normalColor = new Color(0.75f, 0.85f, 1f, 0.9f);
            highlightColor = Color.yellow;
            selectedColor = new Color(0.25f, 1f, 0.45f, 1f);
            color = normalColor;
            if (conn != null && editor != null)
            {
                var srcNode = editor.GetNodeUI(conn.sourceNodeId);
                var dstNode = editor.GetNodeUI(conn.targetNodeId);
                sourcePortUI = FindPortUI(srcNode, conn.sourcePortName, false);
                targetPortUI = FindPortUI(dstNode, conn.targetPortName, true);
            }
            UpdateLinePosition();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float thickness = Mathf.Max(1.5f, lineThickness);
            float dist = Mathf.Max(40f, Mathf.Abs(endPos.x - startPos.x) * 0.5f);
            Vector2 p0 = startPos;
            Vector2 p1 = startPos + new Vector2(dist, 0f);
            Vector2 p2 = endPos - new Vector2(dist, 0f);
            Vector2 p3 = endPos;
            Color32 c32 = IsSelected ? (Color32)selectedColor : (Color32)color;

            const int segments = 16;
            Vector2 prev = p0;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector2 cur = CalculateBezierPoint(t, p0, p1, p2, p3);
                Vector2 dir = (cur - prev).normalized;
                Vector2 perp = new Vector2(-dir.y, dir.x) * (thickness * 0.5f);
                int idx = vh.currentVertCount;
                vh.AddVert(prev - perp, c32, Vector2.zero);
                vh.AddVert(prev + perp, c32, Vector2.zero);
                vh.AddVert(cur + perp, c32, Vector2.one);
                vh.AddVert(cur - perp, c32, Vector2.one);
                vh.AddTriangle(idx, idx + 1, idx + 2);
                vh.AddTriangle(idx, idx + 2, idx + 3);
                prev = cur;
            }
        }
        public void OnUpdate()
        {
            if (rectTransform == null) return;
            if (IsTempLine) TempUpdate();
            else PersistentUpdate();
            if (sourcePortUI != null) startPos = GetLocalPoint(sourcePortUI.transform.position);
        }
        public void PersistentUpdate()
        {
            if (IsTempLine) return;
            if (sourcePortUI == null && targetPortUI == null) { gameObject.SetActive(false); return; }
            gameObject.SetActive(true);
            UpdateLinePosition();
            Vector3 s = GetActualSourcePosition();
            Vector3 t = GetActualTargetPosition();
            if ((s - t).sqrMagnitude < 0.001f) SetVerticesDirty();
        }
        public void SetSourcePort(RuntimePortUI sourcePortUI)
        {
            this.sourcePortUI = sourcePortUI;
            if (sourcePortUI != null)
            {
                startPos = GetLocalPoint(sourcePortUI.transform.position);
                endPos = startPos;
                SetVerticesDirty();
            }
        }
        public void TempUpdate()
        {
            if (!IsTempLine) return;
            if (sourcePortUI != null) startPos = GetLocalPoint(sourcePortUI.transform.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, Input.mousePosition, canvas != null ? canvas.worldCamera : Camera.main, out endPos);
            SetVerticesDirty();
        }
        public void UpdateLinePosition()
        {
            if (sourcePortUI == null && targetPortUI == null) return;
            startPos = GetLocalPoint(GetActualSourcePosition());
            endPos = GetLocalPoint(GetActualTargetPosition());
            if ((startPos - lastStartPos).sqrMagnitude > 0.01f || (endPos - lastEndPos).sqrMagnitude > 0.01f)
            {
                lastStartPos = startPos;
                lastEndPos = endPos;
                SetVerticesDirty();
            }
        }
    }
}
