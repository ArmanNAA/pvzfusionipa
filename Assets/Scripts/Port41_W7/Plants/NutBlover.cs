using UnityEngine;

public class NutBlover : Plant
{
    private float timeSinceDamage;

    protected override void Awake()
    {
        base.Awake();
        isFly = true;
        isNut = true;
    }

    protected override void Start()
    {
        base.Start();
        ReplaceSprite();
    }

    public override void TakeDamage(int damage)
    {
        int previousHealth = thePlantHealth;
        base.TakeDamage(damage);
        if (thePlantHealth < previousHealth) timeSinceDamage = 0f;
        ReplaceSprite();
    }

    public override void Recover(int health)
    {
        base.Recover(health);
        ReplaceSprite();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        timeSinceDamage += Time.fixedDeltaTime;
        if (timeSinceDamage <= 10f || thePlantHealth >= thePlantMaxHealth) return;

        thePlantHealth++;
        ReplaceSprite();
    }

    protected virtual void ReplaceSprite()
    {
        Transform body = transform.Find("Wallnut_body");
        if (body == null || body.childCount < 2 || !body.TryGetComponent<SpriteRenderer>(out var healthy))
            return;

        long scaledHealth = 3L * thePlantHealth;
        bool healthyStage = scaledHealth > 2L * thePlantMaxHealth;
        bool damagedStage = scaledHealth >= thePlantMaxHealth && !healthyStage;
        healthy.enabled = healthyStage;
        body.GetChild(0).gameObject.SetActive(damagedStage);
        body.GetChild(1).gameObject.SetActive(!healthyStage && !damagedStage);
    }
}
