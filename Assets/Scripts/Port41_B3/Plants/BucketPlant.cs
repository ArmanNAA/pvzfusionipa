using UnityEngine;

public class BucketPlant : Plant
{
    protected override void Awake()
    {
        base.Awake();
        isShort = true;
    }

    protected override void Start()
    {
        base.Start();
        ReplaceSprite();
    }

    public override void Recover(int health)
    {
        base.Recover(health);
        ReplaceSprite();
    }

    public override void TakeDamage(int damage)
    {
        base.TakeDamage(damage);
        ReplaceSprite();
    }

    protected void ReplaceSprite()
    {
        bool healthy = thePlantHealth >= thePlantMaxHealth * 2 / 3;
        bool damaged = !healthy && thePlantHealth >= thePlantMaxHealth / 3;
        bool critical = !healthy && !damaged;

        Transform body = transform.Find("Body");
        Transform damagedBody = body != null ? body.Find("Body_1") : null;
        Transform criticalBody = body != null ? body.Find("Body_2") : null;
        if (damagedBody != null && criticalBody != null && body.TryGetComponent<SpriteRenderer>(out var renderer))
        {
            // The damaged renderers are children of Body and need their parent to stay active.
            renderer.enabled = healthy;
            damagedBody.gameObject.SetActive(damaged);
            criticalBody.gameObject.SetActive(critical);
        }
        else if (transform.childCount >= 3)
        {
            transform.GetChild(0).gameObject.SetActive(healthy);
            transform.GetChild(1).gameObject.SetActive(damaged);
            transform.GetChild(2).gameObject.SetActive(critical);
        }
    }
}
