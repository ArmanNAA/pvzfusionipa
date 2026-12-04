using System;
using System.Collections.Generic;
using UnityEngine;

namespace Newtonsoft.Json
{
    public enum TypeNameHandling { None = 0, Objects = 1, Arrays = 2, All = 3, Auto = 4 }
    public enum Formatting { None = 0, Indented = 1 }
    public enum NullValueHandling { Include = 0, Ignore = 1 }
    public enum ReferenceLoopHandling { Error = 0, Ignore = 1, Serialize = 2 }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public sealed class JsonPropertyAttribute : Attribute
    {
        public string PropertyName { get; set; }
        public JsonPropertyAttribute() { }
        public JsonPropertyAttribute(string propertyName) { PropertyName = propertyName; }
    }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public sealed class JsonIgnoreAttribute : Attribute { }

    public class JsonSerializerSettings
    {
        public TypeNameHandling TypeNameHandling { get; set; }
        public Formatting Formatting { get; set; }
        public NullValueHandling NullValueHandling { get; set; }
        public ReferenceLoopHandling ReferenceLoopHandling { get; set; }
    }

    public static class JsonConvert
    {
        public static string SerializeObject(object value, Formatting formatting = Formatting.None, JsonSerializerSettings settings = null)
        {
            if (value == null) return "null";
            try { return JsonUtility.ToJson(value, formatting == Formatting.Indented); }
            catch { return "{}"; }
        }

        public static string SerializeObject(object value, JsonSerializerSettings settings)
        {
            return SerializeObject(value, settings != null ? settings.Formatting : Formatting.None, settings);
        }

        public static T DeserializeObject<T>(string json, JsonSerializerSettings settings = null)
        {
            if (string.IsNullOrWhiteSpace(json)) return default(T);
            try { return JsonUtility.FromJson<T>(json); }
            catch { return default(T); }
        }
    }
}

namespace Newtonsoft.Json.Linq
{
    public class JToken
    {
        public virtual string Value<T>() => string.Empty;
        public virtual JToken this[string key] => null;
    }

    public class JObject : JToken
    {
        private readonly Dictionary<string, JToken> map = new Dictionary<string, JToken>();
        public static JObject Parse(string json) => new JObject();
        public override JToken this[string key] => map.TryGetValue(key, out var v) ? v : null;
    }

    public class JArray : JToken { }
    public class JProperty { public string Name; public JToken Value; }
}
