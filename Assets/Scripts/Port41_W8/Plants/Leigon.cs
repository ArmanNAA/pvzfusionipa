using UnityEngine;

public class Leigon : Plantwalker
{
    protected override bool Reverse => true;

    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        if (shadow != null) thePlantColumn = Lawnf.GetColumnFromX(shadow.transform.position.x);
    }

    protected override void AttackZombie(Zombie target)
    {
        base.AttackZombie(target);
        GameAPP.PlaySound(Random.Range(129, 131));
    }

    public override void Crashed()
    {
        if (!TravelRoguePlant.HasCrushProtection(this)) TakeDamage(20);
    }

    public override void Die(int reason = 0)
    {
        if (reason != 0 || GameAPP.theGameStatus != 0 || anim == null)
        {
            base.Die(reason);
            return;
        }
        if (animDie) return;
        animDie = true;
        if (TryGetComponent(out Collider2D contact)) contact.enabled = false;
        anim.SetTrigger("die");
        facingLeft = false;
        RotationUpdate();
        thePlantHealth = 1;
    }

    public void AnimDie() => base.Die();
}
