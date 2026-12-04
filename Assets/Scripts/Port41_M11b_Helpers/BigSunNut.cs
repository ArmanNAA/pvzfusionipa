using UnityEngine;

public class BigSunNut : BigWallNut
{
    private int scaleLevel;
    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 1f;
    }

    protected override void Start()
    {
        base.Start();
        if (transform.childCount > 1)
        {
            var glow = transform.GetChild(1);
            if (glow != null)
            {
                glow.gameObject.SetActive(true);
                if (glow.TryGetComponent<SpriteRenderer>(out var sr)) sr.enabled = true;
            }
        }
        thePlantMaxHealth = Mathf.Max(thePlantMaxHealth, 4000);
        thePlantHealth = Mathf.Min(thePlantMaxHealth, Mathf.Max(thePlantHealth, 4000));
        UpdateText();
    }
    public override void AttributeEvent()
    {
        if (anim != null) anim.Play("Round");
        this.SetPlantStatus(PlantStatus.BigSunNut_round);
    }
    protected virtual void Round() { }
    public virtual void Larger()
    {
        attributeCountdown = 1f;
        scaleLevel = Mathf.Min(6, scaleLevel + 1);
        float mult = 1f + scaleLevel * 0.12f;
        transform.localScale = new Vector3(mult, mult, 1f);
        AdjustPositionY(scaleLevel * 0.05f);
        thePlantMaxHealth += 400;
        Recover(400);
        if (board != null && CreateCoin.Instance != null)
            CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0, transform.position);
        if (anim != null) anim.SetFloat("Speed", Mathf.Max(1f, 2f - scaleLevel * .1f));
    }
}
