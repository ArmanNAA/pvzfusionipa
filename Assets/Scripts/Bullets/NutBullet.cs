using UnityEngine;

public class NutBullet : Bullet
{
	protected override void HitZombie(GameObject zombie)
	{
		Zombie target = zombie.GetComponent<Zombie>();
		target.TakeSourcedDamage(DamageType.Normal, Damage, fromType);
		CreateParticle.SetParticle(ParticleType.NutSplat, transform.position, theBulletRow);
		PlaySound(target);
	}

	protected override void OnTriggerEnter2D(Collider2D collision)
	{
		if (!BulletHitFilter.TryResolveZombie(collision, out var target)
			|| !BulletHitFilter.CanHitZombie(this, target)
			|| !TryRecordDistinctHit(target.gameObject))
			return;

		HitZombie(target.gameObject);
	}

	public override void HitLand()
	{
		CreateParticle.SetParticle(ParticleType.NutSplat, transform.position, theBulletRow);
		GameAPP.PlaySound(Random.Range(0, 3));
		Die();
	}
}
