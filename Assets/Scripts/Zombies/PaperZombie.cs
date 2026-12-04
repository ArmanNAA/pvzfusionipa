using UnityEngine;

public class PaperZombie : ArmorZombie
{
	protected bool losePaper;

	protected override void Start()
	{
		base.Start();
		theStatus = 4;
	}

	protected override void SecondArmorBroken()
	{
		if (theSecondArmorHealth < theSecondArmorMaxHealth * 2 / 3 && theSecondArmorBroken < 1)
		{
			theSecondArmorBroken = 1;
			theSecondArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[6];
		}
		if (theSecondArmorHealth < theSecondArmorMaxHealth / 3 && theSecondArmorBroken < 2)
		{
			theSecondArmorBroken = 2;
			theSecondArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[7];
		}
	}

	protected override void SecondArmorFall()
	{
		foreach (Transform item in base.transform)
		{
			if (item.name == "LosePaper")
			{
				item.gameObject.SetActive(value: true);
				if (item.TryGetComponent<ParticleSystemRenderer>(out var renderer))
				{
					renderer.sortingLayerName = $"zombie{board?.VisualRow(theZombieRow) ?? theZombieRow}";
					renderer.sortingOrder = TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var group)
						? group.sortingOrder + 1 : renderer.sortingOrder + baseLayer + 29;
				}
			}
		}
		losePaper = true;
		GameAPP.PlaySound(44, 0.5f);
		anim?.SetTrigger("losePaper");
		if (theStatus != (int)ZombieStatus.Dying)
			theStatus = (int)ZombieStatus.Paper_losePaper;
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
				if (child.CompareTag("ZombieArmUpper"))
				{
					ChangeArmSpirte(child.gameObject);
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
				child2.gameObject.GetComponent<ParticleSystemRenderer>().sortingLayerName = $"zombie{theZombieRow}";
				child2.gameObject.GetComponent<ParticleSystemRenderer>().sortingOrder += baseLayer + 29;
				AddBodyPartCollisionPlane(child2.GetComponent<ParticleSystem>());
				foreach (Transform fragment in child2)
				{
					AddBodyPartCollisionPlane(fragment.GetComponent<ParticleSystem>());
					if (fragment.TryGetComponent<ParticleSystemRenderer>(out var renderer))
					{
						renderer.sortingLayerName = $"zombie{board?.VisualRow(theZombieRow) ?? theZombieRow}";
						renderer.sortingOrder += baseLayer + 29;
					}
				}
				child2.gameObject.AddComponent<ZombieHead>();
				Vector3 localScale = child2.transform.localScale;
				child2.transform.SetParent(board.transform);
				child2.transform.localScale = localScale;
			}
		}
		if (theSecondArmor != null)
		{
			SecondArmorTakeDamage(theSecondArmorHealth);
		}
	}

    public void AngrySound()
    {
        GameAPP.PlaySound(Random.Range(45, 47));
        ChangeStatus();
    }

    public virtual void Angry()
    {
        ChangeStatus();
    }

	private void ChangeStatus()
	{
		if (theStatus != 1)
		{
			theStatus = 6;
		}
	}

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null || !arm.TryGetComponent<SpriteRenderer>(out var sr)) return;
        if (GameAPP.spritePrefab != null && GameAPP.spritePrefab[5] != null)
            sr.sprite = GameAPP.spritePrefab[5];
    }
}
