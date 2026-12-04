using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PlantType = MixData.PlantType;

namespace WalnutTetris
{
    public sealed class WalnutTetrisHud : MonoBehaviour
    {
        private sealed class HudButton : Button, ICanvasRaycastFilter
        {
            public bool IsRaycastLocationValid(Vector2 point, Camera camera) =>
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, point, camera);
        }

        private sealed class HoldRepeatButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            private Action stepAction;
            private float initialDelay;
            private float repeatInterval;
            private bool held;
            private float timer;

            public void Configure(Action onStep, float delay, float interval)
            {
                stepAction = onStep;
                initialDelay = delay;
                repeatInterval = interval;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                held = true;
                timer = initialDelay;
                stepAction?.Invoke();
            }

            public void OnPointerUp(PointerEventData eventData) => held = false;
            public void OnPointerExit(PointerEventData eventData) => held = false;
            private void OnDisable() => held = false;

            private void Update()
            {
                if (!held) return;
                timer -= Time.unscaledDeltaTime;
                if (timer <= 0f)
                {
                    timer = repeatInterval;
                    stepAction?.Invoke();
                }
            }
        }

        private WalnutTetrisController owner;
        private RectTransform root;
        private CanvasGroup canvasGroup;
        private TextMeshProUGUI status;
        private TextMeshProUGUI feedback;
        private TextMeshProUGUI template;
        private readonly List<RectTransform> nextCells = new List<RectTransform>();
        private readonly List<Image> nextIcons = new List<Image>();
        private readonly Dictionary<PlantType, Sprite> previewSprites = new Dictionary<PlantType, Sprite>();
        private Button victoryTouchButton;
        private TextMeshProUGUI victoryTouchLabel;
        private float feedbackTimer;
        private int nextVersion = -1;

        public void Initialize(WalnutTetrisController controller)
        {
            owner = controller;
            InGameUI ui = InGameUI.Instance;
            template = ui != null ? (ui.LevelName1 ?? ui.sun) : null;
            Transform parent = ui != null ? ui.transform : null;
            if (parent == null)
            {
                var canvasGo = new GameObject("WalnutTetrisHudCanvas");
                canvasGo.transform.SetParent(transform, false);
                var c = canvasGo.AddComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = 50;
                canvasGo.AddComponent<GraphicRaycaster>();
                parent = canvasGo.transform;
            }

            var panelGo = new GameObject("WalnutTetrisHud", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            panelGo.transform.SetParent(parent, false);
            var bg = panelGo.GetComponent<Image>();
            bg.color = WalnutTetrisConfig.PanelBackgroundColor;
            bg.raycastTarget = true;
            canvasGroup = panelGo.GetComponent<CanvasGroup>();

            root = panelGo.GetComponent<RectTransform>();
            root.anchorMin = new Vector2(0f, 0.5f);
            root.anchorMax = new Vector2(0f, 0.5f);
            root.pivot = new Vector2(0f, 0.5f);
            root.anchoredPosition = new Vector2(18f, -12f);
            root.sizeDelta = WalnutTetrisConfig.HudSize + new Vector2(0f, 64f);

            MakeText(root, WalnutTetrisText.title, WalnutTetrisConfig.TitleLayout, WalnutTetrisConfig.AccentTextColor);
            status = MakeText(root, string.Empty, WalnutTetrisConfig.StatusLayout, WalnutTetrisConfig.PrimaryTextColor);
            MakeText(root, WalnutTetrisText.next, WalnutTetrisConfig.NextLabelLayout, WalnutTetrisConfig.PrimaryTextColor);
            CreateNextCells(owner != null && owner.Rules != null ? owner.Rules.NextBlockCount : 4);
            feedback = MakeText(root, string.Empty, WalnutTetrisConfig.FeedbackLayout, WalnutTetrisConfig.AccentTextColor);

            MakeHoldButton(WalnutTetrisText.left, WalnutTetrisConfig.LeftButtonRect, () => owner?.Move(-1),
                WalnutTetrisConfig.horizontalRepeatDelay, WalnutTetrisConfig.horizontalRepeatInterval);
            MakeHoldButton(WalnutTetrisText.right, WalnutTetrisConfig.RightButtonRect, () => owner?.Move(1),
                WalnutTetrisConfig.horizontalRepeatDelay, WalnutTetrisConfig.horizontalRepeatInterval);
            MakeButton(WalnutTetrisText.rotate, WalnutTetrisConfig.RotateButtonRect, () => owner?.Rotate());
            MakeHoldButton(WalnutTetrisText.down, WalnutTetrisConfig.SoftDropButtonRect, () => owner?.SoftDrop(),
                WalnutTetrisConfig.softDropInterval, WalnutTetrisConfig.softDropInterval);
            MakeButton(WalnutTetrisText.drop, WalnutTetrisConfig.HardDropButtonRect, () => owner?.HardDrop());

            MakeText(root, WalnutTetrisText.GetControls() + "\n触屏：按钮或棋盘滑动", WalnutTetrisConfig.ControlsLayout, WalnutTetrisConfig.MutedTextColor);

            victoryTouchButton = MakeButton($"{WalnutTetrisText.victoryCard} ({WalnutTetrisConfig.victorySunCost}阳光)",
                new Rect(20f, -514f, 260f, 44f), () => owner?.TryPurchaseVictory());
            if (victoryTouchButton != null)
                victoryTouchLabel = victoryTouchButton.GetComponentInChildren<TextMeshProUGUI>();

            Refresh();
        }

        private TextMeshProUGUI MakeText(Transform parent, string value, WalnutTetrisConfig.LabelLayout layout, Color tint)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (template != null && template.font != null)
                tmp.font = template.font;
            else
            {
                TMP_FontAsset f = Resources.Load<TMP_FontAsset>("fonts/fzjz Dynamic");
                if (f != null) tmp.font = f;
            }
            tmp.text = value;
            tmp.fontSize = layout.FontSize;
            tmp.color = tint;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.raycastTarget = false;

            RectTransform rt = tmp.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = layout.Position;
            rt.sizeDelta = layout.Size;
            return tmp;
        }

        private Button MakeButton(string label, Rect layout, UnityAction action)
        {
            GameObject go = CreateButtonObject(label, layout, out var btn);
            if (action != null) btn.onClick.AddListener(action);
            return btn;
        }

        private void MakeHoldButton(string label, Rect layout, Action onStep, float delay, float interval)
        {
            GameObject go = CreateButtonObject(label, layout, out _);
            var hold = go.AddComponent<HoldRepeatButton>();
            hold.Configure(onStep, delay, interval);
        }

        private GameObject CreateButtonObject(string label, Rect layout, out Button btn)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(HudButton));
            go.transform.SetParent(root, false);
            var img = go.GetComponent<Image>();
            img.color = WalnutTetrisConfig.ButtonColor;
            btn = go.GetComponent<Button>();

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(layout.x, layout.y);
            rt.sizeDelta = new Vector2(layout.width, layout.height);

            var lblGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(go.transform, false);
            var tmp = lblGo.GetComponent<TextMeshProUGUI>();
            if (template != null && template.font != null)
                tmp.font = template.font;
            else
            {
                TMP_FontAsset f = Resources.Load<TMP_FontAsset>("fonts/fzjz Dynamic");
                if (f != null) tmp.font = f;
            }
            tmp.text = label;
            tmp.fontSize = WalnutTetrisConfig.buttonFontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = WalnutTetrisConfig.PrimaryTextColor;
            tmp.raycastTarget = false;
            RectTransform lblRt = tmp.rectTransform;
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;
            return go;
        }

        private void CreateNextCells(int count)
        {
            while (nextCells.Count < count)
            {
                var cellGo = new GameObject("NextCell", typeof(RectTransform), typeof(Image));
                cellGo.transform.SetParent(root, false);
                var bg = cellGo.GetComponent<Image>();
                bg.color = WalnutTetrisConfig.CellFillColor;
                bg.raycastTarget = false;

                RectTransform rt = cellGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(24f, 24f);

                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(cellGo.transform, false);
                var icon = iconGo.GetComponent<Image>();
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                RectTransform iconRt = icon.rectTransform;
                iconRt.anchorMin = Vector2.zero;
                iconRt.anchorMax = Vector2.one;
                iconRt.offsetMin = new Vector2(2f, 2f);
                iconRt.offsetMax = new Vector2(-2f, -2f);

                nextCells.Add(rt);
                nextIcons.Add(icon);
            }
            for (int i = 0; i < nextCells.Count; i++)
                nextCells[i].gameObject.SetActive(i < count);
        }

        private Sprite GetPreview(PlantType type)
        {
            if (previewSprites.TryGetValue(type, out Sprite cached)) return cached;
            GameObject pre = GameAPP.prePlantPrefab[(int)type] ?? GameAPP.plantPrefab[(int)type];
            Sprite s = null;
            if (pre != null)
            {
                var sr = pre.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null) s = sr.sprite;
                if (s == null)
                {
                    var img = pre.GetComponentInChildren<Image>(true);
                    if (img != null) s = img.sprite;
                }
            }
            previewSprites[type] = s;
            return s;
        }

        public void Refresh()
        {
            RefreshVisibility();
            if (owner == null || owner.Rules == null) return;
            WalnutTetrisRules rules = owner.Rules;

            if (status != null)
                status.text = WalnutTetrisText.GetStatus(rules);

            if (victoryTouchButton != null && owner.Board != null)
            {
                bool canBuy = !owner.HasWon && owner.Board.theSun >= WalnutTetrisConfig.victorySunCost;
                victoryTouchButton.interactable = canBuy;
                if (victoryTouchLabel != null)
                {
                    victoryTouchLabel.text = owner.HasWon
                        ? "已通关"
                        : $"{WalnutTetrisText.victoryCard} ({owner.Board.theSun}/{WalnutTetrisConfig.victorySunCost})";
                }
            }

            if (nextVersion == rules.PieceVersion) return;
            nextVersion = rules.PieceVersion;

            int count = rules.NextBlockCount;
            CreateNextCells(count);

            int nextType = rules.NextType;
            int minX = int.MaxValue, minY = int.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Vector2Int c = rules.GetOffset(nextType, 0, i);
                if (c.x < minX) minX = c.x;
                if (c.y < minY) minY = c.y;
            }

            for (int i = 0; i < count; i++)
            {
                Vector2Int c = rules.GetOffset(nextType, 0, i);
                nextCells[i].anchoredPosition = new Vector2(30f + (c.x - minX) * 26f, -245f + (c.y - minY) * 26f);
                nextIcons[i].sprite = GetPreview(rules.GetNextPlantType(i));
            }
        }

        public void ShowClear(int lines)
        {
            if (feedback == null || lines <= 0) return;
            feedback.text = WalnutTetrisText.GetClear(lines);
            feedbackTimer = WalnutTetrisConfig.clearFeedbackTime;
        }

        private void Update()
        {
            RefreshVisibility();
            if (feedbackTimer > 0f)
            {
                feedbackTimer -= Time.unscaledDeltaTime;
                if (feedbackTimer <= 0f && feedback != null)
                    feedback.text = string.Empty;
            }
        }

        private void LateUpdate() => RefreshVisibility();

        private void RefreshVisibility()
        {
            if (root == null) return;
            bool covered = !isActiveAndEnabled || owner == null
                || GameAPP.theGameStatus == (int)GameAPP.GameStatus.Pause
                || GameAPP.theGameStatus == (int)GameAPP.GameStatus.OpenOptions
                || UIModalInput.BlocksWorldInput
                || (owner.Board != null && owner.Board.over);
            bool visible = !covered;
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.interactable = visible;
                canvasGroup.blocksRaycasts = visible;
            }
        }

        private void OnEnable()
        {
            UIModalInput.WorldInputBlocked += RefreshVisibility;
            RefreshVisibility();
        }

        private void OnDisable()
        {
            UIModalInput.WorldInputBlocked -= RefreshVisibility;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
        }

        private void OnDestroy()
        {
            if (root != null)
                Destroy(root.gameObject);
        }
    }
}
