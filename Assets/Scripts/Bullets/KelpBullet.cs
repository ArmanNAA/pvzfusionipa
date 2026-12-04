using UnityEngine;

public class KelpBullet : Bullet
{
	protected override void HitZombie(GameObject zombie)
	{
		if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
		{
			HitLand();
			return;
		}

		target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
		if (target.inWater)
			target.SetKelped(2f);
		PlaySound(target);
		Die();
	}

	public override void HitLand()
	{
		if (IsDestructionRequested) return;
		GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
		Die();
	}
}
