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
    public static class NodeEditorControls
    {
        public static void ConfigureDropdown(TMP_Dropdown dropdown)
        {
            if (dropdown == null) return;
            var label = dropdown.captionText;
            if (label != null)
            {
                label.richText = false;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.fontSizeMin = 11f;
                label.fontSizeMax = 14f;
                label.enableAutoSizing = true;
            }
            if (dropdown.TryGetComponent<RectTransform>(out var rt))
                rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 180f), 28f);
        }
        public static int Enum<T>(RuntimeNodeUI ui, T value, Action<T> changed)
        {
            if (ui == null || ui.dropdownPrefab == null || ui.valueEditContainer == null) return 0;
            var go = UnityEngine.Object.Instantiate(ui.dropdownPrefab, ui.valueEditContainer, false);
            var dd = go.GetComponent<TMP_Dropdown>();
            if (dd != null)
            {
                var names = System.Enum.GetNames(typeof(T));
                dd.ClearOptions();
                dd.AddOptions(names.ToList());
                var vals = (T[])System.Enum.GetValues(typeof(T));
                int idx = Array.IndexOf(vals, value);
                if (idx >= 0) dd.SetValueWithoutNotify(idx);
                ConfigureDropdown(dd);
                dd.onValueChanged.RemoveAllListeners();
                dd.onValueChanged.AddListener(i =>
                {
                    if (i >= 0 && i < vals.Length) changed?.Invoke(vals[i]);
                });
            }
            return 1;
        }
        public static int Text(RuntimeNodeUI ui, string label, string value, Action<string> changed)
        {
            if (ui == null || ui.inputFieldPrefab == null || ui.valueEditContainer == null) return 0;
            if (!string.IsNullOrEmpty(label))
            {
                var captionRect = EvolutionCardPanel.MakeRect("TextFieldLabel", ui.valueEditContainer);
                captionRect.sizeDelta = new Vector2(180f, 28f);
                var caption = EvolutionCardPanel.MakeText(captionRect, label, 14f, Color.white, TextAlignmentOptions.MidlineLeft);
                caption.fontSizeMin = 11f;
            }
            var go = UnityEngine.Object.Instantiate(ui.inputFieldPrefab, ui.valueEditContainer, false);
            var input = go.GetComponent<TMP_InputField>();
            if (input != null)
            {
                input.contentType = TMP_InputField.ContentType.Standard;
                input.lineType = TMP_InputField.LineType.SingleLine;
                input.SetTextWithoutNotify(value ?? string.Empty);
                input.onValueChanged.RemoveAllListeners();
                input.onValueChanged.AddListener(s => changed?.Invoke(s));
            }
            return string.IsNullOrEmpty(label) ? 1 : 2;
        }
    }
}
