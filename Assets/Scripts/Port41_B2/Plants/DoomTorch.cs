using UnityEngine;

public class DoomTorch : TorchWood
{
    protected override void Start()
    {
        base.Start();
        Charge(60f);
    }

    public override void AttributeEvent()
    {
        attributeCountdown = 0f;
        this.SetPlantStatus(PlantStatus.Default);
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetBool("active", false);
    }

    public void Charge(float timer)
    {
        if (this.GetPlantStatus() == PlantStatus.Default)
        {
            this.SetPlantStatus(PlantStatus.DoomTorch_active);
            if (anim != null && anim.runtimeAnimatorController != null)
            {
                anim.SetTrigger("charge");
                anim.SetBool("active", true);
            }
        }
        SetAttributeCountdown(Mathf.Min(600f, attributeCountdown + timer));
        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        ParticleManager.Instance?.Spawn(ParticleType.AttackEnergy, position + Vector3.up * 0.5f, thePlantRow);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!TryGetIncomingBullet(collision, out var bullet)) return;

        int type = JalaTorch.TorchBulletType(bullet);
        if (this.GetPlantStatus() == PlantStatus.DoomTorch_active)
        {
            if (type is 0 or 25 or 26 or 27)
            {
                if (JalaTorch.ConvertBullet(bullet, this, 110, 30)) this.AddAttributeCount(1);
            }
            else if (type == 15)
            {
                JalaTorch.ConvertBullet(bullet, this, 0, 0);
            }
            else if ((type == 23 || type == 123) && bullet.bulletStatus == BulletStatus.Default)
            {
                int bonus = (type == 23 ? 5 : 1) * bullet.Damage;
                if (!JalaTorch.ConvertBullet(bullet, this, type == 23 ? 125 : 124, bonus, out var converted)) return;
                converted.bulletStatus = BulletStatus.Doom_big;

                if (attributeCountdown > 10f)
                    SetAttributeCountdown(attributeCountdown - 10f);
                else
                    AttributeEvent();
            }
            return;
        }

        if ((type == 0 || type == 15) &&
            JalaTorch.ConvertBullet(bullet, this, type == 0 ? 25 : 0, type == 0 ? 20 : 0))
            this.AddAttributeCount(1);

        if (this.GetAttributeCount() > 60)
        {
            this.SetAttributeCount(0);
            Charge(60f);
        }
    }
}
