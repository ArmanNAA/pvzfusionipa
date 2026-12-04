using UnityEngine;

public class IceTrack : TrackBullet
{
	protected override void HitZombie(GameObject zombie)
	{
		if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
		{
			HitLand();
			return;
		}

		if ((AdvantureConfig.data?.GetResult(AdvantureLevel.NightPool1, MissionResult.Second) ?? false)
			&& Random.Range(0, 5) == 0)
		{
			target.SetCold(5f);
		}

		int damage = theBulletDamage;
		if (target.isFrozen)
			damage *= 4;
		else if (target.HasBuff(EffectType.Cold))
			damage *= 2;

		target.TakeSourcedDamage(DamageType.Normal, damage, fromType);
		PlaySound(target);
		Die();
	}

	protected override GameObject GetNearestZombie()
	{
		var target = FindClosestTrackedZombie(zombie => CanAcquireTrackZombie(zombie) && zombie.HasBuff(EffectType.Cold))
			?? FindClosestTrackedZombie(zombie => CanAcquireTrackZombie(zombie) && zombie.theStatus == (int)ZombieStatus.Flying)
			?? FindClosestTrackedZombie();
		if (target != null && CreateBullet.Instance != null)
			CreateBullet.Instance.SetLayer(target.GetComponent<Zombie>().theZombieRow, gameObject);
		return target;
	}
}
