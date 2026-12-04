using UnityEngine;

public class PotatoPea : Pea
{
	protected override void HitZombie(GameObject zombie)
	{
		if (isHot)
		{
			FireZombie(zombie);
			return;
		}
		if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
		{
			HitLand();
			return;
		}

		target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
		CreateParticle.SetParticle(ParticleType.PotatoSplat, transform.position, target.theZombieRow);
		PlaySound(target);
		Die();
	}

	public override void HitLand()
	{
		if (IsDestructionRequested) return;
		CreateParticle.SetParticle(ParticleType.PotatoSplat, transform.position, theBulletRow);
		GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
		Die();
	}
}
