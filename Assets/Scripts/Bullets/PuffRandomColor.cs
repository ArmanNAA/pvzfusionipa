using UnityEngine;

public class PuffRandomColor : Bullet
{
	protected override void Start()
	{
		base.Start();
		puffColor = Random.Range(0, 7);
		sprite = GameAPP.spritePrefab?[50 + puffColor];
		if (sprite == null) return;

		if (TryGetComponent<SpriteRenderer>(out var renderer))
			renderer.sprite = sprite;
		if (transform.childCount > 0 && transform.GetChild(0).TryGetComponent<ParticleSystem>(out var trail))
			trail.textureSheetAnimation.SetSprite(0, sprite);
	}

	public override void HitLand()
	{
		if (IsDestructionRequested) return;
		CreateParticle.SetParticle(ParticleType.PuffSplat, transform.position, theBulletRow);
		GameAPP.PlaySound(Random.Range(0, 3));
		Die();
	}

	protected override void HitZombie(GameObject zombie)
	{
		Zombie component = zombie.GetComponent<Zombie>();
		component.controlledLevel[puffColor] = true;
		int num = 0;
		bool[] controlledLevel = component.controlledLevel;
		for (int i = 0; i < controlledLevel.Length; i++)
		{
			if (controlledLevel[i])
			{
				num++;
			}
		}
		if (num > 6)
		{
			component.SetMindControl(mustControl: true);
		}
		else
		{
			component.TakeDamage(0, theBulletDamage);
			PlaySound(component);
		}
		GameObject splat = CreateParticle.SetParticle(ParticleType.PuffSplat, transform.position, theBulletRow);
		if (splat != null && sprite != null && splat.TryGetComponent<ParticleSystem>(out var particles))
			particles.textureSheetAnimation.SetSprite(0, sprite);
		Die();
	}

	private void AttackZombie()
	{
		Collider2D[] array = Physics2D.OverlapBoxAll(base.transform.position, new Vector2(3f, 3f), 0f);
		foreach (Collider2D collider2D in array)
		{
			if (collider2D != null && collider2D.TryGetComponent<Zombie>(out var component) && Mathf.Abs(component.theZombieRow - theBulletRow) <= 1 && (!component.gameObject.TryGetComponent<PolevaulterZombie>(out var component2) || component2.polevaulterStatus != 1) && !component.isMindControlled)
			{
				TrySetMindControl(component);
			}
		}
	}

	private void TrySetMindControl(Zombie zombie)
	{
		float num = zombie.theFirstArmorMaxHealth + zombie.theMaxHealth;
		float num2 = ((float)zombie.theFirstArmorHealth + zombie.theHealth) / num;
		num2 = ((!((double)num2 > 0.5)) ? (num2 / 0.5f) : 1f);
		int num3 = 0;
		bool[] controlledLevel = zombie.controlledLevel;
		for (int i = 0; i < controlledLevel.Length; i++)
		{
			if (controlledLevel[i])
			{
				num3++;
			}
		}
		num2 -= (float)num3 * 0.05f;
		num2 = Mathf.Sqrt(num2);
		float num4 = 0.75f;
		num4 -= (float)num3 * 0.05f;
		if (num2 < num4)
		{
			num2 = num4;
		}
		if (Random.value >= num2)
		{
			zombie.SetMindControl();
		}
		else
		{
			zombie.TakeDamage(1, 20);
		}
	}
}
