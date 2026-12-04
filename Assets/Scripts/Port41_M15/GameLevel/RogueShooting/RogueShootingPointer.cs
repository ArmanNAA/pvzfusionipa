using UnityEngine;
using UnityEngine.EventSystems;

namespace GameLevel.RogueShooting
{
    public sealed class RogueShootingPointer : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IDragHandler, IInitializePotentialDragHandler, ICancelHandler, ICanvasRaycastFilter
    {
        private RogueShootingTouch owner;
        private RogueShootingTouch.Control control;
        private RectTransform rect;
        private RectTransform handle;

        internal void Bind(RogueShootingTouch controller, RogueShootingTouch.Control channel, RectTransform indicator)
        {
            owner = controller;
            control = channel;
            rect = (RectTransform)transform;
            handle = indicator;
        }

        public bool IsRaycastLocationValid(Vector2 screenPosition, Camera eventCamera) =>
            owner != null && owner.CanOperate;

        internal void SetAxis(Vector2 axis)
        {
            if (handle != null) handle.anchoredPosition = axis * (rect.rect.width * 0.31f);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (owner != null) owner.Begin(control, e, rect);
        }

        public void OnDrag(PointerEventData e)
        {
            if (owner != null) owner.Move(control, e, rect);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (owner != null) owner.End(control, e, rect);
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnCancel(BaseEventData e)
        {
            if (owner != null) owner.CancelAll();
        }

        private void OnDisable()
        {
            if (owner != null) owner.Release(control);
        }
    }
}
