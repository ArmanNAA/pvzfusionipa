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
    public class RemoveTravelEntryNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        public EventTravelEntryKind kind;
        private bool removed;

        public RemoveTravelEntryNode()
        {
        }
        public override void Execute()
        {
            removed = false;
            var mgr = TravelMgr.Instance;
            string val = Input("名称或编号", string.Empty);
            if (mgr?.data != null)
            {
                if (kind == EventTravelEntryKind.普通词条 && TryParseEntry(mgr, val, mgr.data.advBuffs, out var ab))
                    removed = mgr.RemoveNormalBuff(ab);
                else if (kind == EventTravelEntryKind.究极词条 && TryParseEntry(mgr, val, mgr.data.ultiBuffs, out var ub))
                {
                    removed = mgr.data.ultiBuffs.Remove(ub);
                    if (removed) mgr.UpdateSynergies();
                }
                else if (kind == EventTravelEntryKind.僵尸词条 && TryParseEntry(mgr, val, mgr.data.travelDebuffs, out var db))
                    removed = mgr.RemoveDebuff(db);
            }
            Complete(removed);
        }
        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort("触发"), InputPort("名称或编号", PortType.String, legacyName: "词条")
        };
        public override PortDefinition[] GetOutputPorts() => new[] { OutputPort("完成"), OutputPort("失败"), OutputPort("已移除", PortType.Bool) };
        public override T GetPortValue<T>(string port, T fallback) => port == "已移除" ? Result(removed, fallback) : fallback;
        public override int ShowEditorUI(RuntimeNodeUI ui) => NodeEditorControls.Enum(ui, kind, value => kind = value);
        private static bool TryParseEntry<T>(TravelMgr manager, string value, IEnumerable<T> entries, out T entry) where T : struct, Enum
        {
            entry = default;
            if (entries == null || string.IsNullOrWhiteSpace(value)) return false;
            string name = value.Trim();
            if (Enum.TryParse<T>(name, true, out entry)) return true;
            foreach (var candidate in entries)
            {
                if (!string.Equals(manager.GetText(candidate), name, StringComparison.Ordinal)) continue;
                entry = candidate;
                return true;
            }
            return false;
        }
    }
}
