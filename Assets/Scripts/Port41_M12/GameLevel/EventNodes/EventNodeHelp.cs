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
    public static class EventNodeHelp
    {
        public class Book
        {
        public Topic[] topics;
        public Entry[] nodes;
        
        public Book() { }
        
        }

        public class Entry
        {
        public string type;
        public string purpose;
        public string usage;
        public string example;
        public string warning;
        
        public Entry() { }
        
        }

        public class Topic
        {
        public string title;
        public string body;
        
        public Topic() { }
        
        }

        private static Book book;
        private static Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

        public static IReadOnlyList<Topic> Topics { get { Load(); return book?.topics ?? Array.Empty<Topic>(); } }

        private static void AppendPorts(StringBuilder text, EventNodeBase node, EventNodeGraph graph, bool input)
        {
            if (text == null || node == null) return;
            var ports = input ? node.GetInputPorts() : node.GetOutputPorts();
            text.AppendLine(input ? "\n<b>输入端口：</b>" : "\n<b>输出端口：</b>");
            if (ports == null || ports.Length == 0) { text.AppendLine("  (无)"); return; }
            foreach (var p in ports)
            {
                if (p != null) text.AppendLine("  • " + PortHint(p, input));
            }
        }
        public static string Details(EventNodeBase node, EventNodeGraph graph)
        {
            if (node == null) return string.Empty;
            Load();
            var sb = new StringBuilder();
            sb.AppendLine($"<b>{Title(node)}</b> ({node.GetType().Name})");
            var e = Get(node);
            if (e != null)
            {
                if (!string.IsNullOrEmpty(e.purpose)) sb.AppendLine("用途：" + Escape(e.purpose));
                if (!string.IsNullOrEmpty(e.usage)) sb.AppendLine("用法：" + Escape(e.usage));
                if (!string.IsNullOrEmpty(e.example)) sb.AppendLine("示例：" + Escape(e.example));
                if (!string.IsNullOrEmpty(e.warning)) sb.AppendLine("注意：" + Escape(e.warning));
            }
            AppendPorts(sb, node, graph, true);
            AppendPorts(sb, node, graph, false);
            return sb.ToString();
        }
        private static string Escape(string value)
        {
            return (value ?? string.Empty).Replace("<", "&lt;").Replace(">", "&gt;");
        }
        public static Entry Get(EventNodeBase node)
        {
            if (node == null) return null;
            Load();
            entries.TryGetValue(node.GetType().Name, out var e);
            return e;
        }
        private static void Load()
        {
            if (book != null) return;
            var ta = Resources.Load<TextAsset>("data/help/LevelCreatorHelp");
            book = ta != null ? JsonUtility.FromJson<Book>(ta.text) : null;
            if (book == null)
            {
                book = new Book
                {
                    topics = new[]
                    {
                        new Topic { title = "快速入门", body = "长按/右键画布可新建事件节点，拖拽端口可建立执行流与数据流连线。" },
                        new Topic { title = "变量节点", body = "从左侧属性面板新建变量后，可拖拽至画布创建读取/设置节点。" },
                        new Topic { title = "分组管理", body = "框选多个节点可创建分组并支持折叠收纳。" }
                    },
                    nodes = Array.Empty<Entry>()
                };
            }
            entries.Clear();
            if (book.nodes != null)
            {
                foreach (var n in book.nodes)
                {
                    if (n != null && !string.IsNullOrEmpty(n.type)) entries[n.type] = n;
                }
            }
        }
        public static string PortHint(PortDefinition port, bool input)
        {
            if (port == null) return string.Empty;
            return $"{port.portName} [{TypeName(port.portType)}]";
        }
        public static string Summary(EventNodeBase node)
        {
            var e = Get(node);
            if (e != null && !string.IsNullOrEmpty(e.purpose)) return e.purpose;
            var info = node != null ? NodeTypeRegistry.GetNodeInfo(node.GetType().Name) : null;
            return info != null ? info.description : string.Empty;
        }
        public static string Title(EventNodeBase node)
        {
            if (node == null) return string.Empty;
            var info = NodeTypeRegistry.GetNodeInfo(node.GetType().Name);
            return info != null && !string.IsNullOrEmpty(info.displayName) ? info.displayName : node.GetType().Name;
        }
        public static string TypeName(PortType type)
        {
            switch (type)
            {
                case PortType.Trigger: return "执行流";
                case PortType.Int: return "整数";
                case PortType.Float: return "小数";
                case PortType.String: return "文本";
                case PortType.Bool: return "布尔";
                case PortType.Vector3: return "坐标";
                case PortType.PlantType: return "植物类型";
                case PortType.ZombieType: return "僵尸类型";
                case PortType.Plant: return "植物实例";
                case PortType.Zombie: return "僵尸实例";
                default: return type.ToString();
            }
        }
    }
}
