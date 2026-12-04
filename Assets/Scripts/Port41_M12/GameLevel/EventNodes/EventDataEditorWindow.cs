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
    public class EventDataEditorWindow : MonoBehaviour
    {
        public sealed class NumberField
        {
        public string Name;
        public float Value;
        public bool Integer;
        public float Minimum;
        public float Maximum;
        public Action<float> Set;
        
        public NumberField() { }
        
        }

        private static EventDataEditorWindow current;
        private const int pageSize = 8;
        private RuntimeNodeUI style;
        private ListVariableAsset asset;
        private Action changed;
        private RectTransform content;
        private RectTransform rows;
        private TextMeshProUGUI status;
        private TMP_Dropdown types;
        private int page;

        public static bool IsOpen => current != null && current.gameObject.activeInHierarchy;

        public EventDataEditorWindow()
        {
        }
        private void Build()
        {
            var rt = gameObject.GetComponent<RectTransform>();
            if (rt == null)
            {
                rt = gameObject.AddComponent<RectTransform>();
            }
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.55f);

            content = EvolutionCardPanel.MakeRect("DataEditorPanel", transform);
            content.anchorMin = new Vector2(0.2f, 0.15f);
            content.anchorMax = new Vector2(0.8f, 0.85f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            content.gameObject.AddComponent<Image>().color = new Color32(42, 46, 56, 245);

            rows = EvolutionCardPanel.MakeRect("Rows", content);
            rows.anchorMin = new Vector2(0.03f, 0.12f);
            rows.anchorMax = new Vector2(0.97f, 0.86f);
            rows.offsetMin = Vector2.zero;
            rows.offsetMax = Vector2.zero;

            status = Label(content, "", 20f, -24f, 400f, 34f, 22);
            Button(content, "关闭", -60f, -24f, 96f, Close);
            if (asset == null) return;

            var typePrefab = style != null ? style.dropdownPrefab : null;
            if (typePrefab != null)
            {
                var typeObject = Instantiate(typePrefab, content, false);
                types = typeObject.GetComponent<TMP_Dropdown>();
                if (types != null)
                {
                    Place(types.transform as RectTransform, 20f, -61f, 140f, 30f);
                    var typeValues = (EventListValueType[])Enum.GetValues(typeof(EventListValueType));
                    types.ClearOptions();
                    types.AddOptions(Enum.GetNames(typeof(EventListValueType)).ToList());
                    NodeEditorControls.ConfigureDropdown(types);
                    types.SetValueWithoutNotify(Mathf.Max(0, Array.IndexOf(typeValues, asset.valueType)));
                    types.onValueChanged.RemoveAllListeners();
                    types.onValueChanged.AddListener(index =>
                    {
                        if (index < 0 || index >= typeValues.Length || asset.valueType == typeValues[index]) return;
                        if (asset.values?.Count > 0)
                        {
                            types.SetValueWithoutNotify(Mathf.Max(0, Array.IndexOf(typeValues, asset.valueType)));
                            return;
                        }
                        asset.valueType = typeValues[index];
                        changed?.Invoke();
                        RefreshRows();
                    });
                }
            }
            Button(content, "添加", -370f, -24f, 76f, AddListItem);
            Button(content, "上一页", -277f, -24f, 84f, () => { page--; RefreshRows(); });
            Button(content, "下一页", -180f, -24f, 84f, () => { page++; RefreshRows(); });
        }
        private void BuildNumbers(string title, List<NumberField> fields)
        {
            if (status != null) status.text = title ?? string.Empty;
            if (rows == null || fields == null) return;
            for (int i = rows.childCount - 1; i >= 0; i--) Destroy(rows.GetChild(i).gameObject);

            var viewport = rows;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            rows = scroll.content = EvolutionCardPanel.MakeRect("Fields", viewport);
            rows.anchorMin = new Vector2(0f, 1f);
            rows.anchorMax = rows.pivot = Vector2.one;
            rows.sizeDelta = new Vector2(0f, fields.Count * 44f + 24f);
            float y = -10f;
            foreach (var f in fields)
            {
                if (f == null) continue;
                Label(rows, f.Name, 20f, y, 220f, 36f, 18);
                var ir = EvolutionCardPanel.MakeRect($"Input_{f.Name}", rows);
                Place(ir, 250f, y, 180f, 34f);
                ir.gameObject.AddComponent<Image>().color = new Color32(28, 32, 40, 255);
                var inp = ir.gameObject.AddComponent<TMP_InputField>();
                var txt = TextOnControl(ir, f.Value.ToString(f.Integer ? "0" : "0.##", System.Globalization.CultureInfo.InvariantCulture), 18f, Color.white, TextAlignmentOptions.MidlineLeft);
                inp.textViewport = ir;
                inp.textComponent = txt;
                inp.SetTextWithoutNotify(txt.text);
                var captured = f;
                inp.onEndEdit.AddListener(s =>
                {
                    if (TryNumber(s, captured, out float v))
                        captured.Set?.Invoke(v);
                });
                y -= 44f;
            }
        }
        private TheButton Button(Transform parent, string text, float x, float y, float width, Action action)
        {
            var rt = EvolutionCardPanel.MakeRect($"Btn_{text}", parent);
            Place(rt, x, y, width, 34f);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color32(72, 92, 128, 255);
            var btn = rt.gameObject.AddComponent<TheButton>();
            btn.image = img;
            btn.theEvent = new UnityEvent();
            if (action != null) btn.theEvent.AddListener(() => action());
            var lbl = TextOnControl(rt, text ?? string.Empty, 18f, Color.white, TextAlignmentOptions.Center);
            lbl.raycastTarget = false;
            return btn;
        }
        private static TextMeshProUGUI TextOnControl(RectTransform parent, string value, float size, Color color, TextAlignmentOptions alignment)
        {
            var child = EvolutionCardPanel.MakeRect("Text", parent);
            InGameHudControls.Stretch(child);
            return EvolutionCardPanel.MakeText(child, value, size, color, alignment);
        }

        public void Close()
        {
            if (current == this) current = null;
            Destroy(gameObject);
        }
        private TextMeshProUGUI Label(Transform parent, string text, float x, float y, float width, float height, int size = 24)
        {
            var rt = EvolutionCardPanel.MakeRect("Label", parent);
            Place(rt, x, y, width, height);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? string.Empty;
            tmp.fontSize = size;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            if (rect == null) return;
            bool rightAnchored = x < 0f;
            rect.anchorMin = rect.anchorMax = new Vector2(rightAnchored ? 1f : 0f, 1f);
            rect.pivot = new Vector2(rightAnchored ? 1f : 0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
        private void RefreshRows()
        {
            if (rows == null || asset == null) return;
            for (int i = rows.childCount - 1; i >= 0; i--)
            {
                var child = rows.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            int total = asset.values?.Count ?? 0;
            int lastPage = Mathf.Max(0, (total - 1) / pageSize);
            page = Mathf.Clamp(page, 0, lastPage);
            if (status != null) status.text = $"{asset.name} - {total} 项 - {page + 1}/{lastPage + 1}";
            int start = page * pageSize;
            int end = Math.Min(total, start + pageSize);
            float y = -20f;
            for (int i = start; i < end; i++)
            {
                int index = i;
                var item = asset.values[index] ?? new EventListValue();
                Label(rows, $"[{index}]", 20f, y, 52f, 34f, 18);
                var input = CreateListInput(76f, y, item.ToEditorText(asset.valueType));
                input.onEndEdit.AddListener(value =>
                {
                    if (index >= asset.values.Count) return;
                    if (EventListValue.TryParse(asset.valueType, value, out var parsed))
                    {
                        asset.values[index] = parsed;
                        changed?.Invoke();
                    }
                    else input.SetTextWithoutNotify(asset.values[index]?.ToEditorText(asset.valueType) ?? string.Empty);
                });
                Button(rows, "删除", -24f, y, 80f, () =>
                {
                    if (asset.values == null || index < 0 || index >= asset.values.Count) return;
                    asset.values.RemoveAt(index);
                    changed?.Invoke();
                    RefreshRows();
                });
                y -= 42f;
            }
        }
        private void AddListItem()
        {
            if (!asset.Mutate(ListVariableAsset.Append, -1, null)) return;
            page = (asset.values.Count - 1) / pageSize;
            changed?.Invoke();
            RefreshRows();
        }
        private TMP_InputField CreateListInput(float x, float y, string value)
        {
            TMP_InputField input = null;
            if (style != null && style.inputFieldPrefab != null)
            {
                var instance = Instantiate(style.inputFieldPrefab, rows, false);
                input = instance.GetComponent<TMP_InputField>();
                if (input == null) Destroy(instance);
            }
            if (input == null)
            {
                var rect = EvolutionCardPanel.MakeRect("ListValue", rows);
                rect.gameObject.AddComponent<Image>().color = new Color32(28, 32, 40, 255);
                input = rect.gameObject.AddComponent<TMP_InputField>();
                input.textComponent = TextOnControl(rect, string.Empty, 18f, Color.white, TextAlignmentOptions.MidlineLeft);
                input.textViewport = rect;
            }
            Place(input.transform as RectTransform, x, y, 220f, 34f);
            input.onEndEdit.RemoveAllListeners();
            input.SetTextWithoutNotify(value ?? string.Empty);
            return input;
        }
        public static void ShowList(Transform parent, RuntimeNodeUI style, ListVariableAsset asset, Action changed)
        {
            if (current != null) current.Close();
            if (parent == null || asset == null) return;
            var go = new GameObject("EventDataEditorWindow", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var win = go.AddComponent<EventDataEditorWindow>();
            var editor = RuntimeEventNodeEditor.Instance;
            win.style = style != null ? style : editor?.nodePrefab?.GetComponent<RuntimeNodeUI>();
            win.asset = asset;
            win.changed = changed ?? (editor != null ? new Action(editor.CaptureHistory) : null);
            current = win;
            win.Build();
            win.RefreshRows();
        }
        public static void ShowNumbers(Transform parent, RuntimeNodeUI style, string title, List<NumberField> fields)
        {
            if (current != null) current.Close();
            if (parent == null) return;
            var go = new GameObject("EventDataEditorWindow", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var win = go.AddComponent<EventDataEditorWindow>();
            win.style = style;
            current = win;
            win.Build();
            win.BuildNumbers(title, fields);
        }
        public static bool TryNumber(string text, NumberField field, out float value)
        {
            if (float.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value)
                && !float.IsNaN(value) && !float.IsInfinity(value))
            {
                if (field != null)
                {
                    if (field.Maximum > field.Minimum) value = Mathf.Clamp(value, field.Minimum, field.Maximum);
                    if (field.Integer) value = Mathf.Round(value);
                }
                return true;
            }
            value = field != null ? field.Value : 0f;
            return false;
        }
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
        }
    }
}
