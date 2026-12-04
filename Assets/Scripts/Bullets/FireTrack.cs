using UnityEngine;

public class FireTrack : TrackBullet
{
	protected override void HitZombie(GameObject zombie)
	{
		if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
		{
			HitLand();
			return;
		}

		if ((AdvantureConfig.data?.GetResult(AdvantureLevel.NightPool1, MissionResult.Second) ?? false)
			&& Random.Range(0, 10) == 0)
			target.Warm();

		int damage = target.HasBuff(EffectType.Jala) ? theBulletDamage * 3 : theBulletDamage;
		target.TakeSourcedDamage(DamageType.Shieldless, damage, fromType);
		PlaySound(target);
		Die();
	}

	public override void HitLand()
	{
		if (IsDestructionRequested) return;
		GameAPP.PlaySound(Random.Range(0, 3));
		Die();
	}

	protected override GameObject GetNearestZombie()
	{
		var target = FindClosestTrackedZombie(zombie => zombie.HasBuff(EffectType.Jala))
			?? FindClosestTrackedZombie();
		if (target != null && CreateBullet.Instance != null)
			CreateBullet.Instance.SetLayer(target.GetComponent<Zombie>().theZombieRow, gameObject);
		return target;
	}
}
