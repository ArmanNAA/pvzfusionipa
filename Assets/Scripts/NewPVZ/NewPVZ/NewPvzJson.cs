using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace NewPVZ
{
    internal enum TypeNameHandling { None = 0, Objects = 1, Arrays = 2, All = 3, Auto = 4 }
    internal enum Formatting { None = 0, Indented = 1 }
    internal enum MissingMemberHandling { Ignore = 0, Error = 1 }
    internal enum MetadataPropertyHandling { Default = 0, ReadAhead = 1, Ignore = 2 }
    internal enum Required { Default = 0, AllowNull = 1, Always = 2, DisallowNull = 3 }
    internal enum JTokenType { None = 0, Object = 1, Array = 2, Constructor = 3, Property = 4, Comment = 5, Integer = 6, Float = 7, String = 8, Boolean = 9, Null = 10 }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    internal sealed class JsonPropertyAttribute : Attribute
    {
        public string PropertyName { get; set; }
        public Required Required { get; set; }
        public JsonPropertyAttribute() { }
        public JsonPropertyAttribute(string propertyName) { PropertyName = propertyName; }
    }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    internal sealed class JsonIgnoreAttribute : Attribute { }

    internal interface IJsonConverter { }

    internal sealed class StringEnumConverter : IJsonConverter { }

    internal sealed class JsonSerializerSettings
    {
        public TypeNameHandling TypeNameHandling { get; set; }
        public Formatting Formatting { get; set; }
        public MissingMemberHandling MissingMemberHandling { get; set; }
        public MetadataPropertyHandling MetadataPropertyHandling { get; set; }
        public int? MaxDepth { get; set; }
        public List<IJsonConverter> Converters { get; } = new List<IJsonConverter>();
    }

    internal sealed class JsonSerializer
    {
        public JsonSerializerSettings Settings { get; }
        public JsonSerializer(JsonSerializerSettings settings) { Settings = settings ?? new JsonSerializerSettings(); }
        public static JsonSerializer Create(JsonSerializerSettings settings) => new JsonSerializer(settings);
    }

    internal class JToken
    {
        public JTokenType Type { get; protected set; }
        internal object RawValue;

        public virtual JToken this[string key]
        {
            get => null;
            set { }
        }

        public static implicit operator JToken(string value) => new JValue(value);
        public static implicit operator JToken(int value) => new JValue(value);
        public static implicit operator JToken(bool value) => new JValue(value);

        public T ToObject<T>(JsonSerializer serializer = null)
        {
            return (T)NewPvzJsonInternal.ConvertTokenToType(this, typeof(T), serializer?.Settings);
        }

        public override string ToString() => RawValue?.ToString() ?? string.Empty;
    }

    internal sealed class JValue : JToken
    {
        public JValue(object val)
        {
            RawValue = val;
            if (val == null) Type = JTokenType.Null;
            else if (val is bool) Type = JTokenType.Boolean;
            else if (val is string) Type = JTokenType.String;
            else if (val is long || val is int) Type = JTokenType.Integer;
            else if (val is double || val is float || val is decimal) Type = JTokenType.Float;
            else Type = JTokenType.String;
        }
    }

    internal sealed class JArray : JToken
    {
        public readonly List<JToken> Items = new List<JToken>();
        public JArray() { Type = JTokenType.Array; }

        public static JArray FromObject(object obj)
        {
            var arr = new JArray();
            if (obj is IEnumerable enumerable)
            {
                foreach (var item in enumerable)
                {
                    arr.Items.Add(NewPvzJsonInternal.ToToken(item));
                }
            }
            return arr;
        }
    }

    internal sealed class JObject : JToken
    {
        public readonly Dictionary<string, JToken> Properties = new Dictionary<string, JToken>(StringComparer.Ordinal);
        public JObject() { Type = JTokenType.Object; }

        public override JToken this[string key]
        {
            get => Properties.TryGetValue(key, out var val) ? val : null;
            set => Properties[key] = value ?? new JValue(null);
        }

        public bool Remove(string key) => Properties.Remove(key);

        public static JObject Parse(string json)
        {
            var token = NewPvzJsonInternal.Parse(json, 64);
            if (token is JObject obj) return obj;
            throw new FormatException("JSON root is not an object.");
        }
    }

    internal static class JsonConvert
    {
        public static string SerializeObject(object value, JsonSerializerSettings settings = null)
        {
            bool indented = settings != null && settings.Formatting == Formatting.Indented;
            var token = NewPvzJsonInternal.ToToken(value);
            return NewPvzJsonInternal.WriteToken(token, indented, 0);
        }

        public static T DeserializeObject<T>(string json, JsonSerializerSettings settings = null)
        {
            if (string.IsNullOrWhiteSpace(json)) return default;
            int maxDepth = settings?.MaxDepth ?? 64;
            var token = NewPvzJsonInternal.Parse(json, maxDepth);
            return (T)NewPvzJsonInternal.ConvertTokenToType(token, typeof(T), settings);
        }
    }

    internal static class NewPvzJsonInternal
    {
        private struct Parser
        {
            private readonly string text;
            private int pos;
            private readonly int maxDepth;

            public Parser(string json, int maxDepth)
            {
                text = json ?? string.Empty;
                pos = 0;
                this.maxDepth = maxDepth > 0 ? maxDepth : 64;
            }

            public JToken ParseRoot()
            {
                SkipWhitespace();
                var token = ParseValue(0);
                SkipWhitespace();
                if (pos < text.Length)
                    throw new FormatException($"Unexpected trailing character '{text[pos]}' at {pos}.");
                return token;
            }

            private void SkipWhitespace()
            {
                while (pos < text.Length && char.IsWhiteSpace(text[pos])) pos++;
            }

            private JToken ParseValue(int depth)
            {
                if (depth > maxDepth)
                    throw new FormatException("JSON exceeded maximum depth.");
                SkipWhitespace();
                if (pos >= text.Length)
                    throw new FormatException("Unexpected end of JSON.");
                char c = text[pos];
                if (c == '{') return ParseObject(depth + 1);
                if (c == '[') return ParseArray(depth + 1);
                if (c == '"') return new JValue(ParseString());
                if (c == 't' || c == 'f') return ParseBool();
                if (c == 'n') return ParseNull();
                if (c == '-' || char.IsDigit(c)) return ParseNumber();
                throw new FormatException($"Unexpected token '{c}' at {pos}.");
            }

            private JObject ParseObject(int depth)
            {
                pos++; // {
                var obj = new JObject();
                SkipWhitespace();
                if (pos < text.Length && text[pos] == '}') { pos++; return obj; }
                while (true)
                {
                    SkipWhitespace();
                    if (pos >= text.Length || text[pos] != '"')
                        throw new FormatException($"Expected string key at {pos}.");
                    string key = ParseString();
                    SkipWhitespace();
                    if (pos >= text.Length || text[pos] != ':')
                        throw new FormatException($"Expected ':' at {pos}.");
                    pos++;
                    obj.Properties[key] = ParseValue(depth);
                    SkipWhitespace();
                    if (pos >= text.Length)
                        throw new FormatException("Unterminated JSON object.");
                    if (text[pos] == '}') { pos++; return obj; }
                    if (text[pos] != ',')
                        throw new FormatException($"Expected ',' or '}}' at {pos}.");
                    pos++;
                }
            }

            private JArray ParseArray(int depth)
            {
                pos++; // [
                var arr = new JArray();
                SkipWhitespace();
                if (pos < text.Length && text[pos] == ']') { pos++; return arr; }
                while (true)
                {
                    arr.Items.Add(ParseValue(depth));
                    SkipWhitespace();
                    if (pos >= text.Length)
                        throw new FormatException("Unterminated JSON array.");
                    if (text[pos] == ']') { pos++; return arr; }
                    if (text[pos] != ',')
                        throw new FormatException($"Expected ',' or ']' at {pos}.");
                    pos++;
                }
            }

            private string ParseString()
            {
                pos++; // opening quote
                var sb = new StringBuilder();
                while (pos < text.Length)
                {
                    char c = text[pos++];
                    if (c == '"') return sb.ToString();
                    if (c == '\\')
                    {
                        if (pos >= text.Length) throw new FormatException("Unterminated escape sequence.");
                        char esc = text[pos++];
                        switch (esc)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (pos + 4 > text.Length) throw new FormatException("Invalid unicode escape.");
                                sb.Append((char)Convert.ToInt32(text.Substring(pos, 4), 16));
                                pos += 4;
                                break;
                            default:
                                throw new FormatException($"Invalid escape '\\{esc}'.");
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                throw new FormatException("Unterminated JSON string.");
            }

            private JToken ParseBool()
            {
                if (text.IndexOf("true", pos, StringComparison.Ordinal) == pos)
                {
                    pos += 4;
                    return new JValue(true);
                }
                if (text.IndexOf("false", pos, StringComparison.Ordinal) == pos)
                {
                    pos += 5;
                    return new JValue(false);
                }
                throw new FormatException($"Invalid boolean at {pos}.");
            }

            private JToken ParseNull()
            {
                if (text.IndexOf("null", pos, StringComparison.Ordinal) == pos)
                {
                    pos += 4;
                    return new JValue(null);
                }
                throw new FormatException($"Invalid null at {pos}.");
            }

            private JToken ParseNumber()
            {
                int start = pos;
                bool isFloat = false;
                if (text[pos] == '-') pos++;
                while (pos < text.Length && char.IsDigit(text[pos])) pos++;
                if (pos < text.Length && text[pos] == '.') { isFloat = true; pos++; while (pos < text.Length && char.IsDigit(text[pos])) pos++; }
                if (pos < text.Length && (text[pos] == 'e' || text[pos] == 'E'))
                {
                    isFloat = true;
                    pos++;
                    if (pos < text.Length && (text[pos] == '+' || text[pos] == '-')) pos++;
                    while (pos < text.Length && char.IsDigit(text[pos])) pos++;
                }
                string slice = text.Substring(start, pos - start);
                if (!isFloat && long.TryParse(slice, NumberStyles.Integer, CultureInfo.InvariantCulture, out long l))
                    return new JValue(l);
                if (double.TryParse(slice, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
                    return new JValue(d);
                throw new FormatException($"Invalid number '{slice}'.");
            }
        }

        public static JToken Parse(string json, int maxDepth) => new Parser(json, maxDepth).ParseRoot();

        public static JToken ToToken(object obj)
        {
            if (obj == null) return new JValue(null);
            if (obj is JToken jt) return jt;
            if (obj is string || obj is bool || obj is int || obj is long || obj is float || obj is double || obj is decimal)
                return new JValue(obj);
            if (obj is Enum e) return new JValue(e.ToString());

            Type type = obj.GetType();
            if (obj is IDictionary dict)
            {
                var jo = new JObject();
                foreach (DictionaryEntry entry in dict)
                    jo.Properties[entry.Key.ToString()] = ToToken(entry.Value);
                return jo;
            }
            if (obj is IEnumerable enumerable)
            {
                var ja = new JArray();
                foreach (var item in enumerable)
                    ja.Items.Add(ToToken(item));
                return ja;
            }

            var result = new JObject();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public;
            foreach (var field in type.GetFields(flags))
            {
                if (field.GetCustomAttribute<JsonIgnoreAttribute>() != null) continue;
                var attr = field.GetCustomAttribute<JsonPropertyAttribute>();
                string name = attr != null && !string.IsNullOrEmpty(attr.PropertyName) ? attr.PropertyName : field.Name;
                result.Properties[name] = ToToken(field.GetValue(obj));
            }
            foreach (var prop in type.GetProperties(flags))
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length > 0) continue;
                if (prop.GetCustomAttribute<JsonIgnoreAttribute>() != null) continue;
                var attr = prop.GetCustomAttribute<JsonPropertyAttribute>();
                if (attr == null && !prop.CanWrite) continue;
                string name = attr != null && !string.IsNullOrEmpty(attr.PropertyName) ? attr.PropertyName : prop.Name;
                result.Properties[name] = ToToken(prop.GetValue(obj));
            }
            return result;
        }

        public static object ConvertTokenToType(JToken token, Type targetType, JsonSerializerSettings settings)
        {
            Type nullableInner = Nullable.GetUnderlyingType(targetType);
            if (nullableInner != null)
            {
                if (token == null || token.Type == JTokenType.Null) return null;
                return ConvertTokenToType(token, nullableInner, settings);
            }

            if (token == null || token.Type == JTokenType.Null)
                return targetType.IsValueType ? Activator.CreateInstance(targetType) : null;

            if (targetType == typeof(object) || targetType == typeof(JToken))
                return token;
            if (targetType == typeof(string))
                return token.RawValue?.ToString();
            if (targetType == typeof(bool))
                return Convert.ToBoolean(token.RawValue, CultureInfo.InvariantCulture);
            if (targetType == typeof(int))
                return Convert.ToInt32(token.RawValue, CultureInfo.InvariantCulture);
            if (targetType == typeof(long))
                return Convert.ToInt64(token.RawValue, CultureInfo.InvariantCulture);
            if (targetType == typeof(float))
                return Convert.ToSingle(token.RawValue, CultureInfo.InvariantCulture);
            if (targetType == typeof(double))
                return Convert.ToDouble(token.RawValue, CultureInfo.InvariantCulture);

            if (targetType.IsEnum)
            {
                if (token.Type == JTokenType.String)
                {
                    string s = token.RawValue as string;
                    if (Enum.TryParse(targetType, s, false, out object parsed))
                        return parsed;
                    if (int.TryParse(s, out int intVal))
                        return Enum.ToObject(targetType, intVal);
                    throw new FormatException($"Invalid enum value '{s}' for {targetType.Name}.");
                }
                return Enum.ToObject(targetType, Convert.ToInt32(token.RawValue, CultureInfo.InvariantCulture));
            }

            if (targetType.IsArray)
            {
                if (!(token is JArray jArr))
                    throw new FormatException($"Expected JSON array for {targetType.Name}.");
                Type elemType = targetType.GetElementType();
                Array arr = Array.CreateInstance(elemType, jArr.Items.Count);
                for (int i = 0; i < jArr.Items.Count; i++)
                    arr.SetValue(ConvertTokenToType(jArr.Items[i], elemType, settings), i);
                return arr;
            }

            if (targetType.IsGenericType)
            {
                Type genDef = targetType.GetGenericTypeDefinition();
                Type[] args = targetType.GetGenericArguments();
                if (genDef == typeof(List<>) || genDef == typeof(IList<>) || genDef == typeof(IReadOnlyList<>) || genDef == typeof(HashSet<>))
                {
                    if (!(token is JArray jArr))
                        throw new FormatException($"Expected JSON array for {targetType.Name}.");
                    Type concrete = genDef == typeof(HashSet<>) ? typeof(HashSet<>).MakeGenericType(args[0]) : typeof(List<>).MakeGenericType(args[0]);
                    object col = Activator.CreateInstance(concrete);
                    MethodInfo addMethod = concrete.GetMethod("Add");
                    for (int i = 0; i < jArr.Items.Count; i++)
                        addMethod.Invoke(col, new[] { ConvertTokenToType(jArr.Items[i], args[0], settings) });
                    return col;
                }
            }

            if (!(token is JObject jObj))
                throw new FormatException($"Expected JSON object for {targetType.Name}.");

            object instance = Activator.CreateInstance(targetType, true);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var knownNames = new HashSet<string>(StringComparer.Ordinal);

            foreach (var field in targetType.GetFields(flags))
            {
                if (field.IsStatic || field.GetCustomAttribute<JsonIgnoreAttribute>() != null) continue;
                var attr = field.GetCustomAttribute<JsonPropertyAttribute>();
                if (!field.IsPublic && attr == null) continue;
                string jsonName = attr != null && !string.IsNullOrEmpty(attr.PropertyName) ? attr.PropertyName : field.Name;
                knownNames.Add(jsonName);
                if (jObj.Properties.TryGetValue(jsonName, out var val))
                {
                    field.SetValue(instance, ConvertTokenToType(val, field.FieldType, settings));
                }
                else if (attr != null && attr.Required == Required.Always)
                {
                    throw new FormatException($"Required field '{jsonName}' missing on {targetType.Name}.");
                }
            }

            foreach (var prop in targetType.GetProperties(flags))
            {
                if (!prop.CanWrite || prop.GetIndexParameters().Length > 0 || prop.GetCustomAttribute<JsonIgnoreAttribute>() != null) continue;
                var attr = prop.GetCustomAttribute<JsonPropertyAttribute>();
                bool isPublicWrite = prop.GetSetMethod(false) != null;
                if (!isPublicWrite && attr == null) continue;
                string jsonName = attr != null && !string.IsNullOrEmpty(attr.PropertyName) ? attr.PropertyName : prop.Name;
                knownNames.Add(jsonName);
                if (jObj.Properties.TryGetValue(jsonName, out var val))
                {
                    prop.SetValue(instance, ConvertTokenToType(val, prop.PropertyType, settings));
                }
                else if (attr != null && attr.Required == Required.Always)
                {
                    throw new FormatException($"Required property '{jsonName}' missing on {targetType.Name}.");
                }
            }

            if (settings != null && settings.MissingMemberHandling == MissingMemberHandling.Error)
            {
                foreach (string key in jObj.Properties.Keys)
                {
                    if (!knownNames.Contains(key))
                        throw new FormatException($"Unknown member '{key}' on {targetType.Name}.");
                }
            }

            return instance;
        }

        public static string WriteToken(JToken token, bool indented, int depth)
        {
            if (token == null || token.Type == JTokenType.Null) return "null";
            if (token.Type == JTokenType.Boolean) return ((bool)token.RawValue) ? "true" : "false";
            if (token.Type == JTokenType.Integer) return Convert.ToString(token.RawValue, CultureInfo.InvariantCulture);
            if (token.Type == JTokenType.Float) return Convert.ToString(token.RawValue, CultureInfo.InvariantCulture);
            if (token.Type == JTokenType.String) return EscapeString(token.RawValue?.ToString() ?? string.Empty);

            var sb = new StringBuilder();
            if (token is JArray arr)
            {
                sb.Append('[');
                for (int i = 0; i < arr.Items.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    if (indented) { sb.Append('\n'); AppendIndent(sb, depth + 1); }
                    sb.Append(WriteToken(arr.Items[i], indented, depth + 1));
                }
                if (indented && arr.Items.Count > 0) { sb.Append('\n'); AppendIndent(sb, depth); }
                sb.Append(']');
                return sb.ToString();
            }

            if (token is JObject obj)
            {
                sb.Append('{');
                bool first = true;
                foreach (var kv in obj.Properties)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    if (indented) { sb.Append('\n'); AppendIndent(sb, depth + 1); }
                    sb.Append(EscapeString(kv.Key));
                    sb.Append(indented ? ": " : ":");
                    sb.Append(WriteToken(kv.Value, indented, depth + 1));
                }
                if (indented && obj.Properties.Count > 0) { sb.Append('\n'); AppendIndent(sb, depth); }
                sb.Append('}');
                return sb.ToString();
            }
            return "null";
        }

        private static void AppendIndent(StringBuilder sb, int depth)
        {
            for (int i = 0; i < depth; i++) sb.Append("  ");
        }

        private static string EscapeString(string s)
        {
            var sb = new StringBuilder(s.Length + 2);
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ') sb.AppendFormat("\\u{0:X4}", (int)c);
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }
    }
}
