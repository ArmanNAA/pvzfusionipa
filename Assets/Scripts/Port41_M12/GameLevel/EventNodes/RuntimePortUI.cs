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
    public class RuntimePortUI : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler
    {
        [Header("UI组件")]
        public Image portImage;
        public TextMeshProUGUI portNameText;

        public RuntimeEventNodeEditor Editor { get; private set; }
        public bool IsInput { get; private set; }
        public RuntimeNodeUI NodeUI { get; private set; }
        public PortDefinition Port { get; private set; }

        public RuntimePortUI()
        {
        }
        private Color GetPortColor(PortType type)
        {
            switch (type)
            {
                case PortType.Trigger: return Color.white;
                case PortType.Int:
                case PortType.IntVariable: return new Color(0.2f, 0.85f, 0.7f, 1f);
                case PortType.Float:
                case PortType.FloatVariable: return new Color(0.4f, 0.9f, 0.35f, 1f);
                case PortType.Bool:
                case PortType.BoolVariable: return new Color(0.95f, 0.3f, 0.3f, 1f);
                case PortType.String:
                case PortType.StringVariable: return new Color(0.95f, 0.55f, 0.9f, 1f);
                default: return new Color(0.45f, 0.7f, 1f, 1f);
            }
        }
        private string GetPortTypeShortName(PortType type) => EventNodeHelp.TypeName(type);
        public void Initialize(PortDefinition port, bool isInput, RuntimeNodeUI nodeUI, RuntimeEventNodeEditor editor)
        {
            Port = port;
            IsInput = isInput;
            NodeUI = nodeUI;
            Editor = editor;
            if (portImage != null && port != null) portImage.color = GetPortColor(port.portType);
            if (portNameText != null && port != null) portNameText.text = port.portName ?? GetPortTypeShortName(port.portType);
        }
        public virtual void OnBeginDrag(PointerEventData eventData) => EventNodeInputHandler.Port.OnBeginDrag(this, eventData);
        public virtual void OnDrag(PointerEventData eventData) => EventNodeInputHandler.Port.OnDrag(this, eventData);
        public virtual void OnEndDrag(PointerEventData eventData) => EventNodeInputHandler.Port.OnEndDrag(this, eventData);
    }
}
