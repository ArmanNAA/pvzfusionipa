using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NewPVZ
{
    public class TheButton : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private static readonly Vector2Int offset = new Vector2Int(2, -2);
        public Image toHighLight;
        public Sprite highLightSprite;
        public RectTransform moveRect;
        public bool grave;
        public UnityEvent onClick;
        public UnityEvent onDown;
        public UnityEvent onEnter;
        public UnityEvent onExit;
        private Sprite normalSprite;
        private Vector2 originalPos;
        private bool mouseOver;
        private bool pressed;

        public bool Interactable { get; set; } = true;

        public void HighLight()
        {
            if (toHighLight == null || highLightSprite == null) return;
            if (normalSprite == null) normalSprite = toHighLight.sprite;
            toHighLight.sprite = highLightSprite;
        }

        public void DisHighLight()
        {
            if (toHighLight != null && normalSprite != null)
                toHighLight.sprite = normalSprite;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!Interactable) return;
            onClick?.Invoke();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Interactable) return;
            onDown?.Invoke();
            GameAPP.audioManager?.PlaySound(grave ? SoundType.GraveButtonClick : SoundType.ButtonClick);
            if (moveRect != null)
            {
                if (!pressed)
                {
                    originalPos = moveRect.anchoredPosition;
                    pressed = true;
                }
                moveRect.anchoredPosition = originalPos + (Vector2)offset;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (moveRect != null && pressed)
            {
                moveRect.anchoredPosition = originalPos;
                pressed = false;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            mouseOver = true;
            onEnter?.Invoke();
            HighLight();
            GameAPP.cursorManager?.SetCursor(CursorType.Click);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            mouseOver = false;
            onExit?.Invoke();
            DisHighLight();
            GameAPP.cursorManager?.SetCursor(CursorType.Default);
        }

        private void OnDisable()
        {
            if (moveRect != null && pressed)
            {
                moveRect.anchoredPosition = originalPos;
                pressed = false;
            }
            DisHighLight();
            if (mouseOver)
            {
                mouseOver = false;
                GameAPP.cursorManager?.SetCursor(CursorType.Default);
            }
        }

        private void OnDestroy()
        {
            if (mouseOver)
            {
                mouseOver = false;
                GameAPP.cursorManager?.SetCursor(CursorType.Default);
            }
        }
    }
}
