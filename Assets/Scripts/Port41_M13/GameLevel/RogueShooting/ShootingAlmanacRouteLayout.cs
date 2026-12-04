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
    public sealed class ShootingAlmanacRouteLayout : LayoutGroup
    {
        public float spacing;
        public float rowSpacing;

        public ShootingAlmanacRouteLayout()
        {
        }
        private float Arrange(int axis)
        {
            float available = rectTransform.rect.width - padding.horizontal;
            if (available <= 0f) available = 800f;
            float x = padding.left;
            float y = padding.top;
            float rowHeight = 0f;
            for (int i = 0; i < rectChildren.Count; i++)
            {
                var child = rectChildren[i];
                if (child == null) continue;
                float w = ChildWidth(child);
                float h = Mathf.Max(LayoutUtility.GetMinHeight(child), LayoutUtility.GetPreferredHeight(child), child.rect.height, 64f);
                if (i > 0 && (x - padding.left + w) > available)
                {
                    x = padding.left;
                    y += rowHeight + rowSpacing;
                    rowHeight = 0f;
                }
                if (axis == 0) SetChildAlongAxis(child, 0, x, w);
                else SetChildAlongAxis(child, 1, y, h);
                x += w + spacing;
                if (h > rowHeight) rowHeight = h;
            }
            return padding.vertical + y - padding.top + rowHeight;
        }
        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            float maxW = padding.horizontal;
            float lineW = 0f;
            for (int i = 0; i < rectChildren.Count; i++)
            {
                float cw = ChildWidth(rectChildren[i]);
                lineW += cw + (i > 0 ? spacing : 0f);
                if (lineW > maxW) maxW = lineW;
            }
            SetLayoutInputForAxis(padding.horizontal + 64f, maxW + padding.horizontal, 0f, 0);
        }
        public override void CalculateLayoutInputVertical()
        {
            float h = Arrange(1);
            SetLayoutInputForAxis(h, h, 0f, 1);
        }
        private static float ChildWidth(RectTransform child)
        {
            if (child == null) return 64f;
            return Mathf.Max(LayoutUtility.GetMinWidth(child), LayoutUtility.GetPreferredWidth(child), child.rect.width, 64f);
        }
        public override void SetLayoutHorizontal()
        {
            Arrange(0);
        }
        public override void SetLayoutVertical()
        {
            Arrange(1);
        }
    }
}
