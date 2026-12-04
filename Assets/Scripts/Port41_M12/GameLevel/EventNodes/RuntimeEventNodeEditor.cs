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
    public class RuntimeEventNodeEditor : MonoBehaviour
    {
        public class PortData
        {
        public string nodeId;
        public string portName;
        public PortType portType;
        public bool isInput;
        public RuntimeNodeUI nodeUI;
        
        public PortData() { }
        
        }

        public static RuntimeEventNodeEditor Instance;
        [Header("UI容器")]
        public RectTransform nodeContainer;
        public RectTransform connectionContainer;
        [Header("其他面板")]
        public NodeInfoPanel nodeInfoPanel;
        public AttributePanel attributePanel;
        public EventNodeCanvas canvas;
        [Header("节点搜索")]
        public TMP_InputField nodeIdSearchInput;
        [Header("预制体")]
        public GameObject nodePrefab;
        public GameObject portPrefab;
        [Header("数据")]
        public EventNodeGraph graph;
        public Dictionary<string, RuntimeNodeUI> nodeUIs = new Dictionary<string, RuntimeNodeUI>();
        public readonly List<ConnectionLine> connectionLines = new List<ConnectionLine>();
        private ConnectionLine tempConnectionLine;
        private PortData draggingPort;
        private Vector2 dragOffset;
        [Header("选中的线")]
        public ConnectionLine selectedLine;
        [Header("多选的节点")]
        public bool isDraggingMultiple;
        public List<RuntimeNodeUI> selectedNodes = new List<RuntimeNodeUI>();
        public Dictionary<RuntimeNodeUI, Vector2> draggedNodesInitialPositions = new Dictionary<RuntimeNodeUI, Vector2>();
        [Header("剪贴板")]
        private readonly List<EventNodeBase> clipboardNodes = new List<EventNodeBase>();
        private readonly List<NodeConnection> clipboardConnections = new List<NodeConnection>();
        [Header("分组")]
        public GameObject groupPrefab;
        public RectTransform groupContainer;
        public Dictionary<string, NodeGroupUI> groupUIs = new Dictionary<string, NodeGroupUI>();
        public Action<EventNodeGraph> GraphChanged;
        private readonly List<string> history = new List<string>();
        private int historyIndex;
        private float nextHistoryTime;
        private RectTransform workbench;
        private RectTransform toolWindow;
        private TextMeshProUGUI statusText;
        private RuntimeNodeUI controlTemplate;
        private const int MaxHistoryEntries = 60;
        private string DraftFile
        {
            get
            {
                using var sha = System.Security.Cryptography.SHA256.Create();
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(graph.graphId));
                return "EventNodesDraft_" + BitConverter.ToString(bytes).Replace("-", string.Empty) + ".json";
            }
        }
        private string workbenchMessage;

        internal bool ToolWindowVisible => (workbench != null && workbench.gameObject.activeSelf)
            || (toolWindow != null && toolWindow.gameObject.activeSelf);
        public int UndoCount => Math.Max(0, historyIndex);
        public Bounds WorldBounds { get; set; }

        public RuntimeEventNodeEditor()
        {
        }
        public RuntimeNodeUI AddNode(string nodeType, Vector2 position)
        {
            var node = NodeTypeRegistry.CreateNode(nodeType);
            if (node == null) return null;
            graph ??= new EventNodeGraph();
            node.position = position;
            node.InitializeConnections(graph);
            graph.nodes.Add(node);
            graph.InvalidateConnections();
            var ui = CreateNodeUI(node);
            GraphChanged?.Invoke(graph);
            CaptureHistory();
            return ui;
        }
        public void AddNodeToGroup(RuntimeNodeUI nodeUI, NodeGroupUI groupUI)
        {
            if (nodeUI?.Node == null || groupUI?.Group == null || graph == null) return;
            var previousGroup = nodeUI.group;
            graph.AddNodeToGroup(nodeUI.Node.nodeId, groupUI.Group.groupId);
            nodeUI.group = groupUI;
            nodeUI.UpdateVisable();
            if (previousGroup != null && previousGroup != groupUI) previousGroup.UpdateBounds();
            groupUI.UpdateBounds();
            CaptureHistory();
        }
        private void ApplyHistory(int index)
        {
            if (index < 0 || index >= history.Count || index == historyIndex) return;
            var restored = JsonUtility.FromJson<EventNodeGraph>(history[index]);
            if (restored?.nodes == null || restored.nodes.Any(node => node == null))
            {
                ShowWorkbenchMessage("无法恢复编辑记录。");
                return;
            }

            graph = restored;
            historyIndex = index;
            ReloadGraphView();
            GraphChanged?.Invoke(graph);
            SaveDraft();
        }
        private bool ArePortTypesCompatible(PortType sourceType, PortType targetType)
        {
            return sourceType == targetType;
        }
        private void Awake()
        {
            Instance = this;
        }
        public void CaptureHistory()
        {
            if (graph == null) return;
            string snapshot = JsonUtility.ToJson(graph);
            if (history.Count > 0 && history[historyIndex] == snapshot) return;
            if (historyIndex + 1 < history.Count)
                history.RemoveRange(historyIndex + 1, history.Count - historyIndex - 1);
            history.Add(snapshot);
            if (history.Count > MaxHistoryEntries) history.RemoveAt(0);
            historyIndex = history.Count - 1;
            SaveDraft();
        }
        private void ClearEditor()
        {
            foreach (var l in connectionLines) if (l != null) Destroy(l.gameObject);
            connectionLines.Clear();
            foreach (var kv in nodeUIs) if (kv.Value != null) Destroy(kv.Value.gameObject);
            nodeUIs.Clear();
            foreach (var kv in groupUIs) if (kv.Value != null) Destroy(kv.Value.gameObject);
            groupUIs.Clear();
            selectedNodes.Clear();
            draggedNodesInitialPositions.Clear();
            isDraggingMultiple = false;
            selectedLine = null;
            DestroyTempConnectionLine();
        }
        private EventNodeBase CloneNode(EventNodeBase source)
        {
            return source == null ? null : JsonUtility.FromJson(JsonUtility.ToJson(source), source.GetType()) as EventNodeBase;
        }
        private void CloseToolWindow()
        {
            if (toolWindow != null) toolWindow.gameObject.SetActive(false);
            if (workbench != null)
            {
                workbench.gameObject.SetActive(false);
                Destroy(workbench.gameObject);
                workbench = null;
            }
        }
        private void ConfirmRestoreDraft()
        {
            if (graph == null) return;
            var draft = EvolutionSaveProfiles.Current.LegacySaves().Load<EventNodeGraph>(DraftFile, out var source);
            if (draft != null && (source == JsonSaveSource.Primary || source == JsonSaveSource.Backup))
            {
                Initialize(draft);
                GraphChanged?.Invoke(graph);
            }
            else ShowWorkbenchMessage("此关卡没有恢复草稿。");
        }
        public void ConnectNodes(RuntimeNodeUI sourceNodeUI, PortDefinition sourcePort, RuntimeNodeUI targetNodeUI, PortDefinition targetPort)
        {
            if (graph == null || sourceNodeUI?.Node == null || targetNodeUI?.Node == null || sourcePort == null || targetPort == null) return;
            if (sourceNodeUI.Editor != this || targetNodeUI.Editor != this
                || sourcePort.direction != PortDirection.Output || targetPort.direction != PortDirection.Input
                || !ArePortTypesCompatible(sourcePort.portType, targetPort.portType))
                return;

            string fromId = sourceNodeUI.Node.nodeId;
            string toId = targetNodeUI.Node.nodeId;
            string error = EventNodeGraphValidator.CheckConnection(graph, fromId, sourcePort.portName, toId, targetPort.portName);
            if (!string.IsNullOrEmpty(error))
            {
                ShowWorkbenchMessage(error);
                return;
            }
            if (graph.connections.Any(edge => edge != null && edge.sourceNodeId == fromId && edge.targetNodeId == toId
                && sourcePort.Matches(edge.sourcePortName) && targetPort.Matches(edge.targetPortName))) return;
            graph.Connect(fromId, sourcePort.portName, toId, targetPort.portName);
            for (int i = connectionLines.Count - 1; i >= 0; i--)
            {
                var line = connectionLines[i];
                if (line == null || line.Connection == null || line.Connection.targetNodeId != toId ||
                    !targetPort.Matches(line.Connection.targetPortName) || graph.connections.Contains(line.Connection)) continue;
                if (selectedLine == line) selectedLine = null;
                connectionLines.RemoveAt(i);
                Destroy(line.gameObject);
            }
            CreateConnectionUI(graph.connections[graph.connections.Count - 1]);
            GraphChanged?.Invoke(graph);
            CaptureHistory();
        }
        public void CopySelectedNodes()
        {
            clipboardNodes.Clear();
            clipboardConnections.Clear();
            var ids = new HashSet<string>();
            foreach (var ui in selectedNodes)
            {
                if (ui?.Node != null)
                {
                    var clone = CloneNode(ui.Node);
                    if (clone == null) continue;
                    clipboardNodes.Add(clone);
                    ids.Add(ui.Node.nodeId);
                }
            }
            if (graph?.connections != null)
            {
                foreach (var c in graph.connections)
                {
                    if (c != null && ids.Contains(c.sourceNodeId) && ids.Contains(c.targetNodeId))
                        clipboardConnections.Add(new NodeConnection(c.sourceNodeId, c.sourcePortName, c.targetNodeId, c.targetPortName));
                }
            }
        }
        private void CreateConnectionUI(NodeConnection connection)
        {
            if (connection == null || connectionContainer == null) return;
            var go = new GameObject($"Conn_{connection.sourceNodeId}_{connection.targetNodeId}", typeof(RectTransform), typeof(ConnectionLine));
            go.transform.SetParent(connectionContainer, false);
            var line = go.GetComponent<ConnectionLine>();
            line.Initialize(connection, this);
            connectionLines.Add(line);
        }
        public NodeGroupUI CreateGroup(List<RuntimeNodeUI> nodes, string title = "新分组")
        {
            if (graph == null) return null;
            var ids = nodes?.Where(n => n?.Node != null).Select(n => n.Node.nodeId).ToList() ?? new List<string>();
            var g = graph.CreateGroup(ids, title);
            var ui = CreateGroupUI(g);
            CaptureHistory();
            return ui;
        }
        private NodeGroupUI CreateGroupUI(NodeGroup group)
        {
            if (group == null || groupPrefab == null || groupContainer == null) return null;
            var go = Instantiate(groupPrefab, groupContainer, false);
            go.SetActive(true);
            var ui = go.GetComponent<NodeGroupUI>();
            if (ui == null)
            {
                ui = go.AddComponent<NodeGroupUI>();
            }
            ui.Initialize(group, this);
            groupUIs[group.groupId] = ui;
            foreach (string id in group.nodeIds)
            {
                var node = GetNodeUI(id);
                if (node == null) continue;
                var previousGroup = node.group;
                node.group = ui;
                node.UpdateVisable();
                if (previousGroup != null && previousGroup != ui) previousGroup.UpdateBounds();
            }
            return ui;
        }
        public void CreateNodeByType(string nodeTypeName, Vector2 position)
        {
            AddNode(nodeTypeName, position);
        }
        private RuntimeNodeUI CreateNodeUI(EventNodeBase node)
        {
            if (node == null || nodePrefab == null || nodeContainer == null) return null;
            var go = Instantiate(nodePrefab, nodeContainer, false);
            go.SetActive(true);
            var ui = go.GetComponent<RuntimeNodeUI>();
            if (ui == null)
            {
                ui = go.AddComponent<RuntimeNodeUI>();
            }
            ui.Initialize(node, this);
            nodeUIs[node.nodeId] = ui;
            return ui;
        }
        private void CreateTempConnectionLine()
        {
            if (connectionContainer == null) return;
            var go = new GameObject("TempConnectionLine", typeof(RectTransform), typeof(ConnectionLine));
            go.transform.SetParent(connectionContainer, false);
            tempConnectionLine = go.GetComponent<ConnectionLine>();
            tempConnectionLine.Editor = this;
            tempConnectionLine.IsTempLine = true;
            tempConnectionLine.raycastTarget = false;
            tempConnectionLine.SetSourcePort(draggingPort.nodeUI.GetPortUI(draggingPort.portName, draggingPort.isInput));
        }
        public void DeleteGroup(string groupId)
        {
            if (string.IsNullOrEmpty(groupId)) return;
            graph?.RemoveGroup(groupId);
            if (groupUIs.TryGetValue(groupId, out var ui) && ui != null)
            {
                foreach (string id in ui.Group.nodeIds)
                {
                    var node = GetNodeUI(id);
                    if (node == null || node.group != ui) continue;
                    node.group = null;
                    node.UpdateVisable();
                }
                Destroy(ui.gameObject);
            }
            groupUIs.Remove(groupId);
            UpdateConnectionPositions();
            CaptureHistory();
        }
        public void DeleteNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return;
            DeleteNodeConnections(nodeId);
            graph?.RemoveNode(nodeId);
            if (nodeUIs.TryGetValue(nodeId, out var ui) && ui != null)
            {
                selectedNodes.Remove(ui);
                ui.group?.UpdateBounds();
                Destroy(ui.gameObject);
            }
            nodeUIs.Remove(nodeId);
            GraphChanged?.Invoke(graph);
            CaptureHistory();
        }
        public void DeleteNodeConnections(string nodeId)
        {
            for (int i = connectionLines.Count - 1; i >= 0; i--)
            {
                var line = connectionLines[i];
                if (line?.Connection != null && (line.Connection.sourceNodeId == nodeId || line.Connection.targetNodeId == nodeId))
                {
                    if (selectedLine == line) selectedLine = null;
                    Destroy(line.gameObject);
                    connectionLines.RemoveAt(i);
                }
            }
        }
        public void DeselectAllNodes()
        {
            foreach (var n in selectedNodes)
            {
                if (n != null) n.IsSelected = false;
            }
            selectedNodes.Clear();
        }
        public void DestroyTempConnectionLine()
        {
            draggingPort = null;
            if (tempConnectionLine != null)
            {
                Destroy(tempConnectionLine.gameObject);
                tempConnectionLine = null;
            }
        }
        public void EndPortDrop(RuntimeNodeUI targetNodeUI, PortDefinition targetPort, bool isInput)
        {
            if (draggingPort != null && targetNodeUI != null && targetPort != null && draggingPort.isInput != isInput)
            {
                if (draggingPort.isInput) ConnectNodes(targetNodeUI, targetPort, draggingPort.nodeUI, new PortDefinition(draggingPort.portName, draggingPort.portType, PortDirection.Input));
                else ConnectNodes(draggingPort.nodeUI, new PortDefinition(draggingPort.portName, draggingPort.portType, PortDirection.Output), targetNodeUI, targetPort);
            }
            DestroyTempConnectionLine();
        }
        private void FrameNodes(IEnumerable<RuntimeNodeUI> nodes)
        {
            if (canvas == null || canvas.targetTransform == null) return;
            var target = canvas.targetTransform;
            var transforms = nodes.Where(node => node != null && node.RectTransform != null)
                .Select(node => node.RectTransform).ToArray();
            if (transforms.Length == 0) return;
            Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (var rect in transforms)
            {
                Vector2 center = target.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
                minimum = Vector2.Min(minimum, center);
                maximum = Vector2.Max(maximum, center);
            }
            Vector2 centerToFrame = (minimum + maximum) * 0.5f;
            canvas.panOffset = -Vector2.Scale(centerToFrame, target.localScale);
            canvas.UpdatePan();
            UpdateConnectionPositions();
        }
        public RuntimeNodeUI GetFirstSelectedNode() => selectedNodes.FirstOrDefault(n => n != null);
        public RuntimeNodeUI GetLatestNodeUI() => nodeUIs.Values.LastOrDefault(n => n != null);
        public NodeGroupUI GetNodeGroup(RuntimeNodeUI nodeUI) => nodeUI?.group;
        public RuntimeNodeUI GetNodeUI(string nodeId) => !string.IsNullOrEmpty(nodeId) && nodeUIs.TryGetValue(nodeId, out var ui) ? ui : null;
        public List<RuntimeNodeUI> GetSelectedNodes() => selectedNodes.Where(n => n != null).ToList();
        public bool HasClipboardContent() => clipboardNodes.Count > 0;
        public bool HasSelectedNodes() => selectedNodes.Count > 0;
        public void Initialize(EventNodeGraph nodeGraph)
        {
            graph = nodeGraph ?? EventNodeGraph.CreateCurrent();
            if (string.IsNullOrWhiteSpace(graph.graphId)) graph.graphId = Guid.NewGuid().ToString("N");
            history.Clear();
            historyIndex = 0;
            ReloadGraphView();
            history.Add(JsonUtility.ToJson(graph));
        }
        private void InitializeWorkbench()
        {
            if (controlTemplate == null && nodePrefab != null)
                controlTemplate = nodePrefab.GetComponent<RuntimeNodeUI>();
            CreatorHelpWindow.AddGuideButton(transform, controlTemplate);
            if (transform.Find("CreatorTemplateBtn") == null)
            {
                var button = EvolutionCardPanel.MakeRect("CreatorTemplateBtn", transform);
                button.anchorMin = button.anchorMax = new Vector2(1f, 1f);
                button.anchoredPosition = new Vector2(-254f, -32f);
                button.sizeDelta = new Vector2(152f, 40f);
                EvolutionCardPanel.StyleButton(button.gameObject.AddComponent<Button>(), "添加规则模板", ShowTemplates);
            }
            if (transform.Find("GraphActions") == null)
            {
                var button = EvolutionCardPanel.MakeRect("GraphActions", transform);
                button.anchorMin = button.anchorMax = new Vector2(1f, 1f);
                button.anchoredPosition = new Vector2(-402f, -32f);
                button.sizeDelta = new Vector2(126f, 40f);
                EvolutionCardPanel.StyleButton(button.gameObject.AddComponent<Button>(), "编辑工具", ShowMoreTools);
            }
            SetupNodeIdSearchInput();
        }
        private void InsertTemplate(EventNodeGraph template)
        {
            if (graph == null || template?.nodes == null || template.nodes.Count == 0) return;
            try
            {
                template.BuildCache();
                if (EventNodeGraphValidator.Validate(template).Any(issue => issue.error))
                {
                    ShowWorkbenchMessage("模板包含无效连线。");
                    return;
                }

                var candidate = graph.Copy();
                if (candidate?.nodes == null || candidate.nodes.Count != graph.nodes.Count
                    || candidate.nodes.Any(node => node == null))
                    throw new System.IO.InvalidDataException("无法恢复当前编辑记录。");

                var added = EventNodeTemplates.Insert(candidate, template, new Vector2(40f, -40f));
                CaptureHistory();
                graph = candidate;
                ReloadGraphView();
                var inserted = added.Select(GetNodeUI).Where(node => node != null).ToArray();
                foreach (var node in inserted) SelectNode(node, true);
                FrameNodes(inserted);
                GraphChanged?.Invoke(graph);
                CaptureHistory();
                CloseToolWindow();
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException
                || ex is System.IO.InvalidDataException)
            {
                ShowWorkbenchMessage(ex.Message);
            }
        }
        private bool IsEditingText()
        {
            var obj = EventSystem.current?.currentSelectedGameObject;
            return obj != null && obj.GetComponent<TMP_InputField>() != null;
        }
        public void JumpToNode(RuntimeNodeUI nodeUI)
        {
            if (nodeUI == null) return;
            if (nodeUI.group?.Group != null && nodeUI.group.Group.isFolded)
                nodeUI.group.ToggleFold();
            SelectNode(nodeUI);
            FrameNodes(new[] { nodeUI });
        }
        public void JumpToNodeById(string nodeId)
        {
            var nui = GetNodeUI(nodeId);
            if (nui != null) JumpToNode(nui);
        }
        private void LateUpdate()
        {
            if (Time.unscaledTime >= nextHistoryTime)
            {
                nextHistoryTime = Time.unscaledTime + 10f;
                CaptureHistory();
            }
            foreach (var l in connectionLines) l?.OnUpdate();
            tempConnectionLine?.OnUpdate();
        }
        private void LoadGraph()
        {
            if (graph == null) return;
            graph.PrepareConnections();
            foreach (var n in graph.nodes) if (n != null) CreateNodeUI(n);
            foreach (var g in graph.groups) if (g != null) CreateGroupUI(g);
            foreach (var c in graph.connections) if (c != null) CreateConnectionUI(c);
            attributePanel?.SetGraph(graph);
        }
        private void MakeButton(Transform parent, string text, float x, float y, float width, Action clicked)
        {
            if (parent == null) return;
            var rt = EvolutionCardPanel.MakeRect($"EdBtn_{text}", parent);
            Place(rt, x, y, width, 32f);
            EvolutionCardPanel.StyleButton(rt.gameObject.AddComponent<Button>(), text, clicked);
        }
        private TMP_InputField MakeInput(Transform parent, string value, float x, float y, float width)
        {
            if (parent == null) return null;
            var rt = EvolutionCardPanel.MakeRect("EdInput", parent);
            Place(rt, x, y, width, 32f);
            rt.gameObject.AddComponent<Image>().color = new Color32(28, 32, 40, 255);
            var inp = rt.gameObject.AddComponent<TMP_InputField>();
            var text = EvolutionCardPanel.MakeRect("Value", rt);
            InGameHudControls.Stretch(text);
            inp.textViewport = rt;
            inp.textComponent = EvolutionCardPanel.MakeText(text, value ?? string.Empty, 16f, Color.white, TextAlignmentOptions.MidlineLeft);
            inp.SetTextWithoutNotify(value ?? string.Empty);
            return inp;
        }
        private RectTransform MakePanel(Transform parent, string name, float width, float height)
        {
            var rt = EvolutionCardPanel.MakeRect(name, parent);
            rt.sizeDelta = new Vector2(width, height);
            rt.gameObject.AddComponent<Image>().color = new Color32(36, 40, 50, 240);
            return rt;
        }
        private TextMeshProUGUI MakeText(Transform parent, string text, float x, float y, float width, float height, float size = 19)
        {
            var rt = EvolutionCardPanel.MakeRect("EdText", parent);
            Place(rt, x, y, width, height);
            return EvolutionCardPanel.MakeText(rt, text ?? string.Empty, size, Color.white, TextAlignmentOptions.MidlineLeft);
        }
        private void OnDisable()
        {
            CloseToolWindow();
            DestroyTempConnectionLine();
            if (nodeIdSearchInput != null)
                nodeIdSearchInput.onSubmit.RemoveListener(OnNodeIdSearchInput);
            CaptureHistory();
        }
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
        private void OnEnable()
        {
            InitializeWorkbench();
        }
        public void OnNodeIdSearchInput(string nodeId)
        {
            if (!string.IsNullOrEmpty(nodeId)) JumpToNodeById(nodeId.Trim());
        }
        private RectTransform OpenToolWindow(string title)
        {
            CloseToolWindow();
            workbench = EvolutionCardPanel.MakeRect("GraphTools", transform);
            InGameHudControls.Stretch(workbench);
            workbench.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            var panel = MakePanel(workbench, "Panel", 660f, 340f);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            MakeText(panel, title, 16f, -10f, 510f, 36f);
            MakeButton(panel, "关闭", 540f, -12f, 100f, CloseToolWindow);
            return panel;
        }
        public void PasteNodes()
        {
            if (graph == null || clipboardNodes.Count == 0) return;
            var copies = new List<EventNodeBase>();
            var idMap = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var node in clipboardNodes)
            {
                var copy = CloneNode(node);
                if (copy == null) return;
                copy.nodeId = Guid.NewGuid().ToString("N");
                copy.position += new Vector2(40f, -40f);
                idMap[node.nodeId] = copy.nodeId;
                copies.Add(copy);
            }

            graph.nodes.AddRange(copies);
            graph.InvalidateConnections();
            foreach (var connection in clipboardConnections)
                graph.Connect(idMap[connection.sourceNodeId], connection.sourcePortName,
                    idMap[connection.targetNodeId], connection.targetPortName);
            graph.PrepareConnections();
            DeselectAllNodes();
            foreach (var copy in copies)
                SelectNode(CreateNodeUI(copy), true);
            foreach (var connection in graph.connections)
                if (connection != null && idMap.ContainsValue(connection.sourceNodeId))
                    CreateConnectionUI(connection);
            GraphChanged?.Invoke(graph);
            CaptureHistory();
        }
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
        public void RedoGraph()
        {
            CaptureHistory();
            ApplyHistory(historyIndex + 1);
        }
        private void ReloadGraphView()
        {
            CloseToolWindow();
            ClearEditor();
            LoadGraph();
        }
        public void RemoveNodeFromGroup(RuntimeNodeUI nodeUI)
        {
            if (nodeUI?.Node == null) return;
            graph?.RemoveNodeFromGroup(nodeUI.Node.nodeId);
            var g = nodeUI.group;
            nodeUI.group = null;
            nodeUI.UpdateVisable();
            g?.UpdateBounds();
            CaptureHistory();
        }
        public void SaveDraft()
        {
            if (graph != null && !string.IsNullOrEmpty(graph.graphId))
                EvolutionSaveProfiles.Current.LegacySaves().TrySave(DraftFile, graph);
        }
        public void SelectNode(RuntimeNodeUI nodeUI, bool addToSelection = false)
        {
            if (!addToSelection) DeselectAllNodes();
            if (nodeUI == null || nodeUI.Editor != this || selectedNodes.Contains(nodeUI)) return;
            nodeUI.IsSelected = true;
            selectedNodes.Add(nodeUI);
            nodeInfoPanel?.ShowNodeInfo(nodeUI.Node);
        }
        private void SetupNodeIdSearchInput()
        {
            if (nodeIdSearchInput == null) return;
            nodeIdSearchInput.onSubmit.RemoveListener(OnNodeIdSearchInput);
            nodeIdSearchInput.onSubmit.AddListener(OnNodeIdSearchInput);
        }
        public void ShowContextMenuForPort(RuntimeNodeUI sourceNodeUI, PortDefinition sourcePort, bool isInput, Vector2 dragEndScreenPosition)
        {
            if (canvas?.contextMenu == null) return;
            Vector2 local = EventNodeCanvasInputHandler.ScreenToTargetSpace(canvas, dragEndScreenPosition, Camera.main);
            canvas.contextMenu.ShowFilteredMenu(local, sourcePort.portType, isInput, sourceNodeUI, sourcePort, dragEndScreenPosition);
        }
        private void ShowInputDefaults() => ShowInputPage(0);

        private void ShowInputPage(int page)
        {
            var node = GetFirstSelectedNode()?.Node;
            if (node == null) { ShowWorkbenchMessage("请先选择一个节点。"); return; }
            var ports = node.GetInputPorts().Where(p => p != null && NodeInputDefault.Supports(p.portType)).ToList();
            var panel = OpenToolWindow(node.nodeName + " 输入默认值");
            int offset = page * 4;
            if (ports.Count == 0) MakeText(panel, "此节点没有可编辑的输入。", 16f, -54f, 600f, 40f);
            for (int i = offset; i < Mathf.Min(offset + 4, ports.Count); i++)
            {
                var port = ports[i];
                float y = -60f - (i - offset) * 50f;
                MakeText(panel, port.portName + " (" + port.portType + ")", 16f, y, 220f, 32f, 17f);
                if (graph.connections.Any(edge => edge != null && edge.targetNodeId == node.nodeId && port.Matches(edge.targetPortName)))
                {
                    MakeText(panel, "使用连线的值", 244f, y, 320f, 32f);
                    continue;
                }
                node.inputDefaults ??= new List<NodeInputDefault>();
                var entry = node.inputDefaults.Find(item => item != null && port.Matches(item.portName));
                var input = MakeInput(panel, entry?.value ?? string.Empty, 238f, y, 190f);
                if (port.portType == PortType.Float) input.contentType = TMP_InputField.ContentType.DecimalNumber;
                else if (port.portType != PortType.Bool && port.portType != PortType.String)
                    input.contentType = TMP_InputField.ContentType.IntegerNumber;
                MakeButton(panel, "应用", 440f, y, 95f, () =>
                {
                    var value = new NodeInputDefault { portName = port.portName, portType = port.portType, value = input.text };
                    if (!value.TryGetValue(out var parsed) || (parsed is float number && (float.IsNaN(number) || float.IsInfinity(number))))
                    { ShowWorkbenchMessage(port.portType == PortType.Bool ? "请输入 true 或 false。" : "数值格式无效。"); return; }
                    node.inputDefaults.RemoveAll(item => item != null && port.Matches(item.portName));
                    node.inputDefaults.Add(value);
                    GraphChanged?.Invoke(graph);
                    CaptureHistory();
                });
                MakeButton(panel, "清除", 546f, y, 95f, () =>
                {
                    node.inputDefaults.RemoveAll(item => item != null && port.Matches(item.portName));
                    input.SetTextWithoutNotify(string.Empty);
                    GraphChanged?.Invoke(graph);
                    CaptureHistory();
                });
            }
            if (page > 0) MakeButton(panel, "上一页", 18f, -280f, 110f, () => ShowInputPage(page - 1));
            if (offset + 4 < ports.Count) MakeButton(panel, "下一页", 145f, -280f, 110f, () => ShowInputPage(page + 1));
        }
        private void ShowMoreTools()
        {
            var panel = OpenToolWindow("节点编辑工具");
            MakeButton(panel, "添加节点", 20f, -62f, 186f, () =>
            {
                CloseToolWindow();
                if (canvas?.contextMenu == null || canvas.targetTransform == null) return;
                var rect = (RectTransform)canvas.transform;
                canvas.contextMenu.Show(canvas.targetTransform.InverseTransformPoint(rect.TransformPoint(rect.rect.center)));
            });
            MakeButton(panel, "输入默认值", 234f, -62f, 186f, ShowInputDefaults);
            MakeButton(panel, "执行记录", 448f, -62f, 186f, ShowTrace);
            MakeButton(panel, "撤销", 20f, -122f, 186f, UndoGraph);
            MakeButton(panel, "重做", 234f, -122f, 186f, RedoGraph);
            MakeButton(panel, "恢复草稿", 448f, -122f, 186f, ConfirmRestoreDraft);
            MakeButton(panel, "复制", 20f, -182f, 186f, () => { CopySelectedNodes(); CloseToolWindow(); });
            MakeButton(panel, "粘贴", 234f, -182f, 186f, () => { PasteNodes(); CloseToolWindow(); });
            MakeButton(panel, "检查连线", 448f, -182f, 186f, ShowValidation);
        }
        public void ShowPlayerGuide(string topic = null)
        {
            CloseToolWindow();
            CreatorHelpWindow.ShowGuide(transform, controlTemplate, topic);
        }
        public void ShowSelectedNodeHelp()
        {
            CloseToolWindow();
            var node = GetFirstSelectedNode()?.Node;
            if (node != null) CreatorHelpWindow.ShowNode(transform, controlTemplate, node, graph);
        }
        private void ShowTemplates()
        {
            if (toolWindow == null)
            {
                toolWindow = EvolutionCardPanel.MakeRect("EventTemplateLibrary", transform);
                toolWindow.anchorMin = Vector2.zero;
                toolWindow.anchorMax = Vector2.one;
                toolWindow.offsetMin = toolWindow.offsetMax = Vector2.zero;
                toolWindow.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

                var panel = MakePanel(toolWindow, "TemplatePanel", 420f, 260f);
                panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
                panel.anchoredPosition = Vector2.zero;
                MakeText(panel, "规则模板", 24f, -12f, 270f, 36f, 24f);
                MakeButton(panel, "关闭", 310f, -12f, 86f, CloseToolWindow);
                for (int index = 0; index < EventNodeTemplates.Names.Length; index++)
                {
                    int selected = index;
                    MakeButton(panel, EventNodeTemplates.Names[index], 24f, -62f - index * 44f, 372f,
                        () => InsertTemplate(EventNodeTemplates.Create(selected)));
                }
                statusText = MakeText(panel, string.Empty, 24f, -196f, 372f, 52f, 18f);
            }
            ShowWorkbenchMessage(string.Empty);
            toolWindow.SetAsLastSibling();
            toolWindow.gameObject.SetActive(true);
        }
        private void ShowTrace() => ShowTracePage(0);

        private void ShowTracePage(int page)
        {
            var panel = OpenToolWindow("执行记录");
            var entries = EventNodeDiagnostics.Entries.Where(e => e.graphId == graph?.graphId).Reverse().ToList();
            int offset = page * 4;
            if (entries.Count == 0) MakeText(panel, "尚无执行记录。", 18f, -55f, 430f, 40f);
            for (int i = offset; i < Mathf.Min(entries.Count, offset + 4); i++)
            {
                var item = entries[i];
                MakeButton(panel, $"{item.time:0.00}  {item.action}  {item.message}  {item.nodeId}", 18f,
                    -55f - (i - offset) * 46f, 624f, () => { CloseToolWindow(); JumpToNodeById(item.nodeId); });
            }
            MakeButton(panel, EventNodeDiagnostics.Recording ? "暂停记录" : "开始记录", 18f, -282f, 132f,
                () => { EventNodeDiagnostics.Recording = !EventNodeDiagnostics.Recording; ShowTracePage(page); });
            MakeButton(panel, "清空", 164f, -282f, 114f,
                () => { EventNodeDiagnostics.Entries.RemoveAll(e => e.graphId == graph?.graphId); ShowTracePage(0); });
            if (page > 0) MakeButton(panel, "上一页", 316f, -282f, 132f, () => ShowTracePage(page - 1));
            if (offset + 4 < entries.Count) MakeButton(panel, "下一页", 464f, -282f, 132f, () => ShowTracePage(page + 1));
        }
        private void ShowValidation()
        {
            try
            {
                graph?.BuildCache();
                var issues = EventNodeGraphValidator.Validate(graph);
                ShowWorkbenchMessage(issues.Count == 0 ? "图结构校验通过。"
                    : string.Join("\n", issues.Select(issue => issue.message)));
            }
            catch (InvalidOperationException ex)
            {
                ShowWorkbenchMessage("图结构异常：" + ex.Message);
            }
        }
        private void ShowWorkbenchMessage(string message)
        {
            workbenchMessage = message;
            if (statusText != null) statusText.text = message ?? string.Empty;
            if (!string.IsNullOrEmpty(message)) InGameText.Instance?.ShowText(message, 3f, -400f);
        }
        public void StartPortDrag(RuntimeNodeUI nodeUI, PortDefinition port, bool isInput)
        {
            DestroyTempConnectionLine();
            if (nodeUI == null || port == null || nodeUI.Editor != this) return;
            draggingPort = new PortData
            {
                nodeId = nodeUI.Node.nodeId,
                portName = port.portName,
                portType = port.portType,
                isInput = isInput,
                nodeUI = nodeUI
            };
            CreateTempConnectionLine();
        }
        public void ToggleNodeSelection(RuntimeNodeUI nodeUI)
        {
            if (nodeUI == null) return;
            if (selectedNodes.Contains(nodeUI))
            {
                nodeUI.IsSelected = false;
                selectedNodes.Remove(nodeUI);
            }
            else
            {
                nodeUI.IsSelected = true;
                selectedNodes.Add(nodeUI);
            }
        }
        public void UndoGraph()
        {
            CaptureHistory();
            ApplyHistory(historyIndex - 1);
        }
        private void Update()
        {
            if (ToolWindowVisible)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CloseToolWindow();
                return;
            }
            if (IsEditingText()) return;
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
            if (ctrl && Input.GetKeyDown(KeyCode.C)) CopySelectedNodes();
            else if (ctrl && Input.GetKeyDown(KeyCode.V)) PasteNodes();
            else if (ctrl && Input.GetKeyDown(KeyCode.Y)) RedoGraph();
            else if (ctrl && Input.GetKeyDown(KeyCode.Z))
            {
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) RedoGraph();
                else UndoGraph();
            }
            else if (Input.GetKeyDown(KeyCode.Delete))
            {
                foreach (var n in selectedNodes.ToList()) if (n?.Node != null) DeleteNode(n.Node.nodeId);
            }
        }
        public void UpdateConnectionPositions()
        {
            foreach (var l in connectionLines) l?.UpdateLinePosition();
        }
        public void UpdateConnectionPositionsForNode(string nodeId)
        {
            foreach (var l in connectionLines)
            {
                if (l?.Connection != null && (l.Connection.sourceNodeId == nodeId || l.Connection.targetNodeId == nodeId))
                    l.UpdateLinePosition();
            }
        }
        public void UpdateConnectionPositionsForNodes(HashSet<string> nodeIds)
        {
            if (nodeIds == null) return;
            foreach (var l in connectionLines)
            {
                if (l?.Connection != null && (nodeIds.Contains(l.Connection.sourceNodeId) || nodeIds.Contains(l.Connection.targetNodeId)))
                    l.UpdateLinePosition();
            }
        }
        public void UpdateGroupBounds(NodeGroupUI groupUI)
        {
            groupUI?.UpdateBounds();
        }
    }
}
