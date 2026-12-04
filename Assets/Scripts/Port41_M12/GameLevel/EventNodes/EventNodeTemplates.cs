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
using System.IO;

namespace GameLevel.EventNodes
{
    public static class EventNodeTemplates
    {
        public static readonly string[] Names =
        {
            "第5波显示提示", "每5秒获得阳光", "清场后三选一奖励"
        };

        public static EventNodeGraph Create(int index)
        {
            var graph = EventNodeGraph.CreateCurrent();
            switch (index)
            {
                case 0: AddWaveMessage(graph); break;
                case 1: AddSunTimer(graph); break;
                case 2: AddClearReward(graph); break;
            }
            return graph;
        }

        private static void AddWaveMessage(EventNodeGraph graph)
        {
            var wave = graph.AddNode<WaveEventNode>(Vector2.zero);
            var compare = graph.AddNode<CompareIntNode>(new Vector2(320f, -240f));
            var branch = graph.AddNode<BranchNode>(new Vector2(640f, 0f));
            var message = graph.AddNode<ShowTextNode>(new Vector2(960f, 0f));
            message.displayText = "第5波来袭！";
            message.duration = 3f;
            SetInput(compare, compare.valueB_PortName, PortType.Int, "5");
            graph.Connect(wave.nodeId, "波次", compare.nodeId, compare.valueA_PortName);
            graph.Connect(wave.nodeId, "完成", branch.nodeId, branch.trigger_PortName);
            graph.Connect(compare.nodeId, compare.equal_PortName, branch.nodeId, branch.condition_PortName);
            graph.Connect(branch.nodeId, branch.then_PortName, message.nodeId, "trigger");
        }

        private static void AddSunTimer(EventNodeGraph graph)
        {
            var start = graph.AddNode<OnGameStartNode>(Vector2.zero);
            var timer = graph.AddNode<ToggleCycleNode>(new Vector2(320f, 0f));
            var sun = graph.AddNode<GetSunNode>(new Vector2(640f, 0f));
            SetInput(timer, "interval", PortType.Float, "5");
            SetInput(sun, "sunAmount", PortType.Int, "25");
            graph.Connect(start.nodeId, "完成", timer.nodeId, "trigger");
            graph.Connect(timer.nodeId, "cycle", sun.nodeId, "trigger");
        }

        private static void AddClearReward(EventNodeGraph graph)
        {
            var clear = graph.AddNode<OnWaveClearedNode>(Vector2.zero);
            var menu = graph.AddNode<ShowMultipleChoiceMenuNode>(new Vector2(1280f, 0f));
            menu.windowCount = 3;
            menu.closeOnSelection = true;
            var sunOption = graph.AddNode<AddMultipleChoiceOptionNode>(new Vector2(0f, -200f));
            sunOption.title = "获得100阳光";
            sunOption.description = "扩充当前阵容";
            var moneyOption = graph.AddNode<AddMultipleChoiceOptionNode>(new Vector2(400f, -200f));
            moneyOption.title = "获得50金币";
            moneyOption.description = "用于本局金币玩法";
            var plantOption = graph.AddNode<AddMultipleChoiceOptionNode>(new Vector2(800f, -200f));
            plantOption.title = "补充豌豆射手";
            plantOption.description = "向卡槽添加一张豌豆射手";
            plantOption.plantType = PlantType.Peashooter;
            var sun = graph.AddNode<GetSunNode>(new Vector2(0f, -480f));
            SetInput(sun, "sunAmount", PortType.Int, "100");
            var money = graph.AddNode<GetMoneyNode>(new Vector2(400f, -480f));
            SetInput(money, "moneyAmount", PortType.Int, "50");
            var plant = graph.AddNode<AddPlantCardNode>(new Vector2(800f, -480f));
            plant.plantType = PlantType.Peashooter;
            plant.useDefaultData = true;
            graph.Connect(clear.nodeId, "触发", menu.nodeId, "trigger");
            graph.Connect(sunOption.nodeId, "list", moneyOption.nodeId, "list");
            graph.Connect(moneyOption.nodeId, "list", plantOption.nodeId, "list");
            graph.Connect(plantOption.nodeId, "list", menu.nodeId, "options");
            graph.Connect(sunOption.nodeId, "optionSelected", sun.nodeId, "trigger");
            graph.Connect(moneyOption.nodeId, "optionSelected", money.nodeId, "trigger");
            graph.Connect(plantOption.nodeId, "optionSelected", plant.nodeId, "trigger");
        }
        public static EventNodeGraph Extract(EventNodeGraph graph, HashSet<string> ids)
        {
            var copy = graph != null ? graph.Copy() : EventNodeGraph.CreateCurrent();
            if (ids != null)
            {
                copy.nodes.RemoveAll(n => n == null || !ids.Contains(n.nodeId));
                copy.connections.RemoveAll(c => c == null || !ids.Contains(c.sourceNodeId) || !ids.Contains(c.targetNodeId));
            }
            copy.RebuildVariableReferences();
            copy.InvalidateConnections();
            return copy;
        }
        public static List<string> Insert(EventNodeGraph target, EventNodeGraph template, Vector2 offset)
        {
            if (target == null || template == null) throw new InvalidDataException("模板包含无法恢复的节点");
            var copy = template.Copy();
            if (copy?.nodes == null || copy.nodes.Count != template.nodes.Count
                || copy.nodes.Any(node => node == null || string.IsNullOrEmpty(node.nodeId))
                || copy.nodes.Select(node => node.nodeId).Distinct(StringComparer.Ordinal).Count() != copy.nodes.Count)
                throw new InvalidDataException("模板包含无法恢复的节点");
            var idMap = new Dictionary<string, string>(StringComparer.Ordinal);
            var addedIds = new List<string>();
            foreach (var n in copy.nodes)
            {
                string oldId = n.nodeId;
                string newId = Guid.NewGuid().ToString("N");
                idMap[oldId] = newId;
                n.nodeId = newId;
                n.position += offset;
                target.nodes.Add(n);
                addedIds.Add(newId);
            }
            target.InvalidateConnections();
            foreach (var c in copy.connections)
            {
                if (c != null && idMap.TryGetValue(c.sourceNodeId, out var ns) && idMap.TryGetValue(c.targetNodeId, out var nt))
                    target.Connect(ns, c.sourcePortName, nt, c.targetPortName);
            }
            target.PrepareConnections();
            return addedIds;
        }
        public static void SetInput(EventNodeBase node, string port, PortType type, string value)
        {
            if (node == null || string.IsNullOrEmpty(port)) return;
            node.inputDefaults ??= new List<NodeInputDefault>();
            node.inputDefaults.RemoveAll(x => x == null || x.portName == port);
            node.inputDefaults.Add(new NodeInputDefault { portName = port, portType = type, value = value ?? string.Empty });
        }
        public static void WriteFile(string path, string json)
        {
            if (string.IsNullOrEmpty(path)) return;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, json ?? string.Empty);
            if (File.Exists(path)) File.Replace(tmp, path, path + ".bak");
            else File.Move(tmp, path);
        }
    }
}
