using UnityEngine;

public class ZombieFootball : ArmorZombie
{
	protected override void FirstArmorBroken()
	{
		if (theFirstArmorHealth < theFirstArmorMaxHealth * 2 / 3 && theFirstArmorBroken < 1)
		{
			theFirstArmorBroken = 1;
			theFirstArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[20];
		}
		if (theFirstArmorHealth < theFirstArmorMaxHealth / 3 && theFirstArmorBroken < 2)
		{
			theFirstArmorBroken = 2;
			theFirstArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[21];
		}
	}

	protected override void FirstArmorFall()
	{
		foreach (Transform item in base.transform)
		{
			if (item.name == "LoseCone")
			{
				item.gameObject.SetActive(true);
				if (item.TryGetComponent<ParticleSystemRenderer>(out var renderer))
				{
					renderer.sortingLayerName = $"zombie{board?.VisualRow(theZombieRow) ?? theZombieRow}";
					renderer.sortingOrder = TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var group)
						? group.sortingOrder + 1 : renderer.sortingOrder + baseLayer + 29;
				}
				AddBodyPartCollisionPlane(item.GetComponent<ParticleSystem>());
			}
		}
	}

	protected override void BodyTakeDamage(int theDamage)
	{
		theHealth -= theDamage;
		if (!isLoseHand && theHealth < theMaxHealth * 2f / 3f && theSecondArmor == null)
		{
			isLoseHand = true;
			GameAPP.PlaySound(7);
			for (int i = 0; i < base.transform.childCount; i++)
			{
				Transform child = base.transform.GetChild(i);
				if (child.CompareTag("ZombieHand"))
				{
					Object.Destroy(child.gameObject);
				}
				if (child.name == "LoseArm")
				{
					child.gameObject.SetActive(value: true);
					child.gameObject.GetComponent<ParticleSystemRenderer>().sortingLayerName = $"zombie{theZombieRow}";
					child.gameObject.GetComponent<ParticleSystemRenderer>().sortingOrder += baseLayer + 29;
					AddBodyPartCollisionPlane(child.GetComponent<ParticleSystem>());
					child.gameObject.AddComponent<ZombieHead>();
				}
			}
		}
		if (!(theHealth < theMaxHealth / 3f) || theStatus == 1)
		{
			return;
		}
		theStatus = (int)ZombieStatus.Dying;
		beforeDying = true;
		theButterCountDown = 0f;
		RemoveBuff((int)EffectType.Butter);
		GameAPP.PlaySound(7);
		for (int j = 0; j < base.transform.childCount; j++)
		{
			Transform child2 = base.transform.GetChild(j);
			if (child2.CompareTag("ZombieHead"))
			{
				Object.Destroy(child2.gameObject);
			}
			if (child2.name == "LoseHead")
			{
				child2.gameObject.SetActive(value: true);
				AddBodyPartCollisionPlane(child2.GetComponent<ParticleSystem>());
				child2.gameObject.GetComponent<ParticleSystemRenderer>().sortingLayerName = $"zombie{theZombieRow}";
				child2.gameObject.GetComponent<ParticleSystemRenderer>().sortingOrder += baseLayer + 29;
				child2.gameObject.AddComponent<ZombieHead>();
				Vector3 localScale = child2.transform.localScale;
				child2.transform.SetParent(board.transform);
				child2.transform.localScale = localScale;
			}
		}
		if (theSecondArmor != null)
			SecondArmorTakeDamage(theSecondArmorHealth);
	}
}
