using UnityEngine;
using UnityEngine.UI;

public class ZombieCardPackage : MonoBehaviour
{
    public Image backgroundIcon;
    public CardUI card;

    public void UpdateSprite(Sprite sprite)
    {
        if (backgroundIcon == null || sprite == null) return;
        backgroundIcon.sprite = sprite;
        backgroundIcon.SetNativeSize();
        var rt = backgroundIcon.rectTransform;
        if (rt != null && rt.sizeDelta.x > 0f)
        {
            float maxDim = Mathf.Max(rt.sizeDelta.x, rt.sizeDelta.y);
            if (maxDim > 80f) rt.sizeDelta *= 80f / maxDim;
        }
        transform.localScale = Vector3.one;
    }
}
