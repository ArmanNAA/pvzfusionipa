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
    public class SinglePlantTypeListNode : EventNodeBase
    {
        public PlantType plantType = (PlantType)(-1);
        public string plantTypeList_PortName = "植物类型列表";
        private List<PlantType> cachedList = new List<PlantType>();

        public SinglePlantTypeListNode()
        {
        }
        public override PortDefinition[] GetInputPorts()
        {
            return Array.Empty<PortDefinition>();
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(plantTypeList_PortName) ? "植物类型列表" : plantTypeList_PortName,
                PortType.PlantTypeList, legacyName: "plantTypeList") };
        }
        public override T GetPortValue<T>(string portName, T defaultValue)
        {
            if (portName != (string.IsNullOrEmpty(plantTypeList_PortName) ? "植物类型列表" : plantTypeList_PortName)
                && portName != "plantTypeList") return defaultValue;
            cachedList ??= new List<PlantType>();
            if ((int)plantType == -1)
                cachedList.Clear();
            else if (cachedList.Count != 1 || cachedList[0] != plantType)
            {
                cachedList.Clear();
                cachedList.Add(plantType);
            }
            return ConvertValue(cachedList, defaultValue);
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
            cachedList ??= new List<PlantType>();
            cachedList.Clear();
        }
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            if (ui == null) return 0;
            string pName = Lawnf.GetName(plantType);
            if (string.IsNullOrEmpty(pName)) pName = plantType.ToString();
            int rows = NodeEditorControls.Text(ui, "植物类型", pName, s => { if (Enum.TryParse<PlantType>(s, true, out var pt)) plantType = pt; });
            return rows;
        }
    }
}
