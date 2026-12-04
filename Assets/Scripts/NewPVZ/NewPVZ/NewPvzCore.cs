using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace NewPVZ
{
    public class Singleton<T> where T : class, new()
    {
        private static T _instance;

        public static T Instance
        {
            get
            {
                if (_instance == null)
                    _instance = Activator.CreateInstance<T>();
                return _instance;
            }
        }
    }

    internal enum MaterialType
    {
        Default = 0,
        Ice = 1,
        Gray = 2,
        Wheat = 3,
        IceDoom = 4,
    }

    [AttributeUsage(AttributeTargets.Field, Inherited = false, AllowMultiple = false)]
    internal sealed class ResetOnBoardDieAttribute : Attribute
    {
        public object DefaultValue { get; }
        public ResetOnBoardDieAttribute() { }
        public ResetOnBoardDieAttribute(object defaultValue) { DefaultValue = defaultValue; }
    }

    internal static class GameMaterial
    {
        private static readonly Dictionary<MaterialType, Material> MaterialsDic;
        private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
        public static MaterialPropertyBlock propBlock;
        public static Material UIHightLight;

        static GameMaterial()
        {
            MaterialsDic = Lawnf.GetDict<MaterialType, Material>("shaders/mt/");
            UIHightLight = Resources.Load<Material>("shaders/ui/UIHighlight");
            propBlock = new MaterialPropertyBlock();
        }

        public static Material GetMaterial(MaterialType materialType)
        {
            return MaterialsDic.TryGetValue(materialType, out var mat) ? mat : null;
        }

        public static void SetMaterial(Image renderer, MaterialType materialType)
        {
            if (renderer == null) return;
            var mat = GetMaterial(materialType);
            if (mat != null) renderer.material = new Material(mat);
        }

        public static void SetMaterial(List<Image> renderers, MaterialType materialType)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Count; i++)
            {
                if (renderers[i] != null) SetMaterial(renderers[i], materialType);
            }
        }

        public static void SetMaterial(SpriteRenderer renderer, MaterialType materialType)
        {
            if (renderer == null) return;
            var mat = GetMaterial(materialType);
            if (mat != null) renderer.sharedMaterial = mat;
        }

        public static void SetMaterial(List<SpriteRenderer> renderers, MaterialType materialType)
        {
            if (renderers == null) return;
            var mat = GetMaterial(materialType);
            if (mat == null) return;
            for (int i = 0; i < renderers.Count; i++)
            {
                if (renderers[i] != null) renderers[i].sharedMaterial = mat;
            }
        }

        public static void SetBrightness(SpriteRenderer renderer, float brightness)
        {
            if (renderer == null) return;
            float clamped = Mathf.Clamp(brightness, 0.1f, 4f);
            renderer.GetPropertyBlock(propBlock);
            propBlock.SetFloat(BrightnessId, clamped);
            renderer.SetPropertyBlock(propBlock);
        }

        public static void SetBrightness(List<SpriteRenderer> renderers, float brightness)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Count; i++)
            {
                if (renderers[i] != null) SetBrightness(renderers[i], brightness);
            }
        }

        public static void SetBrightness(SpriteRenderer[] renderers, float brightness)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) SetBrightness(renderers[i], brightness);
            }
        }

        public static void SetBrightness(Image renderer, float brightness)
        {
            if (renderer == null || renderer.material == null) return;
            renderer.material.SetFloat(BrightnessId, brightness);
        }
    }

    internal sealed class InGameText : MonoBehaviour
    {
        private static InGameText _instance;
        private bool used;
        private float timer;
        public GameObject textHead;
        public TextMeshProUGUI textMesh;

        public static InGameText Instance
        {
            get
            {
                if (_instance != null) return _instance;

                var existing = FindFirstObjectByType<InGameText>(FindObjectsInactive.Include);
                if (existing != null)
                {
                    _instance = existing;
                    return _instance;
                }

                var canvasGo = GameObject.Find("Canvas");
                var loaded = Resources.Load<GameObject>("ui/ingamemenu/Tutor");
                if (loaded != null)
                {
                    var go = canvasGo != null ? Instantiate(loaded, canvasGo.transform, false) : Instantiate(loaded);
                    go.name = "NewPVZ_Tutor";
                    var tmp = go.GetComponentInChildren<TextMeshProUGUI>(true);
                    var legacyComp = go.GetComponent("InGameText");
                    if (legacyComp != null) Destroy(legacyComp);
                    _instance = go.AddComponent<InGameText>();
                    _instance.textHead = go;
                    _instance.textMesh = tmp;
                    go.SetActive(false);
                    return _instance;
                }

                var root = new GameObject("NewPVZ_InGameText", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                if (canvasGo != null) root.transform.SetParent(canvasGo.transform, false);
                var c = root.GetComponent<Canvas>();
                c.overrideSorting = true;
                c.sortingOrder = 32500;
                var rt = root.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(960f, 110f);

                var bgGo = new GameObject("Bg", typeof(RectTransform), typeof(Image));
                bgGo.transform.SetParent(rt, false);
                var bgRt = bgGo.GetComponent<RectTransform>();
                bgRt.anchorMin = Vector2.zero;
                bgRt.anchorMax = Vector2.one;
                bgRt.offsetMin = Vector2.zero;
                bgRt.offsetMax = Vector2.zero;
                var bgImg = bgGo.GetComponent<Image>();
                bgImg.color = new Color(0f, 0f, 0f, 0.72f);
                bgImg.raycastTarget = false;

                var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelGo.transform.SetParent(rt, false);
                var lrt = labelGo.GetComponent<RectTransform>();
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = new Vector2(20f, 8f);
                lrt.offsetMax = new Vector2(-20f, -8f);
                var label = labelGo.GetComponent<TextMeshProUGUI>();
                label.fontSize = 32f;
                label.alignment = TextAlignmentOptions.Center;
                label.color = Color.white;
                label.raycastTarget = false;

                _instance = root.AddComponent<InGameText>();
                _instance.textHead = root;
                _instance.textMesh = label;
                root.SetActive(false);
                return _instance;
            }
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        public void ShowText(string text, float time, bool cover = false, float y = -400f)
        {
            if (used && !cover && timer > 0f) return;
            used = true;
            timer = Mathf.Max(0.1f, time);
            if (textMesh != null) textMesh.text = text ?? string.Empty;
            var target = textHead != null ? textHead : gameObject;
            target.SetActive(true);
            target.transform.SetAsLastSibling();
            var pos = target.transform.localPosition;
            pos.y = y;
            target.transform.localPosition = pos;
        }

        public void TimeOver()
        {
            used = false;
            timer = 0f;
            var target = textHead != null ? textHead : gameObject;
            if (target != null) target.SetActive(false);
        }

        private void Update()
        {
            if (!used) return;
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f)
                TimeOver();
        }
    }

    internal static class Lawnf
    {
        public static Dictionary<TKey, TValue> GetDict<TKey, TValue>(string path, bool warning = true,
            Func<TKey, string> resourceName = null)
            where TKey : Enum
            where TValue : UnityEngine.Object
        {
            var dict = new Dictionary<TKey, TValue>();
            var values = (TKey[])Enum.GetValues(typeof(TKey));
            for (int i = 0; i < values.Length; i++)
            {
                TKey key = values[i];
                string name = resourceName?.Invoke(key) ?? Enum.GetName(typeof(TKey), key);
                if (string.IsNullOrEmpty(name)) continue;
                TValue asset = typeof(Component).IsAssignableFrom(typeof(TValue))
                    ? Resources.Load<GameObject>(path + name)?.GetComponent(typeof(TValue)) as TValue
                    : Resources.Load<TValue>(path + name);
                if (asset != null)
                {
                    dict[key] = asset;
                }
                else if (Convert.ToInt32(key) >= 0 && warning)
                {
                    Debug.LogWarning($"[NewPVZ] Missing resource for {typeof(TKey).Name}.{name} at {path}{name}");
                }
            }
            return dict;
        }

        public static List<GameObject> GetChilds(Transform transform)
        {
            var list = new List<GameObject>();
            if (transform == null) return list;
            var queue = new Queue<Transform>();
            queue.Enqueue(transform);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                for (int i = 0; i < current.childCount; i++)
                {
                    var child = current.GetChild(i);
                    list.Add(child.gameObject);
                    queue.Enqueue(child);
                }
            }
            return list;
        }

        public static List<T> GetChilds<T>(Transform transform) where T : Component
        {
            var list = new List<T>();
            if (transform == null) return list;
            var queue = new Queue<Transform>();
            queue.Enqueue(transform);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                for (int i = 0; i < current.childCount; i++)
                {
                    var child = current.GetChild(i);
                    if (child.TryGetComponent<T>(out var comp))
                        list.Add(comp);
                    queue.Enqueue(child);
                }
            }
            return list;
        }

        public static T[] GetEnumValues<T>() where T : Enum
        {
            return (T[])Enum.GetValues(typeof(T));
        }

        public static Quaternion GetRotateFromSpeed(Vector2 direction)
        {
            if (direction.sqrMagnitude <= 1e-8f) return Quaternion.identity;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            return Quaternion.Euler(0f, 0f, angle);
        }

        public static Vector2 GetVectorFromQuaternion(Quaternion quaternion)
        {
            float rad = quaternion.eulerAngles.z * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)).normalized;
        }

        public static int AtLeast(this int num, int target) => num < target ? target : num;
        public static float AtLeast(this float num, float target) => num < target ? target : num;
        public static int AtMost(this int num, int target) => num > target ? target : num;
        public static float AtMost(this float num, float target) => num > target ? target : num;
    }

    internal static class NewPvzExtensions
    {
        public static Vector3 Add(this Vector3 vector, float? x = null, float? y = null, float? z = null)
            => new Vector3(vector.x + (x ?? 0f), vector.y + (y ?? 0f), vector.z + (z ?? 0f));

        public static Vector2 Add(this Vector2 vector, float? x = null, float? y = null)
            => new Vector2(vector.x + (x ?? 0f), vector.y + (y ?? 0f));

        public static Vector3 With(this Vector3 vector, float? x = null, float? y = null, float? z = null)
            => new Vector3(x ?? vector.x, y ?? vector.y, z ?? vector.z);

        public static Vector2 With(this Vector2 vector, float? x = null, float? y = null)
            => new Vector2(x ?? vector.x, y ?? vector.y);

        public static T GetRandom<T>(this IList<T> list)
        {
            if (list == null || list.Count == 0) return default;
            return list[UnityEngine.Random.Range(0, list.Count)];
        }

        public static T GetRandomAndRemove<T>(this IList<T> list)
        {
            if (list == null || list.Count == 0) return default;
            int idx = UnityEngine.Random.Range(0, list.Count);
            T val = list[idx];
            list.RemoveAt(idx);
            return val;
        }

        public static bool TryAddUnique<T>(this IList<T> list, T value)
        {
            if (list == null || list.Contains(value)) return false;
            list.Add(value);
            return true;
        }

        public static void Shuffle<T>(this IList<T> list)
        {
            if (list == null) return;
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
