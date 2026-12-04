using UnityEngine;

public class IcePumpkin : Pumpkin
{
    public GameObject back;
    private static bool releasingCold;

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(5f);
    }

    public override void AttributeEvent()
    {
        this.SetAttributeCountdown(5f);
        if (this.GetAttributeCount() > 1) OnClicked(null);
    }

    protected override void ReplaceSprite()
    {
        if (back != null) Lawnf.ChangeSprite(thePlantHealth, thePlantMaxHealth, back);
    }

    public override bool OnEat(Zombie eater)
    {
        eater.SetCold(4f);
        eater.AddfreezeLevel(5);
        return base.OnEat(eater);
    }

    public bool StoragedCool(Vector2 origin)
    {
        int count = this.GetAttributeCount();
        Vector2 center = shadow.transform.position + Vector3.up * 0.5f;
        if (releasingCold || count >= 3 || Vector2.Distance(origin, center) > 1.5f) return false;
        ParticleManager.Instance?.SetParticle(85, center, thePlantRow);
        this.SetAttributeCount(count + 1);
        UpdateText();
        return true;
    }

    public override bool OnClicked(Mouse mouse)
    {
        int count = this.GetAttributeCount();
        if (count <= 0 || board == null) return false;
        releasingCold = true;
        try
        {
            board.boardAction.CreateFreeze(shadow.transform.position + Vector3.up * 0.5f, 4f);
        }
        finally { releasingCold = false; }
        this.SetAttributeCount(count - 1);
        UpdateText();
        return true;
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }
}
