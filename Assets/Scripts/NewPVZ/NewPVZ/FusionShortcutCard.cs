using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewPVZ
{
    internal sealed class FusionShortcutCard : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private bool hovered;
        internal Action<int, Vector2> Pick { get; set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData != null)
                InputManager.RecordPointerPosition(eventData.position);
            Pick?.Invoke(eventData != null ? eventData.pointerId : -1, eventData != null ? eventData.position : InputManager.GetPointerScreenPosition());
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            GameAPP.cursorManager?.SetCursor(CursorType.Click);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            GameAPP.cursorManager?.SetCursor(CursorType.Default);
        }

        private void OnDisable()
        {
            if (hovered)
            {
                hovered = false;
                GameAPP.cursorManager?.SetCursor(CursorType.Default);
            }
        }
    }
}
