using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NewPVZ
{
    public sealed class MultipleChoiceOption : MonoBehaviour, IPointerClickHandler, IEventSystemHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI introduce;
        [SerializeField] private Image preview;
        [SerializeField] private GameObject selectOutline;
        private Action onSelect;

        internal void Show(string name, string recipe, Sprite sprite, Action select)
        {
            if (title != null) title.text = name;
            if (introduce != null) introduce.text = recipe;
            if (preview != null)
            {
                preview.sprite = sprite;
                preview.enabled = sprite != null;
            }
            if (selectOutline != null) selectOutline.SetActive(false);
            onSelect = select;
        }

        internal void SetSelected(bool selected)
        {
            if (selectOutline != null) selectOutline.SetActive(selected);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            GameAPP.audioManager?.PlaySound(SoundType.Tap, 0.5f);
            onSelect?.Invoke();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            GameAPP.cursorManager?.SetCursor(CursorType.Click);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            GameAPP.cursorManager?.SetCursor(CursorType.Default);
        }

        public void OnAnimOver()
        {
            Animator anim = GetComponent<Animator>();
            if (anim != null) anim.enabled = false;
        }
    }
}
