using UnityEngine;

public class Bullet_iceSword : Bullet
{
    private int _pierceLeft = 4;

    protected override void Update()
    {
        if (!throwing) base.Update();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            base.HitZombie(zombie);
            return;
        }

        if (TryRecordDistinctHit(zombie))
        {
            target.TakeDamage(3, theBulletDamage);
            target.SetCold(8f);
            PlaySound(target);
            _pierceLeft--;
        }

        if (_pierceLeft <= 0)
            Die();
        else
            hasHitTarget = false;
    }

    protected override void FixedUpdate()
    {
        if (IsDestructionRequested) return;
        if (throwing)
        {
            if (GameAPP.theGameStatus == 0)
            {
                Vector3 start = transform.position;
                JumpUpdate();
                Vector2 delta = transform.position - start;
                if (delta.sqrMagnitude > 0.0001f) transform.rotation = Lawnf.GetRotateFromSpeed(delta);
            }
            return;
        }
        base.FixedUpdate();
        if (GameAPP.theGameStatus != 0) return;
        if (TryGetComponent<Rigidbody2D>(out var rb) && rb.velocity.sqrMagnitude > 0.01f)
            transform.rotation = Lawnf.GetRotateFromSpeed(rb.velocity);
    }

    protected override void HitPlant(GameObject plant)
    {
        if (plant != null && plant.TryGetComponent<Plant>(out var p))
        {
            p.TakeDamage(theBulletDamage);
            p.FlashOnce();
            p.TryBeDisable(5f, false);
        }
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
