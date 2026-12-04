using UnityEngine;

public class SuperGatlingPumpkin : SuperGatling
{
    protected override void Awake()
    {
        base.Awake();
        isPumpkin = true;
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    public override void TakeDamage(int damage)
    {
        base.TakeDamage(damage);
        ReplaceSprite();
    }

    protected virtual void ReplaceSprite()
    {
        if (transform.childCount < 3) return;
        int firstThreshold = thePlantMaxHealth / 3;
        int secondThreshold = (int)(2L * thePlantMaxHealth / 3);
        if (thePlantHealth == firstThreshold || thePlantHealth == secondThreshold) return;

        int activeStage = thePlantHealth > secondThreshold ? 0 : thePlantHealth > firstThreshold ? 1 : 2;
        for (int i = 0; i < 3; i++)
            transform.GetChild(i).gameObject.SetActive(i == activeStage);
    }
    protected override int GetBulletType() => 0;
}
