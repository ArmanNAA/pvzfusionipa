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
    public class AttributePanel : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField]
        private GameObject panel;
        [SerializeField]
        private Transform variableListContainer;
        [SerializeField]
        private Transform createButtonContainer;
        [SerializeField]
        private Button buttonPrefab;
        [SerializeField]
        private Button variableItemPrefab;
        [SerializeField]
        private GameObject createPanel;
        [SerializeField]
        private GameObject emptyState;
        [SerializeField]
        private TextMeshProUGUI variableCountText;
        [Header("当前节点图")]
        [SerializeField]
        private EventNodeGraph currentGraph;
        private readonly Dictionary<VariableAsset, GameObject> variableItemUIs = new Dictionary<VariableAsset, GameObject>();
        public RuntimeEventNodeEditor editor;

        public AttributePanel()
        {
        }
        private void ClearVariableList()
        {
            foreach (var kv in variableItemUIs)
            {
                if (kv.Value != null) Destroy(kv.Value);
            }
            variableItemUIs.Clear();
            UpdateListState();
        }
        public void CreateBoolVariable()
        {
            if (currentGraph == null) return;
            var v = new BoolVariableAsset { variableId = Guid.NewGuid().ToString("N"), name = $"Bool_{currentGraph.variables.Count + 1}" };
            currentGraph.variables.Add(v);
            CreateVariableItem(v);
            editor?.CaptureHistory();
        }
        public void CreateFloatVariable()
        {
            if (currentGraph == null) return;
            var v = new FloatVariableAsset { variableId = Guid.NewGuid().ToString("N"), name = $"Float_{currentGraph.variables.Count + 1}" };
            currentGraph.variables.Add(v);
            CreateVariableItem(v);
            editor?.CaptureHistory();
        }
        public void CreateIntVariable()
        {
            if (currentGraph == null) return;
            var v = new IntVariableAsset { variableId = Guid.NewGuid().ToString("N"), name = $"Int_{currentGraph.variables.Count + 1}" };
            currentGraph.variables.Add(v);
            CreateVariableItem(v);
            editor?.CaptureHistory();
        }
        public void CreateListVariable()
        {
            if (currentGraph == null) return;
            var v = new ListVariableAsset { variableId = Guid.NewGuid().ToString("N"), name = $"List_{currentGraph.variables.Count + 1}" };
            currentGraph.variables.Add(v);
            CreateVariableItem(v);
            editor?.CaptureHistory();
            OnVariableSelected(v);
        }
        public void CreateStringVariable()
        {
            if (currentGraph == null) return;
            var v = new StringVariableAsset { variableId = Guid.NewGuid().ToString("N"), name = $"String_{currentGraph.variables.Count + 1}" };
            currentGraph.variables.Add(v);
            CreateVariableItem(v);
            editor?.CaptureHistory();
            OnVariableSelected(v);
        }
        private void CreateVariableItem(VariableAsset asset)
        {
            if (asset == null || variableListContainer == null || variableItemPrefab == null) return;
            var item = Instantiate(variableItemPrefab, variableListContainer, false);
            item.gameObject.SetActive(true);
            item.name = string.IsNullOrEmpty(asset.name) ? asset.variableId : asset.name;
            var tmp = item.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null) tmp.text = item.name;
            var drag = item.GetComponent<VariableItemDragHandler>();
            if (drag == null)
            {
                drag = item.gameObject.AddComponent<VariableItemDragHandler>();
            }
            drag.SetAsset(asset);
            item.onClick.RemoveAllListeners();
            var captured = asset;
            item.onClick.AddListener(() => OnVariableSelected(captured));
            variableItemUIs[asset] = item.gameObject;
            UpdateListState();
        }
        public EventNodeBase GetVariableById(string nodeId)
        {
            return currentGraph?.GetNodeById(nodeId);
        }
        public void OnVariableSelected(VariableAsset asset)
        {
            if (asset == null) return;
            editor?.nodeInfoPanel?.ShowVariableAssetEditor(asset);
        }
        public void RefreshVariableList()
        {
            ClearVariableList();
            if (currentGraph?.variables == null) return;
            foreach (var v in currentGraph.variables)
            {
                if (v != null) CreateVariableItem(v);
            }
        }
        public void RemoveVariable(VariableAsset asset)
        {
            if (asset == null || currentGraph == null || !currentGraph.variables.Remove(asset)) return;

            string[] referringNodes = currentGraph.nodes.OfType<VariableNode>()
                .Where(node => ReferenceEquals(node.asset, asset) || (node.asset != null
                    && !string.IsNullOrEmpty(asset.variableId) && node.asset.variableId == asset.variableId))
                .Select(node => node.nodeId).ToArray();
            foreach (string id in referringNodes)
            {
                if (editor != null && editor.graph == currentGraph) editor.DeleteNode(id);
                else currentGraph.RemoveNode(id);
            }
            currentGraph.RebuildVariableReferences();

            if (variableItemUIs.TryGetValue(asset, out var go) && go != null) Destroy(go);
            variableItemUIs.Remove(asset);
            UpdateListState();
            if (editor != null && editor.graph == currentGraph) editor.CaptureHistory();
        }
        public void SetGraph(EventNodeGraph graph)
        {
            currentGraph = graph;
            RefreshVariableList();
        }
        private void Start()
        {
            if (variableItemPrefab != null) variableItemPrefab.gameObject.SetActive(false);
            if (currentGraph == null && editor != null) currentGraph = editor.graph;
            RefreshVariableList();
        }
        private void UpdateListState()
        {
            int cnt = variableItemUIs.Count;
            if (emptyState != null) emptyState.SetActive(cnt == 0);
            if (variableCountText != null) variableCountText.text = $"变量 ({cnt})";
        }
        public void UpdateVariableItem(VariableAsset variableAsset)
        {
            if (variableAsset == null) return;
            if (variableItemUIs.TryGetValue(variableAsset, out var go) && go != null)
            {
                var tmp = go.GetComponentInChildren<TextMeshProUGUI>(true);
                if (tmp != null) tmp.text = string.IsNullOrEmpty(variableAsset.name) ? variableAsset.variableId : variableAsset.name;
            }
        }
    }
}
