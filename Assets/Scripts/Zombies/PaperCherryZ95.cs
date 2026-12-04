using Unity.VisualScripting;
using UnityEngine;

public class PaperCherryZ95 : PaperZombie
{
	public float theZombieAttackInterval = 0.75f;

	[SerializeField]
	private float theZombieAttackCountDown;

	protected override void Start()
	{
		base.Start();
		theStatus = 4;
		theAttackDamage = 400;
	}

	protected override void BodyTakeDamage(int theDamage)
	{
		if (theStatus != (int)ZombieStatus.Paper_angry) return;

		theHealth -= theDamage;
		if (!isLoseHand && theHealth < (float)(theMaxHealth * 2 / 3) && losePaper)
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
					child.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[38];
				}
				if (child.name == "LoseArm")
				{
					child.gameObject.SetActive(value: true);
					child.gameObject.GetComponent<ParticleSystemRenderer>().sortingLayerName = $"zombie{theZombieRow}";
					child.gameObject.GetComponent<ParticleSystemRenderer>().sortingOrder += baseLayer + 29;
					child.gameObject.GetComponent<ParticleSystem>().collision.AddPlane(board.transform.GetChild(2 + theZombieRow));
					child.AddComponent<ZombieHead>();
				}
			}
		}
		if (!(theHealth < (float)(theMaxHealth / 3)) || theStatus == 1)
		{
			return;
		}
		theStatus = 1;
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
				child2.gameObject.GetComponent<ParticleSystem>().collision.AddPlane(board.transform.GetChild(2 + theZombieRow));
				child2.GetChild(0).gameObject.GetComponent<ParticleSystem>().collision.AddPlane(board.transform.GetChild(2 + theZombieRow));
				child2.GetChild(0).gameObject.GetComponent<ParticleSystemRenderer>().sortingLayerName = $"zombie{theZombieRow}";
				child2.GetChild(0).gameObject.GetComponent<ParticleSystemRenderer>().sortingOrder += baseLayer + 29;
				child2.AddComponent<ZombieHead>();
				Vector3 localScale = child2.transform.localScale;
				child2.transform.SetParent(board.transform);
				child2.transform.localScale = localScale;
			}
		}
		if (!losePaper)
		{
			SecondArmorFall();
		}
	}

	public override void TakeDamage(int theDamageType, int theDamage)
	{
		if (theStatus == 4)
		{
			if (GameAPP.difficulty > 4 && !isMindControlled && theDamage > 0)
			{
				theDamage /= 2;
			}
			if (GameAPP.difficulty == 1 && !isMindControlled)
			{
				theDamage += 10;
			}
			flashTime = 0.3f;
			if (theSecondArmor != null)
			{
				SecondArmorTakeDamage(theDamage);
			}
		}
		else if (theStatus == 5)
		{
			base.TakeDamage(theDamageType, 0);
		}
		else
		{
			base.TakeDamage(theDamageType, theDamage);
		}
	}

	public override void Charred()
	{
		if (theStatus != 6)
		{
			TakeDamage(10, 1800);
		}
		else
		{
			base.Charred();
		}
	}

	protected override void SecondArmorBroken()
	{
		if (theSecondArmorHealth < theSecondArmorMaxHealth * 2 / 3 && theSecondArmorBroken < 1)
		{
			theSecondArmorBroken = 1;
			theSecondArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[10];
		}
		if (theSecondArmorHealth < theSecondArmorMaxHealth / 3 && theSecondArmorBroken < 2)
		{
			theSecondArmorBroken = 2;
			theSecondArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[11];
		}
	}

	public override void Tick(float dt)
	{
		base.Tick(dt);
		if (theStatus == 6)
		{
			ZombieShootUpdate(dt);
		}
	}

	private void ZombieShootUpdate(float dt)
	{
		if (GameAPP.theGameStatus == 0 && !beforeDying)
		{
			theZombieAttackCountDown -= dt;
			if (theZombieAttackCountDown < 0f)
			{
				theZombieAttackCountDown = theZombieAttackInterval;
				anim?.Play("shoot", 1, 0f);
			}
		}
	}

	public virtual GameObject AnimShoot()
	{
		if (theStatus == (int)ZombieStatus.Dying || beforeDying || isChangingRow || CreateBullet.Instance == null)
			return null;

		var head = transform.Find("Zombie_head");
		if (head == null || head.childCount == 0)
			return null;

		Vector3 position = head.GetChild(0).position;
		int movement = (int)(isMindControlled ? BulletMoveWay.MoveRight : BulletMoveWay.Left);
		GameObject projectile = CreateBullet.Instance.SetBullet(position.x, position.y - 0.1f, theZombieRow, 3, movement);
		if (projectile == null || !projectile.TryGetComponent<Bullet>(out var bullet))
			return null;

		bullet.theBulletDamage = 300;
		bullet.isZombieBullet = !isMindControlled;
		GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
		return projectile;
	}

    public override void AddPoisonLevel()
    {
        if (Lawnf.TravelDebuff(TravelDebuff.二爷免疫状态异常)) return;
        base.AddPoisonLevel();
    }

    public override void Buttered(float time = 4f, bool sprite = false)
    {
        if (Lawnf.TravelDebuff(TravelDebuff.二爷免疫状态异常)) return;
        base.Buttered(time, sprite);
    }

    public override bool CanAttack(IDamageable target)
    {
        if (Lawnf.TravelDebuff(TravelDebuff.二爷无视植物) && target is Plant) return false;
        return base.CanAttack(target);
    }

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null || !arm.TryGetComponent<SpriteRenderer>(out var sr)) return;
        if (GameAPP.spritePrefab != null && GameAPP.spritePrefab[38] != null)
            sr.sprite = GameAPP.spritePrefab[38];
    }

    public override void SetCold(float time)
    {
        if (Lawnf.TravelDebuff(TravelDebuff.二爷免疫状态异常)) return;
        base.SetCold(time);
    }

    public override void SetFreeze(float time)
    {
        if (Lawnf.TravelDebuff(TravelDebuff.二爷免疫状态异常)) return;
        base.SetFreeze(time);
    }

    public override void SetJalaed()
    {
        if (Lawnf.TravelDebuff(TravelDebuff.二爷免疫状态异常)) return;
        base.SetJalaed();
    }

    public override void SetPoison(float time = 10f)
    {
        if (Lawnf.TravelDebuff(TravelDebuff.二爷免疫状态异常)) return;
        base.SetPoison(time);
    }
}
