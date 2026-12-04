using UnityEngine;

public class Apple : Plant
{
    public SpriteRenderer shield;

    protected override void Start()
    {
        base.Start();
        if (shield != null) shield.gameObject.SetActive(true);
    }

    protected override void OnFixedUpdate()
    {
        if (attributeCountdown <= 0f && this.GetAttributeCount() < 4000)
        {
            this.AddAttributeCount(1);
            InitText();
        }
        if (shield != null)
            shield.color = new Color(1f, 1f, 1f, Mathf.Clamp01(this.GetAttributeCount() / 4000f));
    }

    protected override bool Instead(int damage)
    {
        if (this.GetAttributeCount() <= 0 || damage <= 0) return false;
        this.SetAttributeCount(Mathf.Max(0, this.GetAttributeCount() - damage));
        attributeCountdown = this.GetAttributeCount() == 0 ? 5f : 1f;
        InitText();
        return true;
    }

    public override void TakeDamage(int damage)
    {
        if (!Instead(damage)) base.TakeDamage(damage);
    }

    protected override void OnAfterInitText()
    {
        GetComponentInChildren<HealthSlider>(true)?.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }
}
