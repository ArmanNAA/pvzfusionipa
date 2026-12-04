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
    public class NodeInfoPanel : MonoBehaviour
    {
        private TMP_InputField stringEditContainer;
        private TheButton listEditButton;
        [Header("UI组件")]
        [SerializeField]
        private GameObject panel;
        [SerializeField]
        private TextMeshProUGUI titleText;
        [SerializeField]
        private TextMeshProUGUI descriptionText;
        [SerializeField]
        private ScrollRect descriptionScroll;
        [Header("变量编辑组件")]
        [SerializeField]
        private GameObject variableEditPanel;
        [SerializeField]
        private TextMeshProUGUI variableNameText;
        [SerializeField]
        private TMP_InputField nameEditContainer;
        [SerializeField]
        private TMP_InputField intEditContainer;
        [SerializeField]
        private TMP_InputField floatEditContainer;
        [SerializeField]
        private Toggle boolEditContainer;
        [SerializeField]
        private TheButton actionButton;

        public NodeInfoPanel()
        {
        }
        private void HideAllEditors()
        {
            if (nameEditContainer != null) nameEditContainer.gameObject.SetActive(false);
            if (intEditContainer != null) intEditContainer.gameObject.SetActive(false);
            if (floatEditContainer != null) floatEditContainer.gameObject.SetActive(false);
            if (boolEditContainer != null) boolEditContainer.gameObject.SetActive(false);
            if (stringEditContainer != null) stringEditContainer.gameObject.SetActive(false);
            if (listEditButton != null) listEditButton.gameObject.SetActive(false);
            if (actionButton != null) actionButton.gameObject.SetActive(false);
        }
        public void HidePanel()
        {
            HideAllEditors();
            HideVariableEditor();
            if (titleText != null) titleText.text = "先选中一个节点";
            if (descriptionText != null) descriptionText.text = "点击画布上的节点，查看用途。\n第一次制作？打开右上角“制作指南”。";
            ResetDescriptionScroll();
        }
        private void HideVariableEditor()
        {
            if (variableEditPanel != null) variableEditPanel.SetActive(false);
        }
        private void ResetDescriptionScroll()
        {
            if (descriptionScroll != null) descriptionScroll.verticalNormalizedPosition = 1f;
        }
        private void ShowBoolAssetEditor(BoolVariableAsset boolVar)
        {
            HideAllEditors();
            if (boolEditContainer == null || boolVar == null) return;
            boolEditContainer.gameObject.SetActive(true);
            boolEditContainer.SetIsOnWithoutNotify(boolVar.value);
            boolEditContainer.onValueChanged.RemoveAllListeners();
            boolEditContainer.onValueChanged.AddListener(v => boolVar.value = v);
        }
        private void ShowDefaultInfo(EventNodeBase node)
        {
            if (titleText != null) titleText.text = EventNodeHelp.Title(node);
            if (descriptionText != null) descriptionText.text = EventNodeHelp.Details(node, node?.OwnerGraph);
            ResetDescriptionScroll();
        }
        private void ShowEditingPanel()
        {
            if (panel != null) panel.SetActive(true);
        }
        private void ShowFloatAssetEditor(FloatVariableAsset floatVar)
        {
            HideAllEditors();
            if (floatEditContainer == null || floatVar == null) return;
            floatEditContainer.gameObject.SetActive(true);
            floatEditContainer.SetTextWithoutNotify(floatVar.value.ToString("0.##"));
            floatEditContainer.onEndEdit.RemoveAllListeners();
            floatEditContainer.onEndEdit.AddListener(s => { if (float.TryParse(s, out float v)) floatVar.value = v; });
        }
        public void ShowGroupInfo(NodeGroup group)
        {
            if (group == null) { HidePanel(); return; }
            ShowEditingPanel();
            HideVariableEditor();
            if (titleText != null) titleText.text = string.IsNullOrEmpty(group.title) ? "分组" : group.title;
            if (descriptionText != null) descriptionText.text = $"节点数: {group.nodeIds?.Count ?? 0}";
            ShowGroupTitleEditor(group);
        }
        private void ShowGroupTitleEditor(NodeGroup group)
        {
            HideAllEditors();
            if (nameEditContainer == null || group == null) return;
            if (variableEditPanel != null) variableEditPanel.SetActive(true);
            nameEditContainer.gameObject.SetActive(true);
            nameEditContainer.SetTextWithoutNotify(group.title ?? string.Empty);
            nameEditContainer.onEndEdit.RemoveAllListeners();
            nameEditContainer.onEndEdit.AddListener(value =>
            {
                group.title = value;
                if (titleText != null) titleText.text = string.IsNullOrEmpty(value) ? "分组" : value;
                var editor = RuntimeEventNodeEditor.Instance;
                if (editor != null && editor.nodeInfoPanel == this && group.groupId != null
                    && editor.groupUIs.TryGetValue(group.groupId, out var groupUI))
                    groupUI?.UpdateTitle(value);
            });
        }
        private void ShowIntAssetEditor(IntVariableAsset intVar)
        {
            HideAllEditors();
            if (intEditContainer == null || intVar == null) return;
            intEditContainer.gameObject.SetActive(true);
            intEditContainer.SetTextWithoutNotify(intVar.value.ToString());
            intEditContainer.onEndEdit.RemoveAllListeners();
            intEditContainer.onEndEdit.AddListener(s => { if (int.TryParse(s, out int v)) intVar.value = v; });
        }
        private void ShowListAssetEditor(ListVariableAsset asset)
        {
            HideAllEditors();
            if (actionButton == null || asset == null) return;
            actionButton.gameObject.SetActive(true);
            actionButton.theEvent ??= new UnityEvent();
            actionButton.theEvent.RemoveAllListeners();
            actionButton.theEvent.AddListener(() => EventDataEditorWindow.ShowList(transform.parent, null, asset, null));
        }
        private void ShowNameEditor(VariableAsset asset)
        {
            if (nameEditContainer == null || asset == null) return;
            nameEditContainer.gameObject.SetActive(true);
            nameEditContainer.SetTextWithoutNotify(asset.name ?? string.Empty);
            nameEditContainer.onEndEdit.RemoveAllListeners();
            nameEditContainer.onEndEdit.AddListener(s =>
            {
                asset.name = s;
                if (variableNameText != null) variableNameText.text = s;
            });
        }
        public void ShowNodeInfo(EventNodeBase node)
        {
            ShowEditingPanel();
            HideVariableEditor();
            ShowDefaultInfo(node);
        }
        private void ShowStringAssetEditor(StringVariableAsset asset)
        {
            HideAllEditors();
            if (nameEditContainer == null || asset == null) return;
            if (stringEditContainer == null)
            {
                stringEditContainer = Instantiate(nameEditContainer, nameEditContainer.transform.parent, false);
                stringEditContainer.name = "StringEdit";
                stringEditContainer.contentType = TMP_InputField.ContentType.Standard;
                var label = stringEditContainer.transform.Find("Label")?.GetComponent<TMP_Text>();
                if (label != null) label.text = "初始值 · 字符串";
            }
            stringEditContainer.gameObject.SetActive(true);
            stringEditContainer.SetTextWithoutNotify(asset.value ?? string.Empty);
            stringEditContainer.onEndEdit.RemoveAllListeners();
            stringEditContainer.onEndEdit.AddListener(value => asset.value = value);
        }
        public void ShowVariableAssetEditor(VariableAsset asset)
        {
            if (asset == null) { HidePanel(); return; }
            ShowEditingPanel();
            if (variableEditPanel != null) variableEditPanel.SetActive(true);
            UpdateVariableAssetEditor(asset);
            ResetDescriptionScroll();
        }
        private void Start()
        {
            HidePanel();
        }
        private void UpdatePanelContent(NodeTypeInfo nodeInfo, EventNodeBase node)
        {
            if (titleText != null) titleText.text = nodeInfo != null ? nodeInfo.displayName : EventNodeHelp.Title(node);
            if (descriptionText != null) descriptionText.text = EventNodeHelp.Details(node, node?.OwnerGraph);
            ResetDescriptionScroll();
        }
        private void UpdateVariableAssetEditor(VariableAsset asset)
        {
            HideAllEditors();
            if (asset == null) return;
            if (variableEditPanel != null) variableEditPanel.SetActive(true);
            if (variableNameText != null) variableNameText.text = asset.name ?? asset.variableId;
            if (asset is BoolVariableAsset bv) ShowBoolAssetEditor(bv);
            else if (asset is IntVariableAsset iv) ShowIntAssetEditor(iv);
            else if (asset is FloatVariableAsset fv) ShowFloatAssetEditor(fv);
            else if (asset is StringVariableAsset sv) ShowStringAssetEditor(sv);
            else if (asset is ListVariableAsset lv) ShowListAssetEditor(lv);
            ShowNameEditor(asset);
        }
    }
}
