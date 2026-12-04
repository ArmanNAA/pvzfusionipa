using UnityEngine;

public class NormalTrack : TrackBullet
{
	protected override void HitZombie(GameObject zombie)
	{
		if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
		{
			HitLand();
			return;
		}

		target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
		PlaySound(target);
		if (fromType == MixData.PlantType.CactusPuff && Bullet_cactus.IsFlying(target))
			target.BeSmall(0.7f);
		Die();
	}
}
