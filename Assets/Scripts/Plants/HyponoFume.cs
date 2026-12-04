using UnityEngine;

public class HyponoFume : FumeShroom
{
	protected override void AttackZombie()
	{
		if (board == null)
			return;

		float origin = shadow != null ? shadow.transform.position.x : transform.position.x;
		bool hit = false;
		foreach (Zombie target in Lawnf.GetAllZombies(board))
		{
			if (target == null || target.theZombieRow != thePlantRow || !SearchUniqueZombie(target))
				continue;

			float targetX = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
			if (targetX < origin || targetX > origin + 7f)
				continue;

			TrySetMindControl(target);
			hit = true;
		}
		if (hit)
			GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
	}

	protected override GameObject FireShot()
	{
		Shoot1();
		return null;
	}

	private void TrySetMindControl(Zombie zombie)
	{
		float maxHealth = zombie.theFirstArmorMaxHealth + zombie.theMaxHealth;
		float healthRatio = (zombie.theFirstArmorHealth + zombie.theHealth) / maxHealth;
		float resistance = healthRatio > 0.5f ? 1f : healthRatio * 2f;
		int controlLevels = 0;
		foreach (bool controlled in zombie.controlledLevel)
		{
			if (controlled)
				controlLevels++;
		}
		float reduction = controlLevels * 0.05f;
		resistance = Mathf.Sqrt(resistance - reduction);
		float minimum = 0.75f - reduction;
		if (resistance < minimum)
			resistance = minimum;

		if (Random.value >= resistance)
			zombie.SetMindControl();
		else
			zombie.TakeSourcedDamage(DamageType.NormalAll, attackDamage, (MixData.PlantType)thePlantType);
	}

    protected override Bullet Shoot1()
    {
        if (board == null) return null;
        Vector3 pos = transform.Find("Shoot")?.position ?? transform.position;
        if (GameAPP.particlePrefab[21] != null)
        {
            GameObject fx = Object.Instantiate(GameAPP.particlePrefab[21], pos, Quaternion.Euler(0f, 90f, 0f), board.transform);
            if (fx.TryGetComponent<ParticleSystem>(out var ps) && ps.TryGetComponent<Renderer>(out var pr)) pr.sortingLayerName = $"particle{thePlantRow}";
        }
        GameAPP.PlaySound(58, 0.5f, 1f);
        AttackZombie();
        return null;
    }
}
