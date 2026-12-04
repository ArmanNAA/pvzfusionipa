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
    public static class RuntimePortUIInputHandler
    {
        private static bool ArePortsCompatible(RuntimePortUI port1, RuntimePortUI port2)
        {
            if (port1 == null || port2 == null || port1.IsInput == port2.IsInput) return false;
            if (port1.NodeUI == port2.NodeUI) return false;
            return port1.Port != null && port2.Port != null && port1.Port.portType == port2.Port.portType;
        }
        public static void BeginDragPort(RuntimePortUI portUI, PointerEventData eventData)
        {
            if (portUI?.Editor != null && portUI.Port != null)
                portUI.Editor.StartPortDrag(portUI.NodeUI, portUI.Port, portUI.IsInput);
        }
        private static void ConnectToTargetPort(RuntimePortUI sourcePort, RuntimePortUI targetPort)
        {
            if (sourcePort?.Editor == null || !ArePortsCompatible(sourcePort, targetPort)) return;
            if (sourcePort.IsInput) sourcePort.Editor.ConnectNodes(targetPort.NodeUI, targetPort.Port, sourcePort.NodeUI, sourcePort.Port);
            else sourcePort.Editor.ConnectNodes(sourcePort.NodeUI, sourcePort.Port, targetPort.NodeUI, targetPort.Port);
        }
        public static void DragPort(RuntimePortUI portUI, PointerEventData eventData)
        {
        }
        public static void EndDragPort(RuntimePortUI portUI, PointerEventData eventData)
        {
            if (portUI == null || eventData == null) return;
            var hit = eventData.pointerCurrentRaycast.gameObject?.GetComponentInParent<RuntimePortUI>();
            if (hit != null && ArePortsCompatible(portUI, hit))
                ConnectToTargetPort(portUI, hit);
            else if (portUI.Port != null)
                ShowPortContextMenu(portUI, eventData);
            portUI.Editor?.DestroyTempConnectionLine();
        }
        private static void ShowPortContextMenu(RuntimePortUI portUI, PointerEventData eventData)
        {
            if (portUI?.Editor != null && portUI.Port != null)
                portUI.Editor.ShowContextMenuForPort(portUI.NodeUI, portUI.Port, portUI.IsInput, eventData.position);
        }
    }
}
