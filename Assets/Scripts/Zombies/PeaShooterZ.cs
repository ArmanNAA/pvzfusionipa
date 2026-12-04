using UnityEngine;

public class PeaShooterZ : Zombie
{
	public float theZombieAttackInterval = 1.5f;

	protected new float theZombieAttackCountDown = 1.5f;

	[SerializeField]
	private bool hypnoPea;

	public override void Tick(float dt)
	{
		base.Tick(dt);
		ZombieShootUpdate(dt);
	}

	private void ZombieShootUpdate(float dt)
	{
		if (theStatus == (int)ZombieStatus.Dying || GameAPP.theGameStatus != 0 || beforeDying)
			return;

		theZombieAttackCountDown -= dt;
		if (theZombieAttackCountDown < 0f)
		{
			theZombieAttackCountDown = ShotInterval;
			anim?.Play("shoot", 1, 0f);
		}
	}

	protected virtual float ShotInterval => theZombieAttackInterval;
	protected virtual int ResolveShotType() => hypnoPea ? 153 : 0;
	protected virtual int ResolveShotDamage() => (int)(theAttackDamage * 0.4f);
	protected virtual void OnShooterHeadLost() { }

	public virtual GameObject AnimShoot()
	{
		if (theStatus == (int)ZombieStatus.Dying || beforeDying || isChangingRow || CreateBullet.Instance == null)
			return null;

		var muzzle = shoot != null ? shoot : transform.Find("Zombie_head/Shoot");
		if (muzzle == null)
		{
			var head = transform.Find("Zombie_head");
			if (head != null && head.childCount > 0) muzzle = head.GetChild(0);
		}
		if (muzzle == null)
			return null;

		Vector3 position = muzzle.position;
		if (isMindControlled) position.x += 0.4f;
		int movement = (int)(isMindControlled ? BulletMoveWay.MoveRight : BulletMoveWay.Left);
		int type = ResolveShotType();
		GameObject projectile = type == 153
			? Port41BulletHelper.SpawnBullet(position.x, position.y, theZombieRow, type, movement)
			: CreateBullet.Instance.SetBullet(position.x, position.y, theZombieRow, type, movement);
		if (projectile == null || !projectile.TryGetComponent<Bullet>(out var bullet))
			return null;

		bullet.theBulletDamage = ResolveShotDamage();
		bullet.isZombieBullet = !isMindControlled;
		GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
		return projectile;
	}

	protected override void BodyTakeDamage(int theDamage)
	{
		theHealth -= theDamage;
		if (!isLoseHand && theHealth < (float)(theMaxHealth * 2 / 3))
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
					child.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[0];
					child.transform.localScale = new Vector3(4f, 4f, 4f);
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
		if (!(theHealth < (float)(theMaxHealth / 3)) || theStatus == 1)
		{
			return;
		}
		theStatus = 1;
		OnShooterHeadLost();
		for (int j = 0; j < base.transform.childCount; j++)
		{
			Transform child2 = base.transform.GetChild(j);
			if (child2.CompareTag("ZombieHead"))
			{
				Object.Destroy(child2.gameObject);
			}
		}
	}

    protected override void Awake()
    {
        base.Awake();
        theAttackDamage = Random.Range(18, 22);
    }
}
