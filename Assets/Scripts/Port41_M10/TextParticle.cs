using TMPro;
using UnityEngine;

public class TextParticle : Particle
{
    private Transform animatedText;

    private TMP_Text tmp;
    private TextMesh legacyText;

    protected override void Awake()
    {
        base.Awake();
        tmp = GetComponentInChildren<TMP_Text>(true);
        if (tmp == null) legacyText = GetComponentInChildren<TextMesh>(true);
        if (transform.childCount > 0) animatedText = transform.GetChild(0);
    }

    public void SetText(string value)
    {
        if (tmp != null) tmp.text = value;
        else if (legacyText != null) legacyText.text = value;
    }

    protected override void Tick(float dt)
    {
        base.Tick(dt);
        if (animatedText == null) return;
        float scale = existTimer < 0.2f
            ? Mathf.Lerp(0.3f, 1f, existTimer / 0.2f)
            : Mathf.Lerp(1f, 0.5f, (existTimer - 0.2f) / 0.7f);
        animatedText.localScale = Vector3.one * scale;
    }
}
