using System.Collections.Generic;
using UnityEngine;

public class NutFume : Shooter
{
    public List<GameObject> changes;

    private Plant Ammunition()
    {
        foreach (var p in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
            if (p != null && p.thePlantType == (int)MixData.PlantType.PuffNut && p.thePlantHealth > 0) return p;
        return null;
    }

    protected override bool Shootable() => base.Shootable() && Ammunition() != null;

    protected override void PlantShootUpdate()
    {
        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown >= 0f) return;
        thePlantAttackCountDown = thePlantAttackInterval * Random.Range(.95f, 1.05f);
        if (!base.Shootable()) return;
        var nut = Ammunition();
        if (nut == null) return;
        this.SetAttributeCount(nut.thePlantHealth);
        nut.Die(2);
        anim.SetTrigger("shoot");
    }

    protected override Bullet Shoot1()
    {
        Vector3 origin = shoot != null ? shoot.position : transform.position;
        var go = CreateBullet.Instance.SetBullet(origin.x + .1f, origin.y, thePlantRow, 171, 0);
        if (go == null || !go.TryGetComponent<Bullet>(out var shot)) return null;
        shot.Damage = attackDamage + this.GetAttributeCount();
        shot.fromType = (MixData.PlantType)thePlantType;
        shot.parentPlant = gameObject;
        this.SetAttributeCount(0);
        GameAPP.PlaySound(Random.Range(3, 5), .5f, 1f);
        return shot;
    }

    public override void TakeDamage(int damage)
    {
        base.TakeDamage(damage);
        if (changes != null) foreach (var body in changes) Lawnf.ChangeSprite(thePlantHealth, thePlantMaxHealth, body);
    }
}
