using UnityEngine;

public class SniperPea : Shooter
{
	private int attackCount;

	private GameObject ac;

	private SpriteRenderer r;

	protected override void Awake()
	{
		base.Awake();
		if (transform.childCount == 0) return;
		ac = transform.GetChild(0).gameObject;
		r = ac.GetComponent<SpriteRenderer>();
	}

	protected override void Update()
	{
		base.Update();
		AcPositionUpdate();
	}

	protected override void FixedUpdate()
	{
		base.FixedUpdate();
		if (targetZombie == null)
		{
			SearchZombie();
		}
	}

	protected override void PlantShootUpdate()
	{
		thePlantAttackCountDown -= Time.deltaTime;
		if (thePlantAttackCountDown < 0f)
		{
			thePlantAttackCountDown = thePlantAttackInterval;
			thePlantAttackCountDown += Random.Range(-0.1f, 0.1f);
			if (targetZombie != null)
			{
				anim.SetTrigger("shoot");
			}
		}
	}

	private void AcPositionUpdate()
	{
		if (ac == null) return;
		if (SearchUniqueZombie(targetZombie) && BulletHitFilter.TryGetAimPoint(targetZombie, out var point))
		{
			ac.SetActive(value: true);
			if (r != null) r.sortingLayerName = $"bullet{targetZombie.theZombieRow}";
			ac.transform.position = point;
		}
		else
		{
			ac.SetActive(value: false);
		}
	}

	protected override GameObject FireShot() => Shoot1()?.gameObject;

	protected override GameObject SearchZombie()
	{
		zombieList.Clear();
		targetZombie = null;
		if (board == null || board.zombieArray == null) return null;
		float originX = shadow != null ? shadow.transform.position.x : transform.position.x;
		foreach (GameObject item in board.zombieArray)
		{
			if (item != null && item.TryGetComponent<Zombie>(out var component) && SearchUniqueZombie(component))
			{
				float targetX = component.shadow != null ? component.shadow.transform.position.x : component.transform.position.x;
				if (targetX < 9.2f && targetX > originX)
				{
					zombieList.Add(component);
				}
			}
		}
		if (zombieList.Count > 1)
		{
			zombieList.Sort((Zombie a, Zombie b) => b.theHealth.CompareTo(a.theHealth));
			targetZombie = zombieList[0];
			return zombieList[0].gameObject;
		}
		if (zombieList.Count == 1)
		{
			targetZombie = zombieList[0];
			return zombieList[0].gameObject;
		}
		return null;
	}

	protected override bool SearchUniqueZombie(Zombie zombie)
	{
		if (zombie == null)
		{
			return false;
		}
		if (zombie.isMindControlled)
		{
			return false;
		}
		int theStatus = zombie.theStatus;
		if (theStatus == 1 || theStatus == 7)
		{
			return false;
		}
		return true;
	}

    protected virtual void AttackZombie(Zombie zombie, int damage, DamageType theDamageType = DamageType.Shieldless)
    {
        if (zombie == null || zombie.theStatus == 1) return;
        zombie.ApplyDamage(theDamageType, Mathf.Max(1, damage), (MixData.PlantType)thePlantType);
        ShowImpact(zombie);
    }

    private void ShowImpact(Zombie zombie)
    {
        if (board == null || GameAPP.particlePrefab[0] == null || zombie == null) return;
        Vector3 position = BulletHitFilter.TryGetAimPoint(zombie, out var point)
            ? (Vector3)point
            : (zombie.shadow != null ? zombie.shadow.transform.position : zombie.transform.position);
        Object.Instantiate(GameAPP.particlePrefab[0], position, Quaternion.identity, board.transform);
    }

    protected override Bullet Shoot1()
    {
        GameAPP.PlaySound(40, 0.2f);
        if (targetZombie == null || !SearchUniqueZombie(targetZombie))
            SearchZombie();
        if (targetZombie == null) return null;
        attackCount++;
        int shotsPerHeadshot = Lawnf.TravelUltimate(51) ? 3 : 6;
        bool headshot = attackCount % shotsPerHeadshot == 0;
        AttackZombie(targetZombie, headshot ? 1000000 : attackDamage,
            headshot ? DamageType.MaxDamage : DamageType.Shieldless);
        if (targetZombie == null || targetZombie.theStatus == 1 || targetZombie.beforeDying) targetZombie = null;
        if (headshot && Lawnf.TravelUltimate(50)) anim.SetTrigger("shoot");
        return null;
    }
}
