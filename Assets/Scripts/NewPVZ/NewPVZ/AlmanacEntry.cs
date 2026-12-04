using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NewPVZ
{
    public sealed class AlmanacEntry : MonoBehaviour
    {
        [SerializeField] private TheButton button;
        [SerializeField] private Image portrait;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private GameObject highlight;

        internal void Show(string name, Sprite sprite, bool unlocked, UnityAction onClick)
        {
            if (portrait != null)
            {
                portrait.sprite = sprite;
                portrait.enabled = unlocked && sprite != null;
            }
            if (title != null)
                title.text = unlocked ? name : "? ? ?";
            if (highlight != null)
                highlight.SetActive(false);
            if (button != null && button.onClick != null && onClick != null)
                button.onClick.AddListener(onClick);
        }

        internal void SetSelected(bool selected)
        {
            if (highlight != null)
                highlight.SetActive(selected);
        }
    }
}
