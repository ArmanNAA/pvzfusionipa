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
    public class RuntimeNodeUI : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        [Header("UI组件")]
        public Image backgroundImage;
        public TextMeshProUGUI titleText;
        public RectTransform inputPortsContainer;
        public RectTransform outputPortsContainer;
        public RectTransform valueEditContainer;
        public RectTransform splitLine_mid;
        public RectTransform splitLine_lower;
        [Header("预制体")]
        public GameObject LeftPortPrefab;
        public GameObject rightPortPrefab;
        public GameObject inputFieldPrefab;
        public GameObject togglePrefab;
        public GameObject dropdownPrefab;
        public TheButton buttonPrefab;
        [SerializeReference]
        private EventNodeBase _node;
        public NodeGroupUI group;
        private RectTransform rectTransform;
        internal TMP_InputField valueInputField;
        [SerializeField]
        internal bool isDragging;
        [SerializeField]
        private List<RuntimePortUI> ports = new List<RuntimePortUI>();
        [Header("选中状态")]
        [SerializeField]
        private bool isSelected;
        private Outline outline;
        internal Vector2 thisNodeInitialPosition;
        private Bounds worldBounds;

        public RuntimeEventNodeEditor Editor { get; private set; }
        public bool IsSelected { get => isSelected; set { isSelected = value; UpdateSelectionVisual(); } }
        public EventNodeBase Node { get => _node; private set => _node = value; }
        internal List<RuntimePortUI> Ports => ports;
        public RectTransform RectTransform => rectTransform != null ? rectTransform : (rectTransform = GetComponent<RectTransform>());

        public RuntimeNodeUI()
        {
        }
        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            outline = GetComponent<Outline>();
            var sh = GetComponent<Shadow>();
            if (sh != null)
            {
                sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
                sh.effectDistance = new Vector2(2f, -2f);
                sh.useGraphicAlpha = true;
            }
        }
        private void CreatePorts(PortDefinition[] portDefs, RectTransform container, bool isInput)
        {
            if (portDefs == null || container == null) return;
            GameObject prefab = isInput ? LeftPortPrefab : rightPortPrefab;
            if (prefab == null) return;
            foreach (var def in portDefs)
            {
                if (def == null) continue;
                var go = Instantiate(prefab, container, false);
                go.SetActive(true);
                var pui = go.GetComponent<RuntimePortUI>();
                if (pui == null)
                {
                    pui = go.AddComponent<RuntimePortUI>();
                }
                pui.Initialize(def, isInput, this, Editor);
                ports.Add(pui);
            }
        }
        private int CreateValueEditUI(EventNodeBase node)
        {
            if (node == null) return 0;
            return node.ShowEditorUI(this);
        }
        public RectTransform GetPortRect(string portName, bool isInput)
        {
            var pui = GetPortUI(portName, isInput);
            if (pui != null) return pui.transform as RectTransform;
            var container = isInput ? inputPortsContainer : outputPortsContainer;
            if (container != null)
            {
                foreach (Transform c in container)
                    if (c != null && c.name == portName) return c as RectTransform;
            }
            return null;
        }
        public RuntimePortUI GetPortUI(string portName, bool isInput)
        {
            foreach (var p in ports)
            {
                if (p != null && p.IsInput == isInput && p.Port != null && p.Port.Matches(portName))
                    return p;
            }
            var container = isInput ? inputPortsContainer : outputPortsContainer;
            if (container != null)
            {
                foreach (Transform c in container)
                    if (c != null && c.TryGetComponent<RuntimePortUI>(out var rp) && rp.Port?.Matches(portName) == true) return rp;
            }
            return null;
        }
        public void Initialize(EventNodeBase node, RuntimeEventNodeEditor editor)
        {
            Node = node;
            Editor = editor;
            ports.Clear();
            if (titleText != null && node != null) titleText.text = EventNodeHelp.Title(node);
            if (RectTransform != null && node != null) RectTransform.anchoredPosition = node.position;
            if (node != null)
            {
                CreatePorts(node.GetInputPorts(), inputPortsContainer, true);
                CreatePorts(node.GetOutputPorts(), outputPortsContainer, false);
                CreateValueEditUI(node);
            }
            LayoutContent();
            UpdateBounds();
            UpdateSelectionVisual();
        }
        private void LayoutContent()
        {
            if (RectTransform == null) return;
            int rows = Math.Max(inputPortsContainer != null ? inputPortsContainer.childCount : 0, outputPortsContainer != null ? outputPortsContainer.childCount : 0);
            int extra = valueEditContainer != null ? valueEditContainer.childCount : 0;
            float h = Mathf.Max(84f, 44f + rows * 28f + extra * 34f);
            RectTransform.sizeDelta = new Vector2(Mathf.Max(220f, RectTransform.sizeDelta.x), h);
        }
        public virtual void OnBeginDrag(PointerEventData eventData) => EventNodeInputHandler.Node.OnBeginDrag(this, eventData);
        public virtual void OnDrag(PointerEventData eventData) => EventNodeInputHandler.Node.OnDrag(this, eventData);
        private void OnEnable()
        {
            UpdateBounds();
        }
        public virtual void OnEndDrag(PointerEventData eventData) => EventNodeInputHandler.Node.OnEndDrag(this, eventData);
        public virtual void OnPointerClick(PointerEventData eventData) => EventNodeInputHandler.Node.OnPointerClick(this, eventData);
        public void RefreshLayout()
        {
            LayoutContent();
        }
        public void UpdateBounds()
        {
            if (RectTransform != null)
                worldBounds = new Bounds(RectTransform.position, (Vector3)RectTransform.sizeDelta);
        }
        private void UpdateDisplay(int extraCount)
        {
            LayoutContent();
        }
        private void UpdateSelectionVisual()
        {
            if (outline != null) outline.enabled = isSelected;
            if (backgroundImage != null)
                backgroundImage.color = isSelected ? new Color(0.95f, 0.85f, 0.45f, 1f) : Color.white;
        }
        public void UpdateVisable()
        {
            bool vis = group == null || group.Group == null || !group.Group.isFolded;
            gameObject.SetActive(vis);
        }
    }
}
