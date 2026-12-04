using UnityEngine;

public class MiniSandMonster : Zombie
{
    private int passesRemaining = 3;

    public virtual void CanAttack() => anim?.SetBool("isAttacking", false);

    public override bool CanAttack(IDamageable target) => false;

    public override void TakeDamage(int theDamageType, int theDamage)
    {
        if (Random.Range(0, 3) != 0)
            base.TakeDamage(theDamageType, theDamage);
    }

    protected override void BodyTakeDamage(int theDamage) => theHealth -= theDamage;

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying || isMindControlled
            || board == null || collision == null || !collision.TryGetComponent<Plant>(out var plant)
            || plant.board != board || plant.thePlantRow != theZombieRow || plant.thePlantHealth <= 0
            || plant.isAshy || plant.isFly || plant is Bamboo)
            return;

        if (passesRemaining > 0 && Random.Range(0, 3) != 0 && TryGetComponent<Collider2D>(out var ownCollider))
        {
            Physics2D.IgnoreCollision(ownCollider, collision);
            passesRemaining--;
            return;
        }

        GameAPP.PlaySound(7, 0.5f, 1f);
        plant.FlashOnce();
        plant.TakeDamage(Mathf.Max(0, Mathf.RoundToInt(theHealth)));
        Die();
    }
}
