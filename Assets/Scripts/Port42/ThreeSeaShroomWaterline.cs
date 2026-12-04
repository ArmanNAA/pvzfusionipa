using UnityEngine;

public sealed class ThreeSeaShroomWaterline : MonoBehaviour
{
    private Sprite maskSprite;

    private void Awake()
    {
        Transform shadowTr = transform.Find("Shadow");
        if (shadowTr == null) return;

        GameObject maskObj = new GameObject("WaterlineMask");
        maskObj.layer = gameObject.layer;
        maskObj.transform.SetParent(transform, false);
        maskObj.transform.localPosition = shadowTr.localPosition + Vector3.up * 0.015f;
        maskObj.transform.localScale = new Vector3(30f, 30f, 1f);

        Texture2D tex = Texture2D.whiteTexture;
        maskSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0f));

        SpriteMask mask = maskObj.AddComponent<SpriteMask>();
        mask.sprite = maskSprite;
        mask.alphaCutoff = 0.1f;

        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr != null && sr.name.StartsWith("ThreePeater_stem"))
                sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }
    }

    private void OnDestroy()
    {
        if (maskSprite == null) return;
        if (Application.isPlaying)
            Destroy(maskSprite);
        else
            DestroyImmediate(maskSprite);
    }
}
