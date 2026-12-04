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
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using RouteConfig = PlantEvolution.PlantEvolutionConfigLoader.RouteConfig;
using StageConfig = PlantEvolution.PlantEvolutionConfigLoader.StageConfig;
using NumberField = GameLevel.EventNodes.EventDataEditorWindow.NumberField;
using AlmanacDataLoader = AlmanacData.AlmanacDataLoader;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using Core.RightMenu;
using RhythmGame;
using RhythmGameEditor;
using ZenGarden;
using OpenBLive.Runtime;
using AutoChess;
using UI;
using ButtonState = MainMenu.ButtonState;
using Product = HoverGardenPanel.Product;
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

namespace AlmanacData
{
    public class AlmanacSelectMenu : BaseMenu, IPointerClickHandler
    {
        public GameObject leftShow;
        public UIButton selection;
        public TextMeshProUGUI pageTitle;
        public TextMeshProUGUI mainTitle;
        public TextMeshProUGUI mainText;
        private readonly List<UIButton> entries = new List<UIButton>();
        private readonly List<DetailEntry> details = new List<DetailEntry>();
        private readonly Dictionary<string, int> byTitle = new Dictionary<string, int>(StringComparer.Ordinal);

        [Serializable]
        private sealed class DetailCatalog { public List<DetailEntry> details; }

        [Serializable]
        private sealed class DetailEntry
        {
            public string title;
            public string type;
            public string text;
            public List<DetailLink> link;
        }

        [Serializable]
        private sealed class DetailLink { public string title; }

        public AlmanacSelectMenu()
        {
        }
protected override void Awake()
        {
            base.Awake();
            InitMenu();
        }
public void InitMenu()
        {
            foreach (var entry in entries)
            {
                if (entry == null) continue;
                entry.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(entry.gameObject);
                else DestroyImmediate(entry.gameObject);
            }
            entries.Clear();
            details.Clear();
            byTitle.Clear();
            ReadEntries("DetailStrings");
            ReadEntries("Port41Data/DetailStrings_Port41");

            if (selection != null)
            {
                var scroll = leftShow != null ? leftShow.GetComponent<ScrollRect>() : null;
                var content = scroll != null && scroll.content != null
                    ? (Transform)scroll.content : selection.transform.parent;
                selection.gameObject.SetActive(false);
                if (content != null)
                {
                    for (int i = 0; i < details.Count; i++)
                    {
                        int index = i;
                        var button = Instantiate(selection, content, false);
                        foreach (var label in button.GetComponentsInChildren<TMP_Text>(true))
                            label.text = details[index].title;
                        button.clickEvent = new UnityEvent();
                        button.clickEvent.AddListener(() => SelectEntry(index));
                        button.Interactable = true;
                        button.gameObject.SetActive(true);
                        entries.Add(button);
                    }
                }
            }

            if (details.Count != 0) SelectEntry(0);
            else
            {
                if (mainTitle != null) mainTitle.text = string.Empty;
                if (mainText != null) mainText.text = "暂无可显示的条目";
            }
        }

        private void ReadEntries(string path)
        {
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text)) return;
            var records = JsonUtility.FromJson<DetailCatalog>(asset.text)?.details;
            if (records == null) return;
            foreach (var record in records)
            {
                if (record == null || string.IsNullOrWhiteSpace(record.title) || byTitle.ContainsKey(record.title)) continue;
                byTitle.Add(record.title, details.Count);
                details.Add(record);
            }
        }

        private void SelectEntry(int index)
        {
            if (index < 0 || index >= details.Count) return;
            var detail = details[index];
            if (pageTitle != null && string.IsNullOrWhiteSpace(pageTitle.text))
                pageTitle.text = "图鉴";
            if (mainTitle != null) mainTitle.text = detail.title;
            if (mainText == null) return;
            var builder = new StringBuilder(detail.text ?? string.Empty);
            if (detail.link != null)
            {
                foreach (var link in detail.link)
                    if (link?.title != null && byTitle.TryGetValue(link.title, out int target))
                        builder.Append("\n<link=\"").Append(target).Append("\"><u>").Append(link.title).Append("</u></link>");
            }
            mainText.text = builder.ToString();
            mainText.raycastTarget = true;
            var scroll = mainText.GetComponentInParent<ScrollRect>();
            if (scroll != null)
            {
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData == null || mainText == null || !UIModalInput.CanReceive(this)) return;
            int link = TMP_TextUtilities.FindIntersectingLink(mainText, eventData.position, eventData.pressEventCamera);
            if (link >= 0 && int.TryParse(mainText.textInfo.linkInfo[link].GetLinkID(), out int index))
                SelectEntry(index);
        }
    }
}
