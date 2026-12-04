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
    public class CreateEventObjectNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        private GameObject created;

        public CreateEventObjectNode()
        {
        }
        public override void Execute()
        {
            created = null;
            Vector3 pos = Input("位置", Vector3.zero);
            string name = Input("名称", "EventObject");
            PlantType icon = Input("图标植物", (PlantType)(-1));
            if (!Finite(pos.x) || !Finite(pos.y) || !Finite(pos.z) || name?.Length > 128)
            {
                Complete(false);
                return;
            }
            created = Runtime != null ? Runtime.CreateObject(name, pos) : null;
            if (created == null)
            {
                Complete(false);
                return;
            }
            if (GameAPP.plantPrefab != null && GameAPP.plantPrefab.TryGetValue((int)icon, out var pref) && pref != null)
            {
                var pSr = pref.GetComponentInChildren<SpriteRenderer>();
                if (pSr != null && pSr.sprite != null)
                {
                    var renderer = created.AddComponent<SpriteRenderer>();
                    renderer.sprite = pSr.sprite;
                    renderer.sortingLayerName = "particle11";
                }
            }
            Complete(true);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("名称", PortType.String, PortDirection.Input), new PortDefinition("位置", PortType.Vector3, PortDirection.Input), new PortDefinition("图标植物", PortType.PlantType, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("完成", PortType.Trigger, PortDirection.Output), new PortDefinition("失败", PortType.Trigger, PortDirection.Output), new PortDefinition("对象", PortType.GameObject, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            if (port == "对象") return Result(created, fallback);
            return fallback;
        }
    }
}
