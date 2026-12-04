using UnityEngine;

public class SuperNutShooter : SuperSnowGatling
{
    public SpriteRenderer nutBody;

    protected override int GetBulletType() => 2;

    protected override Bullet Shoot1()
    {
        int chance = Lawnf.TravelUltimate(50) ? 6 : 2;
        if (Random.Range(0, 100) < chance)
        {
            timer = 5f;
            damageProtectionUntil = Time.time + 5f;
            flashCountDown = 5f;
            Recover(thePlantMaxHealth);
            shieldHealth += thePlantMaxHealth / 4;
            anim.SetTrigger("superShoot");
            return null;
        }
        var go = FireGatlingProjectile(GetGatlingMuzzle(), GetBulletType(), attackDamage);
        GameAPP.PlaySound(Random.Range(3, 5), .5f, 1f);
        return go != null ? go.GetComponent<Bullet>() : null;
    }

    public void AnimShoot2() => Shoot2();

    protected override Bullet Shoot2()
    {
        int count = Lawnf.TravelUltimate(51) ? 2 : 1;
        for (int i = 0; i < count; i++)
        {
            var go = board.createPlant.SetPlant(thePlantColumn, thePlantRow, 255, isFreeSet: true);
            if (go != null && go.TryGetComponent<BigWallNut>(out var rolling)) rolling.dmg = attackDamage * 20;
        }
        return null;
    }

    public override void TakeDamage(int damage)
    {
        base.TakeDamage(Mathf.Min(damage, thePlantMaxHealth / 4));
        if (nutBody != null) Lawnf.ChangeSprite(thePlantHealth, thePlantMaxHealth, nutBody.gameObject);
    }

    public override void Crashed()
    {
        if (Time.time < damageProtectionUntil) return;
        base.Crashed();
    }
}
