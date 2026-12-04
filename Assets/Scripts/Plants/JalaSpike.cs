using UnityEngine;

public class JalaSpike : Caltrop
{
	protected override void AnimAttack()
	{
		KillCar();
		if (shadow == null) return;

		bool hit = false;
		foreach (var collider in Physics2D.OverlapBoxAll(shadow.transform.position, Vector2.one, 0f))
		{
			if (!collider.TryGetComponent<Zombie>(out var zombie) || zombie.theZombieRow != thePlantRow
				|| !SearchUniqueZombie(zombie))
				continue;

			hit = true;
			zombie.TakeSourcedDamage(DamageType.Shieldless, attackDamage, (MixData.PlantType)thePlantType);
			zombie.SetJalaed();
		}

		if (hit) GameAPP.PlaySound(Random.Range(0, 3));
	}
}
