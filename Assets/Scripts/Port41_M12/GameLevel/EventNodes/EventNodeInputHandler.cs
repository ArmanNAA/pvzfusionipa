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
    public static class EventNodeInputHandler
    {
        public static class Canvas
        {
        
        public static void HandleDropVariableAsset(EventNodeCanvas canvas, PointerEventData eventData) => EventNodeCanvasInputHandler.HandleDropVariableAsset(canvas, eventData);
        
        public static void HandleScrollZoom(EventNodeCanvas canvas, PointerEventData eventData) => EventNodeCanvasInputHandler.HandleScrollZoom(canvas, eventData);
        
        public static void OnBeginDrag(EventNodeCanvas canvas, PointerEventData eventData)
        {
            if (canvas == null || eventData == null) return;
            if (eventData.button == PointerEventData.InputButton.Middle || eventData.button == PointerEventData.InputButton.Right)
                EventNodeCanvasInputHandler.BeginPan(canvas);
            else
                EventNodeCanvasInputHandler.BeginBoxSelection(canvas, EventNodeCanvasInputHandler.GetPositionOnCanvas(canvas, eventData));
        }
        
        public static void OnDrag(EventNodeCanvas canvas, PointerEventData eventData)
        {
            if (canvas == null || eventData == null) return;
            if (canvas.isDragging) EventNodeCanvasInputHandler.UpdatePan(canvas, eventData.delta);
            else if (canvas.isBoxSelecting) EventNodeCanvasInputHandler.UpdateBoxSelection(canvas, EventNodeCanvasInputHandler.GetPositionOnCanvas(canvas, eventData));
        }
        
        public static void OnEndDrag(EventNodeCanvas canvas, PointerEventData eventData)
        {
            if (canvas == null) return;
            if (canvas.isDragging) EventNodeCanvasInputHandler.EndPan(canvas);
            if (canvas.isBoxSelecting) EventNodeCanvasInputHandler.EndBoxSelection(canvas);
        }
        
        public static void OnPointerClick(EventNodeCanvas canvas, PointerEventData eventData)
        {
            if (canvas == null || eventData == null) return;
            if (eventData.button == PointerEventData.InputButton.Right) EventNodeCanvasInputHandler.HandleRightClick(canvas, eventData);
            else if (eventData.button == PointerEventData.InputButton.Left) EventNodeCanvasInputHandler.HandleLeftClick(canvas, eventData);
        }
        
        }

        public static class Group
        {
        
        public static void OnBeginDrag(NodeGroupUI groupUI, PointerEventData eventData) => NodeGroupUIInputHandler.BeginDragGroup(groupUI, eventData);
        
        public static void OnDrag(NodeGroupUI groupUI, PointerEventData eventData) => NodeGroupUIInputHandler.DragGroup(groupUI, eventData);
        
        public static void OnDrop(NodeGroupUI groupUI, PointerEventData eventData) => NodeGroupUIInputHandler.HandleDropNode(groupUI, eventData);
        
        public static void OnEndDrag(NodeGroupUI groupUI, PointerEventData eventData) => NodeGroupUIInputHandler.EndDragGroup(groupUI, eventData);
        
        public static void OnPointerClick(NodeGroupUI groupUI, PointerEventData eventData) => NodeGroupUIInputHandler.HandleGroupClick(groupUI, eventData);
        
        }

        public static class Node
        {
        
        public static void OnBeginDrag(RuntimeNodeUI nodeUI, PointerEventData eventData) => RuntimeNodeUIInputHandler.BeginDragNode(nodeUI, eventData);
        
        public static void OnDrag(RuntimeNodeUI nodeUI, PointerEventData eventData) => RuntimeNodeUIInputHandler.DragNode(nodeUI, eventData);
        
        public static void OnEndDrag(RuntimeNodeUI nodeUI, PointerEventData eventData) => RuntimeNodeUIInputHandler.EndDragNode(nodeUI);
        
        public static void OnPointerClick(RuntimeNodeUI nodeUI, PointerEventData eventData) => RuntimeNodeUIInputHandler.HandleNodeClick(nodeUI, eventData);
        
        }

        public static class Port
        {
        
        public static void OnBeginDrag(RuntimePortUI portUI, PointerEventData eventData) => RuntimePortUIInputHandler.BeginDragPort(portUI, eventData);
        
        public static void OnDrag(RuntimePortUI portUI, PointerEventData eventData) => RuntimePortUIInputHandler.DragPort(portUI, eventData);
        
        public static void OnEndDrag(RuntimePortUI portUI, PointerEventData eventData) => RuntimePortUIInputHandler.EndDragPort(portUI, eventData);
        
        }

    }
}
