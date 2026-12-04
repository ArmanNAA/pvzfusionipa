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

namespace GameLevel.RogueShooting
{
    public sealed class ShootingAlmanacSelectionHint : MonoBehaviour
    {
        private CanvasGroup visibility;

        private static bool HasPurchasedUnlock => GameAPP.config?.shootingData?.hasPurchasedAlmanacUnlock ?? false;

        public ShootingAlmanacSelectionHint()
        {
        }
        private void Awake()
        {
            visibility = GetComponent<CanvasGroup>();
            RefreshVisibility();
        }
        public static GameObject Create(InGameUI ui)
        {
            if (ui == null || HasPurchasedUnlock) return null;
            Canvas.ForceUpdateCanvases();

            var parentTf = ui.Bottom != null && ui.Bottom.transform.parent != null ? ui.Bottom.transform.parent : ui.transform;
            var hintGo = new GameObject("RogueShootingUnlockHint", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(ShootingAlmanacSelectionHint));
            hintGo.layer = ui.gameObject.layer;
            hintGo.transform.SetParent(parentTf, false);

            var cg = hintGo.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            var rt = hintGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            float width = 760f;
            if (parentTf is RectTransform parentRt && parentRt.rect.width > 0f)
                width = Mathf.Min(760f, Mathf.Max(200f, parentRt.rect.width - 48f));
            rt.anchoredPosition = new Vector2(-24f, 128f);
            rt.sizeDelta = new Vector2(width, 124f);

            var img = hintGo.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.231373f);
            img.raycastTarget = false;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.layer = ui.gameObject.layer;
            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            tmp.rectTransform.SetParent(rt, false);
            tmp.rectTransform.anchorMin = Vector2.zero;
            tmp.rectTransform.anchorMax = Vector2.one;
            tmp.rectTransform.offsetMin = new Vector2(16f, 12f);
            tmp.rectTransform.offsetMax = new Vector2(-16f, -12f);
            var font = (ui.LevelName1 != null ? ui.LevelName1.font : null)
                ?? (ui.sun != null ? ui.sun.font : null)
                ?? ui.GetComponentInChildren<TextMeshProUGUI>()?.font
                ?? TMP_Settings.defaultFontAsset;
            if (font != null) tmp.font = font;
            tmp.text = "获取更多植物：图鉴 → 诸神图鉴\n购买一次之后不再显示该界面";
            tmp.enableAutoSizing = true;
            tmp.fontSize = 26f;
            tmp.fontSizeMax = 26f;
            tmp.fontSizeMin = 18f;
            tmp.enableWordWrapping = true;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;

            var hint = hintGo.GetComponent<ShootingAlmanacSelectionHint>();
            hint.visibility = cg;
            hint.RefreshVisibility();
            return hintGo;
        }
        private void RefreshVisibility()
        {
            if (visibility == null) visibility = GetComponent<CanvasGroup>();
            if (visibility == null) return;
            float targetAlpha = (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting && !HasPurchasedUnlock) ? 1f : 0f;
            if (!Mathf.Approximately(visibility.alpha, targetAlpha))
                visibility.alpha = targetAlpha;
        }
        private void Update()
        {
            RefreshVisibility();
        }
    }
}
