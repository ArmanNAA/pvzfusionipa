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
    public class NodeGroupUI : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IDropHandler
    {
        [Header("UI组件")]
        public Image backgroundImage;
        public TextMeshProUGUI titleText;
        public TheButton foldButton;
        [Header("设置")]
        public float padding = 20f;
        [SerializeField]
        private NodeGroup group;
        internal RuntimeEventNodeEditor editor;
        internal RectTransform rectTransform;
        internal EventNodeContextMenu contextMenu;
        internal bool isDragging;

        public NodeGroup Group => group;
        public RectTransform RectTransform => rectTransform != null ? rectTransform : (rectTransform = GetComponent<RectTransform>());

        public NodeGroupUI()
        {
        }
        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (padding <= 0f) padding = 24f;
        }
        private void CalculateNodeChildrenBounds(RectTransform rect, ref Vector2 min, ref Vector2 max)
        {
            if (rect == null) return;
            Vector2 p = rect.anchoredPosition;
            Vector2 half = rect.sizeDelta * 0.5f;
            min = Vector2.Min(min, p - half);
            max = Vector2.Max(max, p + half);
        }
        public void Initialize(NodeGroup group, RuntimeEventNodeEditor editor)
        {
            this.group = group;
            this.editor = editor;
            contextMenu = editor?.canvas?.contextMenu;
            rectTransform = GetComponent<RectTransform>();
            if (titleText != null && group != null) titleText.text = group.title ?? "分组";
            if (backgroundImage != null && group != null && group.backgroundColor.a > 0f) backgroundImage.color = group.backgroundColor;
            if (foldButton != null)
            {
                foldButton.theEvent ??= new UnityEvent();
                foldButton.theEvent.RemoveListener(ToggleFold);
                foldButton.theEvent.AddListener(ToggleFold);
            }
            UpdateFoldButtonText();
            UpdateBounds();
        }
        public virtual void OnBeginDrag(PointerEventData eventData) => EventNodeInputHandler.Group.OnBeginDrag(this, eventData);
        public virtual void OnDrag(PointerEventData eventData) => EventNodeInputHandler.Group.OnDrag(this, eventData);
        public virtual void OnDrop(PointerEventData eventData) => EventNodeInputHandler.Group.OnDrop(this, eventData);
        private void OnEnable()
        {
            UpdateBounds();
        }
        public virtual void OnEndDrag(PointerEventData eventData) => EventNodeInputHandler.Group.OnEndDrag(this, eventData);
        public virtual void OnPointerClick(PointerEventData eventData) => EventNodeInputHandler.Group.OnPointerClick(this, eventData);
        private void Start()
        {
            UpdateBounds();
        }
        public void ToggleFold()
        {
            group?.ToggleFold();
            UpdateFoldButtonText();
            UpdateBounds();
            editor?.UpdateConnectionPositions();
        }
        public void UpdateBounds()
        {
            UpdateNodesVisibility();
            UpdatePositionAndSize();
        }
        private void UpdateFoldButtonText()
        {
            if (foldButton == null) return;
            var tmp = foldButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null) tmp.text = (group != null && group.isFolded) ? "+" : "-";
        }
        private void UpdateGroupSize()
        {
            UpdateBounds();
            UpdatePositionAndSize();
        }
        private void UpdateNodesVisibility()
        {
            if (group?.nodeIds == null || editor == null) return;
            bool visible = !group.isFolded;
            foreach (var id in group.nodeIds)
            {
                var nui = editor.GetNodeUI(id);
                if (nui == null) continue;
                nui.group = this;
                nui.gameObject.SetActive(visible);
            }
        }
        public void UpdatePositionAndSize()
        {
            if (group == null || rectTransform == null) return;
            if (group.nodeIds != null && group.nodeIds.Count > 0 && editor != null)
            {
                Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
                Vector2 max = new Vector2(float.MinValue, float.MinValue);
                bool any = false;
                foreach (var id in group.nodeIds)
                {
                    var nui = editor.GetNodeUI(id);
                    if (nui != null && nui.RectTransform != null)
                    {
                        any = true;
                        CalculateNodeChildrenBounds(nui.RectTransform, ref min, ref max);
                    }
                }
                if (any)
                {
                    group.position = (min + max) * 0.5f;
                    group.size = (max - min) + new Vector2(padding * 2f, padding * 2f + 28f);
                }
            }
            rectTransform.anchoredPosition = group.position;
            rectTransform.sizeDelta = group.isFolded
                ? new Vector2(240f, 80f)
                : Vector2.Max(group.size, new Vector2(180f, 120f));
        }
        private void OnDestroy()
        {
            if (foldButton != null) foldButton.theEvent?.RemoveListener(ToggleFold);
        }

        public void UpdateTitle(string newTitle)
        {
            if (group != null) group.title = newTitle;
            if (titleText != null) titleText.text = newTitle ?? string.Empty;
        }
    }
}
