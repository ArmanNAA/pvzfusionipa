using UnityEngine;

public class DoorZombie : ArmorZombie
{
    private GameObject hand1;
    private GameObject hand2;
    private GameObject hand3;

	protected override void Awake()
	{
		base.Awake();
		GetHand();
	}

	protected override void SecondArmorBroken()
	{
		if (theSecondArmorHealth < theSecondArmorMaxHealth * 2 / 3 && theSecondArmorBroken < 1)
		{
			theSecondArmorBroken = 1;
			theSecondArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[18];
		}
		if (theSecondArmorHealth < theSecondArmorMaxHealth / 3 && theSecondArmorBroken < 2)
		{
			theSecondArmorBroken = 2;
			theSecondArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[19];
		}
	}

	protected override void SecondArmorFall()
	{
		DropArmorParticle("LoseDoor");
		if (theSecondArmor != null)
		{
			Destroy(theSecondArmor);
			theSecondArmor = null;
			DestoryHand();
		}
		anim?.SetTrigger("loseDoor");
		anim?.SetBool("isLoseDoor", true);
	}

	protected void DropArmorParticle(string particleName, bool collideWithGround = false)
	{
		Transform part = transform.Find(particleName);
		if (part == null)
			return;

		part.gameObject.SetActive(true);
		if (part.TryGetComponent<ParticleSystemRenderer>(out var renderer))
		{
			renderer.sortingLayerName = $"zombie{board?.VisualRow(theZombieRow) ?? theZombieRow}";
			renderer.sortingOrder = TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var group)
				? group.sortingOrder + 1 : renderer.sortingOrder + baseLayer + 29;
		}
		if (collideWithGround)
			AddBodyPartCollisionPlane(part.GetComponent<ParticleSystem>());
	}

	protected bool FacesRight => transform.right.x < 0f;

	protected void FireDoorProjectile(Vector3 origin, int bulletType, int damage)
	{
		if (GameAPP.bulletPrefab[bulletType] == null)
			return;

		GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, theZombieRow, bulletType, 0, damage);
		if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet))
			return;

		// The legacy Bullet moves in local X based on allegiance. Orient its local
		// axis so flight also follows the shooter's actual facing.
		bullet.isZombieBullet = !isMindControlled;
		if (FacesRight == bullet.isZombieBullet)
			shot.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
		GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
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

	protected virtual void GetHand()
	{
		hand1 = transform.Find("Zombie_outerarm_screendoor")?.gameObject;
		hand2 = transform.Find("Zombie_innerarm_screendoor_hand")?.gameObject;
		hand3 = transform.Find("Zombie_innerarm_screendoor")?.gameObject;
	}

	private void DestoryHand()
	{
		Destroy(hand1);
		Destroy(hand2);
		Destroy(hand3);
	}

	protected override void ChangeArmSpirte(GameObject arm)
	{
		if (arm != null && arm.TryGetComponent<SpriteRenderer>(out var renderer))
			renderer.sprite = GameAPP.spritePrefab[0];
	}
}
