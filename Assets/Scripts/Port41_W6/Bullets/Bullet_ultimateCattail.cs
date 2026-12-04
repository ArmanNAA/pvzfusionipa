using UnityEngine;

public class Bullet_ultimateCattail : Bullet
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
            Detonate(target.board, target.theZombieRow);
        else
            HitLand();
    }

    public override void HitLand()
    {
        Plant source = parentPlant != null ? parentPlant.GetComponent<Plant>() : null;
        Detonate(source != null ? source.board : Board.Instance, theBulletRow);
    }

    private void Detonate(Board owner, int row)
    {
        if (IsDestructionRequested) return;

        if (owner != null)
        {
            var blast = owner.boardAction.CreateConfiguredCherryBlast(transform.position, row, CherryBombType.BulletAll,
                Damage, fromType, isZombieBullet);
            if (blast != null)
                blast.Detonate();
        }
        Die();
    }

    protected override void Update()
    {
        base.Update();
        if (transform.childCount > 0 && TryGetComponent<Rigidbody2D>(out var rb))
            transform.GetChild(0).rotation = Lawnf.GetRotateFromSpeed(rb.velocity);
    }

    protected override void Awake()
    {
        base.Awake();
    }
}
