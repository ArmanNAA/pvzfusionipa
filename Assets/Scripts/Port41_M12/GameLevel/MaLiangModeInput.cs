using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GameLevel
{
    public sealed class MaLiangModeInput : MonoBehaviour
    {
        private const string DrawingObjectName = "MaLiang sprite";
        private readonly List<Sprite> cardDrawings = new List<Sprite>();
        private readonly Dictionary<GameObject, Sprite> unitDrawings = new Dictionary<GameObject, Sprite>();
        private Action request;
        private GameObject triggerObject;
        private bool usesHotkey;

        public void ConfigureRecognition(Transform hud, Action openDrawing) => Configure(hud, openDrawing, false);
        public void ConfigureCustom(Transform hud, Action openDrawing) => Configure(hud, openDrawing, true);

        private void Configure(Transform hud, Action openDrawing, bool custom)
        {
            if (triggerObject != null)
            {
                triggerObject.SetActive(false);
                Destroy(triggerObject);
                triggerObject = null;
            }
            request = openDrawing;
            usesHotkey = custom;
            if (!custom || hud == null) return;
            var ui = hud.GetComponentInParent<InGameUI>();
            if (ui != null)
            {
                var leftBtn = ui.CreateLeftButton("绘制贴图", _ => RequestDrawing());
                triggerObject = leftBtn != null ? leftBtn.gameObject : null;
                return;
            }
            var go = new GameObject("绘制贴图", typeof(RectTransform), typeof(Button));
            go.transform.SetParent(hud, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(24f, -140f);
            rt.sizeDelta = new Vector2(164f, 52f);
            EvolutionCardPanel.StyleButton(go.GetComponent<Button>(), "绘制贴图", RequestDrawing);
            triggerObject = go;
        }

        private void Update()
        {
            if (usesHotkey && Input.GetKeyDown(KeyCode.D)) RequestDrawing();
        }

        private void RequestDrawing()
        {
            if (GameAPP.theGameStatus == 0 && !UIModalInput.BlocksWorldInput)
                request?.Invoke();
        }

        public void RememberDrawing(Sprite sprite)
        {
            if (sprite != null) cardDrawings.Add(sprite);
        }

        public void ReplaceDrawing(GameObject unit, Sprite sprite)
        {
            if (DisplayDrawing(unit, sprite))
            {
                if (unitDrawings.TryGetValue(unit, out var previous) && previous != sprite) ReleaseDrawing(previous);
                unitDrawings[unit] = sprite;
            }
            else ReleaseDrawing(sprite);
        }

        public static Renderer FindVisual(GameObject unit)
        {
            if (unit == null) return null;
            Renderer fallback = null;
            foreach (var renderer in unit.GetComponentsInChildren<Renderer>(true))
            {
                if (!IsOriginalBody(renderer, unit.transform)) continue;
                if (renderer.enabled && renderer.gameObject.activeInHierarchy) return renderer;
                if (fallback == null) fallback = renderer;
            }
            return fallback;
        }

        private static bool IsOriginalBody(Renderer renderer, Transform root) =>
            (renderer is SpriteRenderer || renderer is MeshRenderer) && IsOriginalVisual(renderer, root);

        public static void HideOriginalVisuals(GameObject unit)
        {
            if (unit == null) return;
            foreach (var animator in unit.GetComponentsInChildren<Animator>(true))
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var renderer in unit.GetComponentsInChildren<Renderer>(true))
                if (IsOriginalVisual(renderer, unit.transform))
                    renderer.forceRenderingOff = true;
        }

        private static bool IsOriginalVisual(Renderer renderer, Transform root)
        {
            for (var node = renderer.transform; node != null && node != root; node = node.parent)
                if (node.name == DrawingObjectName || node.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) >= 0)
                    return false;
            return true;
        }

        public static bool DisplayDrawing(GameObject unit, Sprite sprite)
        {
            if (unit == null || sprite == null) return false;
            var source = FindVisual(unit);
            if (source == null) return false;
            var overlay = unit.transform.Find(DrawingObjectName)?.GetComponent<SpriteRenderer>();
            if (overlay == null)
            {
                var child = new GameObject(DrawingObjectName, typeof(SpriteRenderer));
                child.layer = source.gameObject.layer;
                child.transform.SetParent(unit.transform, false);
                overlay = child.GetComponent<SpriteRenderer>();
                overlay.sortingLayerID = source.sortingLayerID;
                overlay.sortingOrder = source.sortingOrder;
            }
            overlay.sprite = sprite;
            FitDrawing(overlay.transform, sprite.bounds, unit.transform, source.bounds);
            HideOriginalVisuals(unit);
            return true;
        }

        private static void FitDrawing(Transform overlay, Bounds drawing, Transform root, Bounds fallback)
        {
            Bounds body = fallback;
            bool found = false;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || !IsOriginalBody(renderer, root)) continue;
                Bounds bounds = renderer.bounds;
                if (bounds.size.x <= 0f || bounds.size.y <= 0f) continue;
                if (found) body.Encapsulate(bounds);
                else body = bounds;
                found = true;
            }

            // These are the actor's inherited axes, including any unequal scales
            // or mirroring above the prefab. Fit the painted aspect in world units.
            Vector3 axisX = root.TransformVector(Vector3.right);
            Vector3 axisY = root.TransformVector(Vector3.up);
            float inheritedX = axisX.magnitude;
            float inheritedY = axisY.magnitude;
            if (inheritedX <= 0f || inheritedY <= 0f) return;
            axisX /= inheritedX;
            axisY /= inheritedY;
            float width = Mathf.Abs(axisX.x) * drawing.size.x + Mathf.Abs(axisY.x) * drawing.size.y;
            float height = Mathf.Abs(axisX.y) * drawing.size.x + Mathf.Abs(axisY.y) * drawing.size.y;
            if (width <= 0f || height <= 0f || body.size.x <= 0f || body.size.y <= 0f) return;

            float scale = Mathf.Min(body.size.x / width, body.size.y / height);
            overlay.localScale = new Vector3(scale / inheritedX, scale / inheritedY, 1f);

            // The sprite's local bounds include its authored pivot offset.
            // Center the art across the body and align the painted feet to its base.
            var center = new Vector3(body.center.x, body.min.y + height * scale * 0.5f, body.center.z);
            overlay.position = center - overlay.TransformVector(drawing.center);
        }

        public static void ReleaseDrawing(Sprite sprite)
        {
            if (sprite == null) return;
            var texture = sprite.texture;
            Destroy(sprite);
            if (texture != null) Destroy(texture);
        }

        public void Release()
        {
            foreach (var drawing in cardDrawings) ReleaseDrawing(drawing);
            cardDrawings.Clear();
            foreach (var drawing in unitDrawings.Values) ReleaseDrawing(drawing);
            unitDrawings.Clear();
            if (triggerObject != null) Destroy(triggerObject);
            triggerObject = null;
            request = null;
            usesHotkey = false;
        }

        private void OnDestroy() => Release();
    }
}
