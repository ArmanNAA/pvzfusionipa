using System;
using System.Collections.Generic;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class ListVariableAsset : VariableAsset
    {
        public const int MaxItems = 512;
        internal const int Append = 0;
        internal const int Insert = 1;
        internal const int Replace = 2;
        public EventListValueType valueType;
        public List<EventListValue> values = new List<EventListValue>();

        public ListVariableAsset()
        {
        }

        public int IndexOf(object value, EventNodeRuntime runtime)
        {
            if (values == null) return -1;
            for (int i = 0; i < values.Count; i++)
            {
                EventListValue entry = values[i];
                if (entry == null)
                {
                    if (value == null) return i;
                    continue;
                }
                object v = entry.GetValue(valueType, runtime);
                if (Equals(v, value)) return i;
            }
            return -1;
        }

        public bool Mutate(int operation, int index, object value)
        {
            values ??= new List<EventListValue>();
            if (!EventListValue.TryCreate(valueType, value, out var item)) return false;
            switch (operation)
            {
                case Append when values.Count < MaxItems:
                    values.Add(item);
                    return true;
                case Insert when values.Count < MaxItems && index >= 0 && index <= values.Count:
                    values.Insert(index, item);
                    return true;
                case Replace when index >= 0 && index < values.Count:
                    values[index] = item;
                    return true;
                default:
                    return false;
            }
        }

        public bool TryRead(int index, EventNodeRuntime runtime, out object value)
        {
            value = default;
            if (values == null || index < 0 || index >= values.Count)
                return false;
            EventListValue entry = values[index];
            if (entry == null) return false;
            value = entry.GetValue(valueType, runtime);
            return true;
        }
    }
}
