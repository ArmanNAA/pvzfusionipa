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
    public class GetTravelBuffNode : EventNodeBase
    {
        [SerializeReference]
        public object buff;
        public string trigger_PortName = "触发";
        public string onSuccess_PortName = "成功";

        public GetTravelBuffNode()
        {
        }
        public override void Execute()
        {
            if (TravelMgr.Instance != null)
            {
                if (buff is AdvBuff ab) TravelMgr.Instance.GetNormalBuff(ab);
                else if (buff is TravelDebuff td) TravelMgr.Instance.GetDebuff(td);
                else if (buff is InvestBuff ib) TravelMgr.Instance.GetInvestBuff(ib);
                else if (buff is int id) TravelMgr.Instance.GetNormalBuff(id);
            }
            TriggerConnectedNodes(string.IsNullOrEmpty(onSuccess_PortName) ? "成功" : onSuccess_PortName);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger") };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { OutputPort(string.IsNullOrEmpty(onSuccess_PortName) ? "成功" : onSuccess_PortName, legacyName: "onSuccess") };
        }
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            if (ui == null) return 0;
            string raw = buff != null && TravelMgr.Instance != null ? TravelMgr.Instance.GetText(buff) : "未设置";
            string shortTxt = !string.IsNullOrEmpty(raw) ? (Lawnf.Before(raw, "：") ?? raw) : "未设置";
            int count = NodeEditorControls.Text(ui, "词条", shortTxt, s => { if (buff == null && int.TryParse(s, out int id)) buff = id; });
            return count;
        }
    }
}
