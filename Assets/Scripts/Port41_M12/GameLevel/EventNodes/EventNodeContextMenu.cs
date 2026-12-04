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
    public class EventNodeContextMenu : MonoBehaviour
    {
        private const float menuGap = 6;
        [Header("UI组件")]
        public RectTransform menuPanel;
        public GameObject categoryItemPrefab;
        [Header("功能按钮")]
        public Button copyNodeButton;
        public Button pasteNodeButton;
        public Button deleteNodeButton;
        public Button createGroupButton;
        public Button disbandGroupButton;
        public Button removeFromGroupButton;
        public Image copyNodeButtonImage;
        public Image pasteNodeButtonImage;
        public Image deleteNodeButtonImage;
        public Color disabledColor;
        public Color normalColor;
        [Header("设置")]
        public Color categoryColor;
        public Color categoryTextColor;
        public bool isVisible;
        private RuntimeEventNodeEditor editor;
        private bool menuStructureCreated;
        private bool isPortConnectionMode;
        private PortType connectionPortType;
        private bool connectionIsInput;
        private RuntimeNodeUI connectionSourceNodeUI;
        private PortDefinition connectionSourcePort;
        private string currentContextGroupId;
        private RuntimeNodeUI currentContextNodeUI;
        private Vector2 spawnPosition;
        private Vector2 menuOrigin;
        private readonly Dictionary<string, List<NodeTypeInfo>> categories = new Dictionary<string, List<NodeTypeInfo>>();
        private readonly Dictionary<string, Button> categoryButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, PortDefinition[]> inputs = new Dictionary<string, PortDefinition[]>();
        private readonly Dictionary<string, PortDefinition[]> outputs = new Dictionary<string, PortDefinition[]>();
        private readonly List<Button> nodeButtons = new List<Button>();
        private readonly List<NodeTypeInfo> shownNodes = new List<NodeTypeInfo>();
        private ScrollRect actionScroll;
        private ScrollRect categoryScroll;
        private ScrollRect nodeScroll;
        private TMP_Text emptyCategoryHint;
        private Canvas parentCanvas;
        private Vector2 layoutAreaSize;

        public static EventNodeContextMenu Instance { get; private set; }
        private Camera MenuCamera => parentCanvas != null ? parentCanvas.worldCamera : Camera.main;

        public EventNodeContextMenu()
        {
        }
        private IEnumerable<Button> ActionButtons()
        {
            if (copyNodeButton != null) yield return copyNodeButton;
            if (pasteNodeButton != null) yield return pasteNodeButton;
            if (deleteNodeButton != null) yield return deleteNodeButton;
            if (createGroupButton != null) yield return createGroupButton;
            if (disbandGroupButton != null) yield return disbandGroupButton;
            if (removeFromGroupButton != null) yield return removeFromGroupButton;
        }
        private void Awake()
        {
            Instance = this;
        }
        private void BeginShow(Vector2 localPosition)
        {
            InitializeMenuStructure();
            spawnPosition = localPosition;
            menuOrigin = localPosition;
            isVisible = true;
            if (menuPanel != null)
            {
                menuPanel.gameObject.SetActive(true);
                // The graph position determines placement. Keep the palette inside the page.
                menuPanel.anchorMin = menuPanel.anchorMax = menuPanel.pivot = new Vector2(0.5f, 0.5f);
                menuPanel.anchoredPosition = Vector2.zero;
                transform.SetAsLastSibling();
            }
        }
        private bool CanConnect(NodeTypeInfo info)
        {
            var cache = connectionIsInput ? outputs : inputs;
            if (!cache.TryGetValue(info.typeName, out var ports))
            {
                var node = NodeTypeRegistry.CreateNode(info.typeName);
                ports = connectionIsInput ? node?.GetOutputPorts() : node?.GetInputPorts();
                cache[info.typeName] = ports;
            }
            return ports != null && ports.Any(port => port != null && port.portType == connectionPortType);
        }
        public bool ContainsScreenPoint(Vector2 point)
        {
            if (menuPanel == null || !isVisible || !gameObject.activeInHierarchy) return false;
            if (RectTransformUtility.RectangleContainsScreenPoint(menuPanel, point, MenuCamera)) return true;
            foreach (var sr in new[] { actionScroll, categoryScroll, nodeScroll })
            {
                if (sr != null && sr.gameObject.activeInHierarchy && sr.transform is RectTransform rt && RectTransformUtility.RectangleContainsScreenPoint(rt, point, MenuCamera))
                    return true;
            }
            return false;
        }
        private void CreateGroup()
        {
            if (editor == null) { Hide(); return; }
            var selected = editor.GetSelectedNodes();
            if (selected != null && selected.Count > 0)
                editor.CreateGroup(selected);
            UpdateActionButtons();
            Hide();
        }
        private void CreateNode(string typeName)
        {
            if (editor != null && !string.IsNullOrEmpty(typeName))
            {
                var nodeUI = editor.AddNode(typeName, spawnPosition);
                if (isPortConnectionMode && nodeUI != null && connectionSourceNodeUI != null && connectionSourcePort != null)
                {
                    var ports = connectionIsInput ? nodeUI.Node?.GetOutputPorts() : nodeUI.Node?.GetInputPorts();
                    var match = ports?.FirstOrDefault(p => p != null && p.portType == connectionPortType);
                    if (match != null)
                    {
                        if (connectionIsInput) editor.ConnectNodes(nodeUI, match, connectionSourceNodeUI, connectionSourcePort);
                        else editor.ConnectNodes(connectionSourceNodeUI, connectionSourcePort, nodeUI, match);
                    }
                }
            }
            Hide();
        }
        private void DeleteSelectedNodes()
        {
            if (editor != null)
            {
                foreach (var n in editor.GetSelectedNodes().ToList())
                {
                    if (n?.Node != null) editor.DeleteNode(n.Node.nodeId);
                }
            }
            Hide();
        }
        private void DisbandGroup()
        {
            if (!string.IsNullOrEmpty(currentContextGroupId)) editor?.DeleteGroup(currentContextGroupId);
            Hide();
        }
        public void Hide()
        {
            isVisible = false;
            isPortConnectionMode = false;
            if (menuPanel != null) menuPanel.gameObject.SetActive(false);
        }
        private void InitializeLayout()
        {
            parentCanvas = GetComponentInParent<Canvas>();
            if (menuPanel == null) menuPanel = transform as RectTransform;
            categories.Clear();
            foreach (var cat in NodeTypeRegistry.GetAllCategories())
            {
                var list = NodeTypeRegistry.GetNodesByCategory(cat).Where(n => n != null).ToList();
                if (list.Count > 0) categories[cat] = list;
            }
        }
        public void InitializeMenuStructure()
        {
            if (menuStructureCreated) return;
            menuStructureCreated = true;
            InitializeLayout();
            if (menuPanel == null) return;
            if (menuPanel.TryGetComponent<LayoutGroup>(out var oldLayout)) oldLayout.enabled = false;
            if (menuPanel.TryGetComponent<ContentSizeFitter>(out var oldFitter)) oldFitter.enabled = false;
            if (transform is RectTransform root && root != menuPanel)
            {
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
                root.anchoredPosition = Vector2.zero;
            }
            menuPanel.sizeDelta = new Vector2(540f, 320f);
            actionScroll = MakeScroll(MakeRect(menuPanel, "操作"));
            categoryScroll = MakeScroll(MakeRect(menuPanel, "分类"));
            nodeScroll = MakeScroll(MakeRect(menuPanel, "节点"));
            if (copyNodeButton == null && menuPanel != null) copyNodeButton = MakeButton(actionScroll.content, "复制节点", () => { editor?.CopySelectedNodes(); Hide(); });
            if (pasteNodeButton == null && menuPanel != null) pasteNodeButton = MakeButton(actionScroll.content, "粘贴节点", () => { editor?.PasteNodes(); Hide(); });
            if (deleteNodeButton == null && menuPanel != null) deleteNodeButton = MakeButton(actionScroll.content, "删除节点", DeleteSelectedNodes);
            if (createGroupButton == null && menuPanel != null) createGroupButton = MakeButton(actionScroll.content, "创建分组", CreateGroup);
            if (disbandGroupButton == null && menuPanel != null) disbandGroupButton = MakeButton(actionScroll.content, "解散分组", DisbandGroup);
            if (removeFromGroupButton == null && menuPanel != null) removeFromGroupButton = MakeButton(actionScroll.content, "移出分组", RemoveFromGroup);
            Hide();
        }
        private void LateUpdate()
        {
            LayoutPanels();
        }
        private void LayoutPanels()
        {
            if (menuPanel == null || !isVisible) return;
            PlacePanel(actionScroll != null ? actionScroll.GetComponent<RectTransform>() : null, menuPanel, 0f, 0f);
            PlacePanel(categoryScroll != null ? categoryScroll.GetComponent<RectTransform>() : null, menuPanel, 180f, 0f);
            PlacePanel(nodeScroll != null ? nodeScroll.GetComponent<RectTransform>() : null, menuPanel, 360f, 0f);
        }
        private Button MakeButton(Transform parent, string text, Action clicked, bool node = false)
        {
            if (parent == null) return null;
            var rt = MakeRect(parent, $"MenuBtn_{text}");
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color32(55, 62, 74, 240);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => clicked?.Invoke());
            var label = EvolutionCardPanel.MakeRect("Label", rt);
            InGameHudControls.Stretch(label);
            label.offsetMin = new Vector2(8f, 0f);
            label.offsetMax = new Vector2(-6f, 0f);
            var lbl = EvolutionCardPanel.MakeText(label, text ?? string.Empty, 16f,
                categoryTextColor.a > 0f ? categoryTextColor : Color.white, TextAlignmentOptions.MidlineLeft);
            lbl.fontSizeMin = 12f;
            return btn;
        }
        private RectTransform MakeRect(Transform parent, string name)
        {
            var rt = EvolutionCardPanel.MakeRect(name, parent);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 42f;
            return rt;
        }
        private ScrollRect MakeScroll(RectTransform panel)
        {
            if (panel == null) return null;
            panel.anchorMin = panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 1f);
            if (!panel.TryGetComponent<Image>(out var img)) img = panel.gameObject.AddComponent<Image>();
            img.color = new Color32(28, 32, 40, 235);
            if (!panel.TryGetComponent<ScrollRect>(out var sr)) sr = panel.gameObject.AddComponent<ScrollRect>();
            panel.sizeDelta = new Vector2(176f, 320f);
            panel.gameObject.AddComponent<RectMask2D>();
            sr.horizontal = false;
            sr.viewport = panel;
            sr.content = MakeRect(panel, "Content");
            sr.content.anchorMin = new Vector2(0f, 1f);
            sr.content.anchorMax = sr.content.pivot = Vector2.one;
            sr.content.sizeDelta = sr.content.anchoredPosition = Vector2.zero;
            var layout = sr.content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childForceExpandHeight = false;
            layout.spacing = 3f;
            sr.content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return sr;
        }
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
        private void OnDisable()
        {
            Hide();
        }
        private void OpenCategories()
        {
            if (categoryScroll == null || categoryScroll.content == null) return;
            foreach (var cat in categories.Keys)
            {
                if (categoryButtons.ContainsKey(cat)) continue;
                var c = cat;
                var btn = MakeButton(categoryScroll.content, cat, () => OpenCategory(c));
                if (btn != null) categoryButtons[cat] = btn;
            }
            if (categories.Count > 0) OpenCategory(categories.Keys.First());
            LayoutPanels();
        }
        private void OpenCategory(string category)
        {
            foreach (var b in nodeButtons) if (b != null) Destroy(b.gameObject);
            nodeButtons.Clear();
            shownNodes.Clear();
            if (nodeScroll?.content == null || !categories.TryGetValue(category, out var list)) return;
            foreach (var info in list)
            {
                if (info == null || (isPortConnectionMode && !CanConnect(info))) continue;
                shownNodes.Add(info);
                var t = info.typeName;
                var btn = MakeButton(nodeScroll.content, string.IsNullOrEmpty(info.displayName) ? t : info.displayName, () => CreateNode(t), true);
                if (btn != null) nodeButtons.Add(btn);
            }
            LayoutPanels();
        }
        private static void PlacePanel(RectTransform panel, RectTransform area, float x, float y)
        {
            if (panel == null) return;
            panel.anchorMin = panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 1f);
            panel.anchoredPosition = new Vector2(x, y);
        }
        private void RemoveFromGroup()
        {
            if (editor == null) { Hide(); return; }
            if (currentContextNodeUI != null) editor.RemoveNodeFromGroup(currentContextNodeUI);
            foreach (var n in editor.GetSelectedNodes().ToArray())
                if (n != null) editor.RemoveNodeFromGroup(n);
            Hide();
        }
        public void SetEditor(RuntimeEventNodeEditor target)
        {
            editor = target;
            InitializeMenuStructure();
        }
        public void Show(Vector2 localPosition)
        {
            BeginShow(localPosition);
            isVisible = true;
            if (menuPanel != null) menuPanel.gameObject.SetActive(true);
            OpenCategories();
            UpdateActionButtons();
            LayoutPanels();
        }
        public void ShowFilteredMenu(Vector2 localPosition, PortType portType, bool isInput, RuntimeNodeUI sourceNodeUI, PortDefinition sourcePort, Vector2 dragEndScreenPos)
        {
            BeginShow(localPosition);
            isPortConnectionMode = true;
            connectionPortType = portType;
            connectionIsInput = isInput;
            connectionSourceNodeUI = sourceNodeUI;
            connectionSourcePort = sourcePort;
            isVisible = true;
            if (menuPanel != null) menuPanel.gameObject.SetActive(true);
            OpenCategories();
            LayoutPanels();
        }
        public void ShowGroupContextMenu(Vector2 localPosition, string groupId)
        {
            BeginShow(localPosition);
            currentContextGroupId = groupId;
            isVisible = true;
            if (menuPanel != null) menuPanel.gameObject.SetActive(true);
            UpdateActionButtons();
            LayoutPanels();
        }
        public void ShowMultiSelectContextMenu(Vector2 localPosition)
        {
            Show(localPosition);
        }
        public void ShowNodeInGroupContextMenu(Vector2 localPosition, RuntimeNodeUI nodeUI)
        {
            currentContextNodeUI = nodeUI;
            Show(localPosition);
        }
        private float SizePanel(ScrollRect scroll, float width, float maxHeight)
        {
            if (scroll == null) return 0f;
            float h = Mathf.Min(maxHeight, (scroll.content != null ? scroll.content.childCount : 0) * 34f + 12f);
            if (scroll.transform is RectTransform rt) rt.sizeDelta = new Vector2(width, h);
            return h;
        }
        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            if (rect == null) return;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        private void Update()
        {
            if (isVisible && Input.GetMouseButtonDown(0) && !ContainsScreenPoint(Input.mousePosition))
                Hide();
        }
        private void UpdateActionButtons()
        {
            bool hasSel = editor != null && editor.HasSelectedNodes();
            bool hasClip = editor != null && editor.HasClipboardContent();
            if (copyNodeButton != null) copyNodeButton.interactable = hasSel;
            if (deleteNodeButton != null) deleteNodeButton.interactable = hasSel;
            if (pasteNodeButton != null) pasteNodeButton.interactable = hasClip;
            if (createGroupButton != null) createGroupButton.interactable = hasSel;
            if (disbandGroupButton != null) disbandGroupButton.interactable = !string.IsNullOrEmpty(currentContextGroupId);
            if (removeFromGroupButton != null) removeFromGroupButton.interactable = currentContextNodeUI != null && currentContextNodeUI.group != null;
        }
        public void UpdateGroupButtonState()
        {
            bool hasSel = editor != null && editor.GetSelectedNodes().Count > 0;
            if (createGroupButton != null) createGroupButton.gameObject.SetActive(hasSel);
            if (disbandGroupButton != null) disbandGroupButton.gameObject.SetActive(!string.IsNullOrEmpty(currentContextGroupId));
            if (removeFromGroupButton != null) removeFromGroupButton.gameObject.SetActive(currentContextNodeUI != null);
            LayoutPanels();
        }
    }
}
