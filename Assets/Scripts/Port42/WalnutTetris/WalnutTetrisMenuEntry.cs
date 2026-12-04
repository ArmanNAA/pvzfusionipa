using TMPro;
using UnityEngine;

namespace WalnutTetris
{
    public sealed class WalnutTetrisMenuEntry : MonoBehaviour
    {
        private void Awake()
        {
            TextMeshProUGUI label = GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
                label.text = WalnutTetrisText.menuTitle;
        }
    }
}
