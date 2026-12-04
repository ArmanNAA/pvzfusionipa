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
    public class GetTravelEntryNode : EventNodeBase
    {
        public BuffType buffType = BuffType.AdvancedBuff;
        public int entryIndex;
        public string trigger_PortName = "触发";

        public GetTravelEntryNode()
        {
        }
        public override void Execute()
        {
            var manager = TravelMgr.Instance;
            if (manager == null) return;
            object entry;
            switch (buffType)
            {
                case BuffType.AdvancedBuff:
                    var normal = (AdvBuff)entryIndex;
                    manager.GetNormalBuff(normal);
                    entry = normal;
                    break;
                case BuffType.UltimateBuff:
                    var ultimate = (UltiBuff)entryIndex;
                    manager.GetUltiBuff(ultimate);
                    entry = ultimate;
                    break;
                case BuffType.Debuff:
                    var debuff = (TravelDebuff)entryIndex;
                    manager.GetDebuff(debuff);
                    entry = debuff;
                    break;
                default:
                    return;
            }
            InGameText.Instance?.ShowText($"获得词条：{manager.GetText(entry)}", 5f, -400f);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger") };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return Array.Empty<PortDefinition>();
        }
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            int c = NodeEditorControls.Enum(ui, buffType, value => buffType = value);
            c += NodeEditorControls.Text(ui, "词条ID", entryIndex.ToString(), s =>
            {
                if (int.TryParse(s, out int v)) entryIndex = v;
                else if (InGameText.Instance != null) InGameText.Instance.ShowText("输入不合法", 3f, -400f);
            });
            return c;
        }
    }
}
