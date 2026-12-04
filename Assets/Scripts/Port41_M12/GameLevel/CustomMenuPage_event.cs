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

namespace GameLevel
{
    public class CustomMenuPage_event : CustomMenu_page
    {
        [Header("节点编辑器")]
        public GameObject contextMenuPrefab;
        public Toggle nodeInfoToggle;
        public Toggle attributeToggle;
        public RuntimeEventNodeEditor nodeEditor;
        public NodeInfoPanel nodeInfoPanel;
        public AttributePanel attributePanel;
        public EventNodeCanvas eventNodeCanvas;

        public CustomMenuPage_event()
        {
        }
        private void InitializeNodeEditor()
        {
            if (nodeEditor == null) return;
            if (contextMenuPrefab != null)
            {
                var context = GetComponentInChildren<EventNodeContextMenu>(true);
                if (context == null)
                {
                    var menuObj = UnityEngine.Object.Instantiate(contextMenuPrefab, transform);
                    if (!menuObj.TryGetComponent<EventNodeContextMenu>(out context))
                        context = menuObj.AddComponent<EventNodeContextMenu>();
                }
                context.SetEditor(nodeEditor);
                eventNodeCanvas ??= nodeEditor.canvas;
                if (eventNodeCanvas != null) eventNodeCanvas.contextMenu = context;
            }
            if (eventNodeCanvas != null)
            {
                eventNodeCanvas.editor = nodeEditor;
            }
            var level = menu?.LevelData;
            nodeEditor.GraphChanged = graph =>
            {
                if (level != null) level.eventNodeGraph = graph;
            };
            var currentGraph = level?.eventNodeGraph ?? EventNodeGraph.CreateCurrent();
            if (string.IsNullOrEmpty(currentGraph.graphId) && level?.levelNumber > 0)
                currentGraph.graphId = "CustomLevel-" + level.levelNumber;
            if (level != null) level.eventNodeGraph = currentGraph;
            nodeEditor.Initialize(currentGraph);
            Debug.Log("[CustomMenuPage_event] 节点编辑器初始化完成");
        }
        public override void LoadOriginalSettings()
        {
            InitializeNodeEditor();
            if (nodeInfoToggle != null)
            {
                nodeInfoToggle.onValueChanged.RemoveListener(OnNodeInfoToggled);
                nodeInfoToggle.onValueChanged.AddListener(OnNodeInfoToggled);
                bool infoActive = nodeInfoPanel != null && nodeInfoPanel.gameObject.activeSelf;
                nodeInfoToggle.isOn = infoActive;
                UpdatePanelToggle(nodeInfoToggle, "节点详情", infoActive);
            }
            if (attributeToggle != null)
            {
                attributeToggle.onValueChanged.RemoveListener(OnAttributeToggled);
                attributeToggle.onValueChanged.AddListener(OnAttributeToggled);
                bool attrActive = attributePanel != null && attributePanel.gameObject.activeSelf;
                attributeToggle.isOn = attrActive;
                UpdatePanelToggle(attributeToggle, "关卡变量", attrActive);
            }
        }
        public override void OnExport()
        {
            if (nodeEditor == null || nodeEditor.graph == null) return;
            if (menu?.LevelData != null)
                menu.LevelData.eventNodeGraph = nodeEditor.graph;
            int nc = nodeEditor.graph.nodes != null ? nodeEditor.graph.nodes.Count : 0;
            int cc = nodeEditor.graph.connections != null ? nodeEditor.graph.connections.Count : 0;
            Debug.Log(string.Format("[CustomMenuPage_event] 已保存节点图: {0} 个节点, {1} 条连接", nc, cc));
        }
        private void OnNodeInfoToggled(bool visible)
        {
            if (nodeInfoPanel != null) nodeInfoPanel.gameObject.SetActive(visible);
            UpdatePanelToggle(nodeInfoToggle, "节点详情", visible);
        }

        private void OnAttributeToggled(bool visible)
        {
            if (attributePanel != null) attributePanel.gameObject.SetActive(visible);
            UpdatePanelToggle(attributeToggle, "关卡变量", visible);
        }

        private void OnDestroy()
        {
            if (nodeInfoToggle != null) nodeInfoToggle.onValueChanged.RemoveListener(OnNodeInfoToggled);
            if (attributeToggle != null) attributeToggle.onValueChanged.RemoveListener(OnAttributeToggled);
        }

        private void UpdatePanelToggle(Toggle toggle, string title, bool visible)
        {
            if (toggle == null) return;
            var lbl = toggle.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
            {
                lbl.text = title + "  <size=16>" + (visible ? "已显示" : "已隐藏") + "</size>";
                lbl.color = visible
                    ? new Color32(0x56, 0x35, 0x1C, 0xFF)
                    : new Color32(0x7E, 0x63, 0x42, 0xFF);
            }
            CursorChange.SetDefaultCursor();
        }
    }
}
