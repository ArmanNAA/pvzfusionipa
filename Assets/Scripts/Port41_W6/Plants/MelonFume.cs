using UnityEngine;

public class MelonFume : Melonpult
{
    [SerializeField] protected float timer;

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(1f);
    }

    protected override int GetBulletType() => 103;

    public override void AttributeEvent()
    {
        if (this.GetPlantStatus() == PlantStatus.Default)
        {
            anim.SetTrigger("charge");
            this.SetPlantStatus(PlantStatus.Melonfume_charge);
        }
        this.SetAttributeCountdown(1f);
    }

    protected override void OnUpdate() => TimerUpdate();

    protected virtual void TimerUpdate() => timer = Mathf.Min(30f, timer + Time.deltaTime * thePlantSpeed);

    protected override void PlantShootUpdate()
    {
        if (this.GetPlantStatus() == PlantStatus.Melonfume_charge && timer > 1.5f)
            base.PlantShootUpdate();
    }

    protected override bool CheckRange(Zombie target)
    {
        float distance = target.shadow.transform.position.x - shadow.transform.position.x;
        return distance > 0f && distance < 7f;
    }

    protected virtual int GetBulletDamage() => attackDamage + (int)(timer * (attackDamage / 2));

    protected override void UniqueEffect(Bullet bullet)
    {
        if (bullet == null) return;
        bullet.Damage = GetBulletDamage();
        this.SetAttributeCountdown(1f);
        timer = 0f;
    }
}
