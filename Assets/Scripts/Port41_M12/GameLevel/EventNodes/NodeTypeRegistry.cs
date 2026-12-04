using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameLevel.EventNodes
{
    public class NodeTypeRegistry
    {
        private static readonly Dictionary<string, NodeTypeInfo> nodeTypes = new Dictionary<string, NodeTypeInfo>(StringComparer.Ordinal);
        private static readonly Dictionary<string, List<NodeTypeInfo>> categorizedNodes = new Dictionary<string, List<NodeTypeInfo>>(StringComparer.Ordinal);
        private static bool initialized;

        public NodeTypeRegistry()
        {
        }

        private static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            RegisterBuiltInNodes();
            RegisterSuggestionNodes();
        }

        public static EventNodeBase CreateNode(string typeName)
        {
            if (string.IsNullOrWhiteSpace(typeName)) return null;
            EnsureInitialized();
            foreach (var type in typeof(EventNodeBase).Assembly.GetTypes())
            {
                if (type.IsAbstract || !typeof(EventNodeBase).IsAssignableFrom(type)) continue;
                if (string.Equals(type.Name, typeName, StringComparison.Ordinal) ||
                    string.Equals(type.FullName, typeName, StringComparison.Ordinal))
                {
                    if (Activator.CreateInstance(type) is EventNodeBase node)
                    {
                        node.nodeType = type.Name;
                        if (string.IsNullOrEmpty(node.nodeName)) node.nodeName = type.Name;
                        return node;
                    }
                }
            }
            return null;
        }

        public static IEnumerable<string> GetAllCategories()
        {
            EnsureInitialized();
            return categorizedNodes.Keys;
        }

        public static IEnumerable<NodeTypeInfo> GetAllNodeTypes()
        {
            EnsureInitialized();
            return nodeTypes.Values;
        }

        public static NodeTypeInfo GetNodeInfo(string typeName)
        {
            if (string.IsNullOrWhiteSpace(typeName)) return null;
            EnsureInitialized();
            if (nodeTypes.TryGetValue(typeName, out var info)) return info;
            int dot = typeName.LastIndexOf('.');
            if (dot >= 0 && dot + 1 < typeName.Length && nodeTypes.TryGetValue(typeName.Substring(dot + 1), out var shortInfo))
                return shortInfo;
            return null;
        }

        public static IEnumerable<NodeTypeInfo> GetNodesByCategory(string category)
        {
            EnsureInitialized();
            if (!string.IsNullOrEmpty(category) && categorizedNodes.TryGetValue(category, out var list))
                return list;
            return Array.Empty<NodeTypeInfo>();
        }

        private static void RegisterBuiltInNodes()
        {
            foreach (var type in typeof(EventNodeBase).Assembly.GetTypes())
            {
                if (type.IsAbstract || type == typeof(NodeInputDefault.InputSource) || !typeof(EventNodeBase).IsAssignableFrom(type)) continue;
                if (typeof(EventSuggestedNode).IsAssignableFrom(type)) continue;
                string cat = CategorizeNodeName(type.Name);
                RegisterInternal(type.Name, cat, type.Name, type.FullName ?? type.Name, new Color(0.25f, 0.45f, 0.7f, 1f));
            }
        }

        public static void RegisterNode(string category, string displayName, string description, Color color)
        {
            EnsureInitialized();
            string typeName = string.IsNullOrWhiteSpace(displayName) ? "CustomNode" : displayName;
            RegisterInternal(typeName, category ?? "Custom", displayName ?? typeName, description ?? string.Empty, color);
        }

        private static void RegisterSuggestionNodes()
        {
            foreach (var type in typeof(EventNodeBase).Assembly.GetTypes())
            {
                if (type.IsAbstract || !typeof(EventSuggestedNode).IsAssignableFrom(type)) continue;
                string cat = CategorizeNodeName(type.Name);
                RegisterInternal(type.Name, cat, type.Name, type.FullName ?? type.Name, new Color(0.35f, 0.6f, 0.45f, 1f));
            }
        }

        private static void RegisterInternal(string typeName, string category, string displayName, string description, Color color)
        {
            var info = new NodeTypeInfo(typeName, displayName, category, description, color);
            nodeTypes[typeName] = info;
            if (!categorizedNodes.TryGetValue(category, out var list))
            {
                list = new List<NodeTypeInfo>();
                categorizedNodes[category] = list;
            }
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].typeName, typeName, StringComparison.Ordinal))
                {
                    list[i] = info;
                    return;
                }
            }
            list.Add(info);
        }

        private static string CategorizeNodeName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Misc";
            if (name.StartsWith("On", StringComparison.Ordinal)) return "Events";
            if (name.Contains("Zombie")) return "Zombie";
            if (name.Contains("Plant")) return "Plant";
            if (name.Contains("List") || name.Contains("Variable")) return "Variables";
            if (name.Contains("Wait") || name.Contains("Branch") || name.Contains("Loop") || name.Contains("Stage")) return "Flow";
            return "General";
        }
    }
}
