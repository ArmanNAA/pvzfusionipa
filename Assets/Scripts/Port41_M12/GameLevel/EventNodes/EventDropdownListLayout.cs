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
    public class EventDropdownListLayout : MonoBehaviour
    {
        private RectTransform rect;
        private Canvas canvas;
        private readonly Vector3[] corners = new Vector3[4];

        public EventDropdownListLayout()
        {
        }
        private void LateUpdate()
        {
            if (rect == null || canvas == null) return;
            var canvasRt = canvas.transform as RectTransform;
            if (canvasRt == null) return;
            rect.GetWorldCorners(corners);
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                Vector3 local = canvasRt.InverseTransformPoint(corners[i]);
                if (local.y < minY) minY = local.y;
                if (local.x > maxX) maxX = local.x;
            }
            var cRect = canvasRt.rect;
            Vector2 delta = Vector2.zero;
            if (minY < cRect.yMin) delta.y = cRect.yMin - minY;
            if (maxX > cRect.xMax) delta.x = cRect.xMax - maxX;
            if (delta != Vector2.zero) rect.position += canvasRt.TransformVector(delta);
        }
        private void OnEnable()
        {
            rect = GetComponent<RectTransform>();
            canvas = GetComponentInParent<Canvas>();
        }
    }
}
