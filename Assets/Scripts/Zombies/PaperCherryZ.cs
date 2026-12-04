using Unity.VisualScripting;
using UnityEngine;

public class PaperCherryZ : ArmorZombie
{
	private bool losePaper;

	public float theZombieAttackInterval = 0.75f;

	[SerializeField]
	private float theZombieAttackCountDown;

	[SerializeField]
	private bool isAngry;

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

	protected override void SecondArmorFall()
	{
		foreach (Transform item in base.transform)
		{
			if (item.name == "LosePaper")
			{
				item.gameObject.SetActive(value: true);
				item.gameObject.GetComponent<ParticleSystemRenderer>().sortingLayerName = $"zombie{theZombieRow}";
				item.gameObject.GetComponent<ParticleSystemRenderer>().sortingOrder += baseLayer + 29;
			}
		}
		GameAPP.PlaySound(44);
		anim.SetTrigger("losePaper");
		losePaper = true;
	}

	protected override void BodyTakeDamage(int theDamage)
	{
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
					child.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[5];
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
		}
		if (!losePaper)
		{
			SecondArmorFall();
		}
	}

    public void AngrySound()
    {
        GameAPP.PlaySound(Random.Range(45, 47), 0.5f, 1f);
        isAngry = true;
        if (theStatus != 1)
        {
            theStatus = 6;
            theSpeed = Mathf.Max(theSpeed, 1.5f);
        }
        if (anim != null) anim.speed = Mathf.Max(anim.speed, 1.5f);
    }

	private void Angry()
	{
		isAngry = true;
		if (theStatus != (int)ZombieStatus.Dying) ChangeStatus((int)ZombieStatus.Paper_angry);
	}

	public override void Tick(float dt)
	{
		base.Tick(dt);
		if (theStatus == (int)ZombieStatus.Paper_angry)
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
		GameObject projectile = CreateBullet.Instance.SetBullet(position.x + 0.1f, position.y - 0.1f, theZombieRow, 3, movement);
		if (projectile == null || !projectile.TryGetComponent<Bullet>(out var bullet))
			return null;

		bullet.theBulletDamage = 300;
		bullet.isZombieBullet = !isMindControlled;
		GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
		return projectile;
	}

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null || !arm.TryGetComponent<SpriteRenderer>(out var sr)) return;
        if (GameAPP.spritePrefab != null && GameAPP.spritePrefab[5] != null)
            sr.sprite = GameAPP.spritePrefab[5];
    }
}
