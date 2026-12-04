using UnityEngine;

public class SquashSpike : Caltrop
{
	protected override void AnimAttack()
	{
		KillCar();
		if (shadow == null) return;

		Vector3 origin = shadow.transform.position;
		float pushDistance = AdvantureData.GetResult(30, 1) ? 0.24f : 0.2f;
		var source = (MixData.PlantType)thePlantType;
		bool hit = false;
		foreach (var collider in Physics2D.OverlapBoxAll(origin, Vector2.one, 0f, zombieLayer))
		{
			if (!collider.TryGetComponent<Zombie>(out var zombie) || zombie.theZombieRow != thePlantRow
				|| !SearchUniqueZombie(zombie))
				continue;

			hit = true;
			zombie.TakeSourcedDamage(DamageType.Shieldless, attackDamage, source);
			zombie.KnockBack(pushDistance, 1);
		}

		if (!hit) return;

		GameAPP.PlaySound(Random.Range(0, 3));
		GameAPP.PlaySound(Random.Range(72, 74));
		GameObject shot = CreateBullet.Instance?.SetBullet(origin.x, origin.y + 0.5f, thePlantRow, 28, 0);
		if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
		{
			bullet.Damage = attackDamage * 2;
			bullet.fromType = source;
		}
	}
}
