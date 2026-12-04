using System;
using UnityEngine;

namespace GameLevel.EventNodes
{
    public abstract class EventSuggestedNode : EventNodeBase
    {
        protected EventSuggestedNode()
        {
        }

        protected void Complete(bool success = true)
        {
            TriggerConnectedNodes(success ? "完成" : "失败");
        }

        protected static bool Finite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }

        protected T Input<T>(string port, T fallback = default)
        {
            return ReadInput(port, fallback);
        }

        protected void Reject(string message)
        {
            EventNodeDiagnostics.Record(nodeId, "输入无效", message, true, OwnerGraph?.graphId);
            TriggerConnectedNodes("失败");
        }

        protected T Result<T>(object value, T fallback)
        {
            return ConvertValue(value, fallback);
        }
    }
}
