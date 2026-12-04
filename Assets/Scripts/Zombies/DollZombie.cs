using UnityEngine;

public class DollZombie : ConeZombie
{
	protected override void FirstArmorFall()
	{
		SummonZombie();
		base.FirstArmorFall();
		Die(2);
	}

	protected override void FirstArmorBroken()
	{
		switch (theZombieType)
		{
		case 21:
			DiamondSpirte();
			break;
		case 22:
			GoldSpirte();
			break;
		case 23:
			SilverSpirte();
			break;
		}
	}

	private void DiamondSpirte()
	{
		if (theFirstArmorHealth < theFirstArmorMaxHealth * 2 / 3 && theFirstArmorBroken < 1)
		{
			theFirstArmorBroken = 1;
			theFirstArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[44];
		}
		if (theFirstArmorHealth < theFirstArmorMaxHealth / 3 && theFirstArmorBroken < 2)
		{
			theFirstArmorBroken = 2;
			theFirstArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[45];
		}
	}

	private void GoldSpirte()
	{
		if (theFirstArmorHealth < theFirstArmorMaxHealth * 2 / 3 && theFirstArmorBroken < 1)
		{
			theFirstArmorBroken = 1;
			theFirstArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[46];
		}
		if (theFirstArmorHealth < theFirstArmorMaxHealth / 3 && theFirstArmorBroken < 2)
		{
			theFirstArmorBroken = 2;
			theFirstArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[47];
		}
	}

	private void SilverSpirte()
	{
		if (theFirstArmorHealth < theFirstArmorMaxHealth * 2 / 3 && theFirstArmorBroken < 1)
		{
			theFirstArmorBroken = 1;
			theFirstArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[48];
		}
		if (theFirstArmorHealth < theFirstArmorMaxHealth / 3 && theFirstArmorBroken < 2)
		{
			theFirstArmorBroken = 2;
			theFirstArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[49];
		}
	}

	private void SummonZombie()
	{
		if (theStatus == (int)ZombieStatus.Dying || board == null || shadow == null || CreateZombie.Instance == null)
			return;

		int type = theZombieType switch
		{
			21 => 22,
			22 => 23,
			23 => 2,
			_ => theZombieType
		};
		Vector3 position = shadow.transform.position;
		var replacement = CreateZombie.Instance.SpawnCombatZombie(theZombieRow, type, position.x, isMindControlled);
		if (replacement != null)
			ParticleManager.Instance?.SetParticle(11, position + Vector3.up, theZombieRow);
	}
}
