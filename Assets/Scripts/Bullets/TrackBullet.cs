using UnityEngine;

public class TrackBullet : Bullet
{
	protected override void CheckZombie(GameObject zombie)
	{
		if (zombie != null && zombie == base.zombie && zombie.TryGetComponent<Zombie>(out var target)
			&& BulletHitFilter.CanHit(this, target, BulletMoveWay.Track) && CanTrackZombie(target))
		{
			hasHitTarget = true;
			HitZombie(zombie);
		}
	}

	protected override void HitZombie(GameObject zombie)
	{
		if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
		{
			HitLand();
			return;
		}

		target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
		GameAPP.PlaySound(80, 0.5f, 1f);
		Die();
	}

	public override void HitLand()
	{
		if (IsDestructionRequested) return;
		GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
		Die();
	}

	protected override void OnTriggerEnter2D(Collider2D collision)
	{
	}

	protected void OnTriggerStay2D(Collider2D collision)
	{
		if (!IsDestructionRequested && !hasHitTarget && BulletHitFilter.TryResolveZombie(collision, out var target))
			CheckZombie(target.gameObject);
	}
}
