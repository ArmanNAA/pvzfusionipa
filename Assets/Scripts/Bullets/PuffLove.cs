using System.Collections.Generic;
using UnityEngine;

public class PuffLove : Bullet
{
	protected override void HitZombie(GameObject zombie)
	{
		if (IsDestructionRequested || zombie == null || !zombie.TryGetComponent<Zombie>(out var component)) return;
		PlaySound(component);
		AttackZombie(component.theZombieRow);
		Die();
	}

	public override void HitLand()
	{
		if (IsDestructionRequested) return;
		GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
		AttackZombie(theBulletRow);
		Die();
	}

	private void AttackZombie(int row)
	{
		ParticleManager.Instance?.Spawn(ParticleType.FumeColorful2, transform.position, theBulletRow);
		var owner = GetComponentInParent<Board>() ?? Board.Instance;
		var hit = new HashSet<Zombie>();
		foreach (Collider2D contact in Physics2D.OverlapCircleAll(transform.position, 1.5f, zombieLayer))
		{
			if (contact == null || !contact.TryGetComponent<Zombie>(out var target) || !target.Alive
				|| (owner != null && target.board != owner) || Mathf.Abs(target.theZombieRow - row) > 1
				|| target.isMindControlled || !IsInLandAoeRange(target.theStatus)
				|| !hit.Add(target))
				continue;
			target.TakeSourcedDamage(DamageType.NormalAll, Damage, fromType);
			if (target.Alive) TrySetMindControl(target);
		}
	}

	private static bool IsInLandAoeRange(int status) => (ZombieStatus)status is not
		(ZombieStatus.Dying or ZombieStatus.Snokle_inWater or ZombieStatus.Flying or ZombieStatus.Miner_digging
		or ZombieStatus.Imp_fly or ZombieStatus.Polo_bigJump or ZombieStatus.Boss or ZombieStatus.Bungi_wating
		or ZombieStatus.Bungi_down or ZombieStatus.Bungi_up or ZombieStatus.Bungi_awake);

	private void TrySetMindControl(Zombie zombie)
	{
		float ratio = Mathf.Clamp01((zombie.theHealth + (float)zombie.theFirstArmorHealth) /
			Mathf.Max(1f, zombie.theMaxHealth + (float)zombie.theFirstArmorMaxHealth));
		float resistance = Lawnf.TravelUltimate(UltiBuff.普度众生)
			? Mathf.Pow(ratio, 0.3f) : Mathf.Sqrt(ratio / 0.6f);
		float chance = Mathf.Min(0.25f, 1f - resistance);
		if (Random.value < chance) zombie.SetMindControl();
	}
}
