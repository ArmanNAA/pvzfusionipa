using System;
using System.Collections.Generic;

namespace GameLevel.EventNodes
{
    public static class EventNodeGraphValidator
    {
        public sealed class Issue
        {
            public string nodeId;
            public string message;
            public bool error;

            public Issue() { }
        }

        public static string CheckConnection(EventNodeGraph graph, string sourceId, string sourcePort, string targetId, string targetPort)
        {
            if (graph == null) return "Graph is null.";
            if (string.IsNullOrWhiteSpace(sourceId) || string.IsNullOrWhiteSpace(targetId))
                return "Source or target node id is empty.";
            if (string.Equals(sourceId, targetId, StringComparison.Ordinal))
                return "Cannot connect a node to itself.";

            EventNodeBase src = graph.GetNodeById(sourceId);
            EventNodeBase dst = graph.GetNodeById(targetId);
            if (src == null || dst == null)
                return "Connection endpoint node does not exist.";

            PortDefinition outPort = FindPort(src.GetOutputPorts(), sourcePort);
            if (outPort == null)
                return $"Output port '{sourcePort}' not found on {src.nodeType ?? src.GetType().Name}.";

            PortDefinition inPort = FindPort(dst.GetInputPorts(), targetPort);
            if (inPort == null)
                return $"Input port '{targetPort}' not found on {dst.nodeType ?? dst.GetType().Name}.";

            if (outPort.portType != inPort.portType)
            {
                bool triggerMismatch = outPort.portType == PortType.Trigger || inPort.portType == PortType.Trigger;
                if (triggerMismatch)
                    return $"Incompatible port types: {outPort.portType} -> {inPort.portType}.";
            }

            if (outPort.portType == PortType.Trigger && !IsDelayed(src, sourcePort) && HasPath(graph, targetId, sourceId, true))
                return "Immediate trigger cycle detected.";
            if (outPort.portType != PortType.Trigger && !IsStateValueOutput(src, outPort) && HasPath(graph, targetId, sourceId, false))
                return "Value dependency cycle detected.";

            return string.Empty;
        }

        private static PortDefinition FindPort(PortDefinition[] ports, string name)
        {
            if (ports == null || string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < ports.Length; i++)
            {
                if (ports[i] != null && ports[i].Matches(name))
                    return ports[i];
            }
            return null;
        }

        private static bool HasPath(EventNodeGraph graph, string start, string end, bool trigger)
        {
            if (graph == null || graph.connections == null || string.IsNullOrEmpty(start) || string.IsNullOrEmpty(end))
                return false;
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var stack = new Stack<string>();
            stack.Push(start);
            while (stack.Count > 0)
            {
                string current = stack.Pop();
                if (string.Equals(current, end, StringComparison.Ordinal))
                    return true;
                if (!visited.Add(current))
                    continue;
                EventNodeBase node = graph.GetNodeById(current);
                if (node == null) continue;
                PortDefinition[] outputs = node.GetOutputPorts();
                for (int i = 0; i < graph.connections.Count; i++)
                {
                    NodeConnection conn = graph.connections[i];
                    if (conn == null || !string.Equals(conn.sourceNodeId, current, StringComparison.Ordinal))
                        continue;
                    PortDefinition outPort = FindPort(outputs, conn.sourcePortName);
                    if (outPort == null || (outPort.portType == PortType.Trigger) != trigger)
                        continue;
                    if (trigger ? IsDelayed(node, outPort.portName) : IsStateValueOutput(node, outPort))
                        continue;
                    if (!string.IsNullOrEmpty(conn.targetNodeId) && !visited.Contains(conn.targetNodeId))
                        stack.Push(conn.targetNodeId);
                }
            }
            return false;
        }

        private static bool IsDelayed(EventNodeBase node, string port)
        {
            if (node is WaitNode wait)
                return port == wait.output_PortName;
            if (node is ToggleCycleNode cycle)
                return port == (string.IsNullOrEmpty(cycle.cycle_PortName) ? "cycle" : cycle.cycle_PortName);
            if (node is WaitUntilNode || node is RepeatUntilNode)
                return port == "完成" || port == "超时" || (node is RepeatUntilNode && port == "每次循环");
            return false;
        }

        private static bool IsStateValueOutput(EventNodeBase node, PortDefinition port)
        {
            return (node is CounterNode counter && port.portName == counter.count_PortName)
                || (node is WhileLoopNode loop && port.portName == loop.index_PortName)
                || node is VariableNode;
        }

        public static List<Issue> Validate(EventNodeGraph graph)
        {
            var issues = new List<Issue>();
            if (graph == null)
            {
                issues.Add(new Issue { nodeId = string.Empty, message = "Graph is null.", error = true });
                return issues;
            }
            if (graph.connections == null) return issues;
            for (int i = 0; i < graph.connections.Count; i++)
            {
                NodeConnection c = graph.connections[i];
                if (c == null) continue;
                string err = CheckConnection(graph, c.sourceNodeId, c.sourcePortName, c.targetNodeId, c.targetPortName);
                if (!string.IsNullOrEmpty(err))
                {
                    issues.Add(new Issue
                    {
                        nodeId = c.sourceNodeId ?? string.Empty,
                        message = err,
                        error = true,
                    });
                }
            }
            return issues;
        }
    }
}
