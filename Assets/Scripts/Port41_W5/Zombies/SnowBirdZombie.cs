using System.Collections.Generic;
using UnityEngine;

public class SnowBirdZombie : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void PlayEatSound2() { GameAPP.PlaySound(Random.Range(0, 3)); }

    protected override void BodyTakeDamage(int theDamage)
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        base.BodyTakeDamage(theDamage);
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }

    protected override void DieEvent()
    {
        if (CreateItem.Instance != null) CreateItem.Instance.SetCoin(0, 0, 1, 0, transform.position);
    }
}
