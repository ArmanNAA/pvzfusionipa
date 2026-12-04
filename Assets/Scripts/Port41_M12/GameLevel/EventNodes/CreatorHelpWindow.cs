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
    public class CreatorHelpWindow : MonoBehaviour
    {
        private static CreatorHelpWindow current;
        private RuntimeNodeUI style;
        private RectTransform pagePanel;
        private TextMeshProUGUI heading;
        private TextMeshProUGUI body;
        private ScrollRect scroll;
        private readonly List<TheButton> topicButtons = new List<TheButton>();

        public static bool IsOpen => current != null && current.gameObject.activeInHierarchy;

        public CreatorHelpWindow()
        {
        }
        public static void AddGuideButton(Transform parent, RuntimeNodeUI style)
        {
            if (parent == null || parent.Find("CreatorHelpBtn") != null) return;
            var rect = EvolutionCardPanel.MakeRect("CreatorHelpBtn", parent);
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-100f, -32f);
            rect.sizeDelta = new Vector2(140f, 40f);
            EvolutionCardPanel.StyleButton(rect.gameObject.AddComponent<Button>(), "节点帮助", () => ShowGuide(parent, style));
        }
        private void Build()
        {
            if (pagePanel != null) return;
            var rootRt = gameObject.GetComponent<RectTransform>();
            if (rootRt == null)
            {
                rootRt = gameObject.AddComponent<RectTransform>();
            }
            StretchRect(rootRt, Vector2.zero, Vector2.one);
            var bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.55f);

            pagePanel = Rect("HelpPanel", transform, new Vector2(0.15f, 0.1f), new Vector2(0.85f, 0.9f), Vector2.zero, Vector2.zero);
            pagePanel.gameObject.AddComponent<Image>().color = new Color32(42, 46, 56, 245);
            heading = Label("事件节点编辑器指南", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -60f), new Vector2(-120f, -12f), 26f);
            body = Label("", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 20f), new Vector2(-24f, -72f), 19f);
            Button("关闭", -60f, -32f, 96f, Close);

            int idx = 0;
            foreach (var topic in EventNodeHelp.Topics)
            {
                int captured = idx;
                var btn = Button(topic.title, 90f + idx * 145f, -32f, 136f, () => SelectTopic(captured));
                if (btn != null) topicButtons.Add(btn);
                idx++;
            }
        }
        private TheButton Button(string text, float x, float y, float width, Action action)
        {
            if (pagePanel == null) return null;
            var rt = Rect($"Btn_{text}", pagePanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(x - width, y - 34f), new Vector2(x, y));
            if (x > 0f)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(x, y);
                rt.sizeDelta = new Vector2(width, 34f);
            }
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color32(72, 92, 128, 255);
            var btn = rt.gameObject.AddComponent<TheButton>();
            btn.image = img;
            btn.theEvent = new UnityEvent();
            if (action != null) btn.theEvent.AddListener(() => action());
            var label = EvolutionCardPanel.MakeText(rt, text ?? string.Empty, 18f, Color.white, TextAlignmentOptions.Center);
            label.raycastTarget = false;
            return btn;
        }
        public void Close()
        {
            if (current == this) current = null;
            Destroy(gameObject);
        }
        private TextMeshProUGUI Label(string text, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax, float size)
        {
            var rt = Rect("Label", pagePanel != null ? (Transform)pagePanel : transform, min, max, offsetMin, offsetMax);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? string.Empty;
            tmp.fontSize = size;
            tmp.color = Color.white;
            tmp.enableWordWrapping = true;
            tmp.raycastTarget = false;
            return tmp;
        }
        private static CreatorHelpWindow Open(Transform parent, RuntimeNodeUI style)
        {
            if (current != null) current.Close();
            if (parent == null) return null;
            var go = new GameObject("CreatorHelpWindow", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var win = go.AddComponent<CreatorHelpWindow>();
            win.style = style;
            current = win;
            win.Build();
            return win;
        }
        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rt = EvolutionCardPanel.MakeRect(name, parent);
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }
        private void SelectTopic(int index)
        {
            var topics = EventNodeHelp.Topics;
            if (index < 0 || index >= topics.Count) return;
            SetPage(topics[index].title, topics[index].body);
        }
        private void SetPage(string title, string text)
        {
            if (heading != null) heading.text = title ?? string.Empty;
            if (body != null) body.text = text ?? string.Empty;
        }
        public static void ShowGuide(Transform parent, RuntimeNodeUI style, string selectedTopic = null)
        {
            var win = Open(parent, style);
            if (win == null) return;
            var topics = EventNodeHelp.Topics;
            int idx = 0;
            if (!string.IsNullOrEmpty(selectedTopic))
            {
                for (int i = 0; i < topics.Count; i++)
                {
                    if (string.Equals(topics[i].title, selectedTopic, StringComparison.OrdinalIgnoreCase)) { idx = i; break; }
                }
            }
            win.SelectTopic(idx);
        }
        public static void ShowNode(Transform parent, RuntimeNodeUI style, EventNodeBase node, EventNodeGraph graph)
        {
            var win = Open(parent, style);
            if (win == null) return;
            win.SetPage(EventNodeHelp.Title(node), EventNodeHelp.Details(node, graph));
        }
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        private static void StretchRect(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
}

}
