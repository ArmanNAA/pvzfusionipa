using System;
using System.Globalization;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class EventListValue
    {
        public int integer;
        public float number;
        public bool boolean;
        public string text;
        public GameObject entity;
        public bool hasEntity;

        public EventListValue()
        {
        }

        public EventListValue Copy()
        {
            return new EventListValue
            {
                integer = integer,
                number = number,
                boolean = boolean,
                text = text,
                entity = entity,
                hasEntity = hasEntity,
            };
        }

        public object GetValue(EventListValueType type, EventNodeRuntime runtime)
        {
            switch (type)
            {
                case EventListValueType.整数:
                    return integer;
                case EventListValueType.小数:
                    return number;
                case EventListValueType.布尔:
                    return boolean;
                case EventListValueType.字符串:
                    return text ?? string.Empty;
                case EventListValueType.植物类型:
                    return (PlantType)integer;
                case EventListValueType.僵尸类型:
                    return (ZombieType)integer;
                case EventListValueType.对象:
                    return entity != null ? entity : runtime?.ResolveObject(text);
                default:
                    return null;
            }
        }

        public string ToEditorText(EventListValueType type)
        {
            switch (type)
            {
                case EventListValueType.整数:
                    return integer.ToString(CultureInfo.InvariantCulture);
                case EventListValueType.小数:
                    return number.ToString(CultureInfo.InvariantCulture);
                case EventListValueType.布尔:
                    return boolean ? "true" : "false";
                case EventListValueType.字符串:
                    return text ?? string.Empty;
                case EventListValueType.植物类型:
                    return ((PlantType)integer).ToString();
                case EventListValueType.僵尸类型:
                    return ((ZombieType)integer).ToString();
                case EventListValueType.对象:
                    return entity != null ? entity.name : (text ?? "null");
                default:
                    return string.Empty;
            }
        }

        public static bool TryCreate(EventListValueType type, object value, out EventListValue item)
        {
            item = new EventListValue();
            if (value is EventListValue existing)
            {
                item = existing.Copy();
                return true;
            }

            switch (type)
            {
                case EventListValueType.整数:
                    if (value is int i) { item.integer = i; return true; }
                    if (value is Enum eInt) { item.integer = Convert.ToInt32(eInt); return true; }
                    if (value != null && int.TryParse(value.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int pi))
                    {
                        item.integer = pi;
                        return true;
                    }
                    return value == null;
                case EventListValueType.小数:
                    if (value is float f) { item.number = f; return true; }
                    if (value is double d) { item.number = (float)d; return true; }
                    if (value is int fi) { item.number = fi; return true; }
                    if (value != null && float.TryParse(value.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out float pf))
                    {
                        item.number = pf;
                        return true;
                    }
                    return value == null;
                case EventListValueType.布尔:
                    if (value is bool b) { item.boolean = b; return true; }
                    if (value is int bi) { item.boolean = bi != 0; return true; }
                    if (value != null && bool.TryParse(value.ToString(), out bool pb))
                    {
                        item.boolean = pb;
                        return true;
                    }
                    return value == null;
                case EventListValueType.字符串:
                    item.text = value?.ToString() ?? string.Empty;
                    return true;
                case EventListValueType.植物类型:
                    if (value is PlantType pt) { item.integer = (int)pt; return true; }
                    if (value is int pti) { item.integer = pti; return true; }
                    if (value is string pts && Enum.TryParse(pts, true, out PlantType parsedPt))
                    {
                        item.integer = (int)parsedPt;
                        return true;
                    }
                    return value == null;
                case EventListValueType.僵尸类型:
                    if (value is ZombieType zt) { item.integer = (int)zt; return true; }
                    if (value is int zti) { item.integer = zti; return true; }
                    if (value is string zts && Enum.TryParse(zts, true, out ZombieType parsedZt))
                    {
                        item.integer = (int)parsedZt;
                        return true;
                    }
                    return value == null;
                case EventListValueType.对象:
                    if (value is GameObject go)
                    {
                        item.entity = go;
                        item.hasEntity = go != null;
                        item.text = go != null ? go.name : string.Empty;
                        return true;
                    }
                    if (value is Component comp)
                    {
                        item.entity = comp != null ? comp.gameObject : null;
                        item.hasEntity = item.entity != null;
                        item.text = item.entity != null ? item.entity.name : string.Empty;
                        return true;
                    }
                    item.entity = null;
                    item.hasEntity = false;
                    item.text = value?.ToString() ?? string.Empty;
                    return value == null;
                default:
                    return false;
            }
        }

        public static bool TryParse(EventListValueType type, string text, out EventListValue item)
        {
            item = new EventListValue();
            string raw = text ?? string.Empty;
            switch (type)
            {
                case EventListValueType.整数:
                    if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int pi))
                    {
                        item.integer = pi;
                        return true;
                    }
                    return false;
                case EventListValueType.小数:
                    if (float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out float pf))
                    {
                        item.number = pf;
                        return true;
                    }
                    return false;
                case EventListValueType.布尔:
                    if (bool.TryParse(raw, out bool pb))
                    {
                        item.boolean = pb;
                        return true;
                    }
                    if (raw == "1") { item.boolean = true; return true; }
                    if (raw == "0") { item.boolean = false; return true; }
                    return false;
                case EventListValueType.字符串:
                    item.text = raw;
                    return true;
                case EventListValueType.植物类型:
                    if (Enum.TryParse(raw, true, out PlantType pt) || int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int pti) && Enum.IsDefined(typeof(PlantType), pti))
                    {
                        if (!Enum.TryParse(raw, true, out pt) && int.TryParse(raw, out int pti2)) pt = (PlantType)pti2;
                        item.integer = (int)pt;
                        return true;
                    }
                    return false;
                case EventListValueType.僵尸类型:
                    if (Enum.TryParse(raw, true, out ZombieType zt) || int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int zti) && Enum.IsDefined(typeof(ZombieType), zti))
                    {
                        if (!Enum.TryParse(raw, true, out zt) && int.TryParse(raw, out int zti2)) zt = (ZombieType)zti2;
                        item.integer = (int)zt;
                        return true;
                    }
                    return false;
                case EventListValueType.对象:
                    item.text = raw;
                    item.hasEntity = false;
                    return true;
                default:
                    return false;
            }
        }
    }
}
