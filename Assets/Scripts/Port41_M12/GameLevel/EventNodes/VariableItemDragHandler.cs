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
    public class VariableItemDragHandler : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler
    {
        private VariableAsset draggedAsset;

        public VariableItemDragHandler()
        {
        }
        public VariableAsset GetDraggedAsset() => draggedAsset;
        public virtual void OnBeginDrag(PointerEventData eventData)
        {
            if (draggedAsset == null) EventNodeDebug.LogWarning("[VariableItemDragHandler] 没有可拖拽的Asset");
        }
        public virtual void OnDrag(PointerEventData eventData)
        {
        }
        public virtual void OnEndDrag(PointerEventData eventData)
        {
        }
        public void SetAsset(VariableAsset asset) { draggedAsset = asset; }
    }
}
