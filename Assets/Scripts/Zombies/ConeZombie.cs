using UnityEngine;

public class ConeZombie : ArmorZombie
{
	protected override void FirstArmorBroken()
	{
		if (theFirstArmor == null || !theFirstArmor.TryGetComponent<SpriteRenderer>(out var renderer))
			return;

		if (theFirstArmorHealth < theFirstArmorMaxHealth * 2 / 3 && theFirstArmorBroken < 1)
		{
			theFirstArmorBroken = 1;
			renderer.sprite = GameAPP.spritePrefab[1];
		}
		if (theFirstArmorHealth < theFirstArmorMaxHealth / 3 && theFirstArmorBroken < 2)
		{
			theFirstArmorBroken = 2;
			renderer.sprite = GameAPP.spritePrefab[2];
		}
	}

	protected override void FirstArmorFall()
	{
		PlayArmorDebris("LoseCone");
	}
}
