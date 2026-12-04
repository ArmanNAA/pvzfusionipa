using UnityEngine;
using UnityEngine.UI;

namespace GodFruitNinja
{
    public sealed class FruitBladeCursor : Graphic
    {
        private static readonly Color idleColor = new Color(0.9f, 0.96f, 1f, 0.78f);
        private static readonly Color cuttingColor = new Color(1f, 0.82f, 0.25f, 0.98f);
        private static readonly Color outlineColor = new Color(0.05f, 0.08f, 0.12f, 0.75f);

        private GodFruitNinjaController owner;
        private FruitBladeController blade;
        private Canvas overlay;
        private RectTransform overlayRect;

        public static void Create(GodFruitNinjaController controller, FruitBladeController manualBlade)
        {
            if (controller == null) return;

            var layerGo = new GameObject("鼠标刀准星层");
            layerGo.transform.SetParent(controller.transform, false);
            Canvas canvas = layerGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            canvas.enabled = false;

            var cursorGo = new GameObject("鼠标刀准星");
            cursorGo.transform.SetParent(layerGo.transform, false);
            FruitBladeCursor cursor = cursorGo.AddComponent<FruitBladeCursor>();
            cursor.raycastTarget = false;
            cursor.owner = controller;
            cursor.blade = manualBlade;
            cursor.overlay = canvas;
            cursor.overlayRect = layerGo.GetComponent<RectTransform>();
            cursor.rectTransform.sizeDelta = new Vector2(44f, 44f);
            cursor.SetVerticesDirty();
        }

        private void LateUpdate()
        {
            if (owner == null || !owner.Running || owner.ControlsBlocked || TouchSkillRouter.ModalOpen)
            {
                if (overlay != null && overlay.enabled) overlay.enabled = false;
                return;
            }

            bool hasTouch = Input.touchCount > 0;
            Vector2 screenPos;
            bool visible;
            if (hasTouch)
            {
                UnityEngine.Touch t = Input.GetTouch(0);
                visible = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
                screenPos = t.position;
            }
            else if (blade != null && blade.ContinuousTouchSwing)
            {
                visible = true;
                screenPos = RectTransformUtility.WorldToScreenPoint(Camera.main, blade.TouchSwingAim);
            }
            else
            {
                visible = Input.mousePresent;
                screenPos = Input.mousePosition;
            }

            if (!visible)
            {
                if (overlay != null && overlay.enabled) overlay.enabled = false;
                return;
            }

            if (overlay != null && !overlay.enabled) overlay.enabled = true;

            if (overlayRect != null)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRect, screenPos, null, out Vector2 local);
                rectTransform.anchoredPosition = local;
            }
            else
            {
                rectTransform.position = screenPos;
            }

            bool activeCut = blade != null && blade.Cutting;
            Color targetColor = activeCut ? cuttingColor : idleColor;
            if (color != targetColor)
            {
                color = targetColor;
                SetVerticesDirty();
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (overlay != null) overlay.enabled = false;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Color tint = color;
            Ring(mesh, 15f, 11f, outlineColor);
            Ring(mesh, 14f, 12f, tint);
            Rectangle(mesh, -19f, -1.5f, -7f, 1.5f, tint);
            Rectangle(mesh, 7f, -1.5f, 19f, 1.5f, tint);
            Rectangle(mesh, -1.5f, -19f, 1.5f, -7f, tint);
            Rectangle(mesh, -1.5f, 7f, 1.5f, 19f, tint);
        }

        private static void Ring(VertexHelper mesh, float outer, float inner, Color tint)
        {
            const int segs = 24;
            for (int i = 0; i < segs; i++)
            {
                float a0 = (Mathf.PI * 2f * i) / segs;
                float a1 = (Mathf.PI * 2f * (i + 1)) / segs;
                Vector2 p0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                Vector2 p1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                Quad(mesh, p0 * inner, p0 * outer, p1 * outer, p1 * inner, tint);
            }
        }

        private static void Rectangle(VertexHelper mesh, float left, float bottom, float right, float top, Color tint)
        {
            Quad(mesh, new Vector2(left, bottom), new Vector2(left, top), new Vector2(right, top), new Vector2(right, bottom), tint);
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddVert(d, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
