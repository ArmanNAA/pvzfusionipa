using UnityEngine;

public class ScaredyPotato : ScaredyShroom
{
    protected override void Start()
    {
        base.Start();
        this.SetAttributeCountdown(20f);
        thePlantAttackCountDown = 0f;
    }

    protected override Bullet Shoot1()
    {
        Vector3 muzzle = shoot != null ? shoot.position : transform.position;
        var go = Port41BulletHelper.SpawnBullet(muzzle.x + .1f, muzzle.y, thePlantRow, 92, 0);
        if (go == null || !go.TryGetComponent<Bullet>(out var shot)) return null;
        bool armed = attributeCountdown <= 0f;
        shot.Damage = armed ? attackDamage : (int)(.1f * attackDamage);
        shot.fromType = (MixData.PlantType)thePlantType;
        shot.parentPlant = gameObject;
        if (armed)
        {
            TakeDamage(75);
            FlashOnce();
        }
        GameAPP.PlaySound(57, .5f, 1f);
        return shot;
    }

    public override void AttributeEvent()
    {
        var head = transform.GetChild(0);
        if (head.childCount < 2) return;
        head.GetChild(0).gameObject.SetActive(true);
        head.GetChild(1).gameObject.SetActive(false);
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (attributeCountdown > 0f || board == null) return;
        AoeDamage.SmallBombPotato(transform.position, 1f, zombieLayer, thePlantRow, attackDamage, thePlantType);
        ParticleManager.Instance?.SetParticle(8, transform.position, thePlantRow);
        GameAPP.PlaySound(47, .5f, 1f);
    }
}
