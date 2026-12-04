using UnityEngine;

public class IceDoomBullet : Bullet
{
	protected override void HitZombie(GameObject target)
	{
		if (target == null || !target.TryGetComponent<Zombie>(out var zombie))
			return;

		zombie.AddfreezeLevel(5);
		AoeDamage.MidBomb(transform.position, 1.5f, zombieLayer, theBulletRow, theBulletDamage / 2, (int)fromType);
		int damage = zombie.isFrozen ? theBulletDamage * 4 : theBulletDamage;
		zombie.TakeSourcedDamage(DamageType.IceAll, damage, fromType);
		ShowImpact(zombie.theZombieRow);
	}

	public override void HitLand()
	{
		if (IsDestructionRequested) return;

		ShowImpact(theBulletRow);
		AoeDamage.MidBomb(transform.position, 1.5f, zombieLayer, theBulletRow, 10, (int)fromType);
		Die();
	}

	private void ShowImpact(int row)
	{
		CreateParticle.SetParticle(ParticleType.IceDoomSplat, transform.position, row);
		GameAPP.PlaySound(70, 0.5f, 1f);
	}

	protected override void OnTriggerEnter2D(Collider2D collision)
	{
		if (hitTimes >= 3 || !BulletHitFilter.TryResolveZombie(collision, out var target) || !target.CompareTag("Zombie")
			|| target.theZombieRow != theBulletRow || target.isMindControlled || target.theStatus == 7
			|| (target is PolevaulterZombie jumper && jumper.polevaulterStatus == 1)
			|| !TryRecordDistinctHit(target.gameObject))
			return;

		hitTimes++;
		HitZombie(target.gameObject);
		if (hitTimes == 3)
			Die();
	}
}
