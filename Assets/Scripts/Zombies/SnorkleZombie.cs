using UnityEngine;

public class SnorkleZombie : Zombie
{
	protected override void Awake()
	{
		base.Awake();
		theStatus = 7;
	}

	protected override void Start()
	{
		base.Start();
		if (GameAPP.theGameStatus == 0 || GameAPP.theGameStatus == 1)
		{
			anim.Play("swim");
			inWater = true;
			AdjustPosition();
			SetMaskLayer();
		}
	}

	protected override void BodyTakeDamage(int theDamage)
	{
		theHealth -= theDamage;
		if (!isLoseHand && theHealth < theMaxHealth * 2f / 3f)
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
			}
		}
		if (!(theHealth < theMaxHealth / 3f))
		{
			return;
		}
		if (theStatus != (int)ZombieStatus.Dying)
		{
			beforeDying = true;
			if (theStatus == (int)ZombieStatus.Snokle_inWater)
				Die(2);
			else
				theStatus = (int)ZombieStatus.Dying;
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
		}
	}

	public override void Die(int reason = 0)
	{
		base.Die(theStatus == (int)ZombieStatus.Snokle_inWater ? 2 : reason);
	}

	private void OutOfWater()
	{
		if (theStatus != 1)
		{
			theStatus = 0;
		}
	}

	private void GoInToWater()
	{
		if (theStatus != 1)
		{
			theStatus = 7;
		}
	}

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null || !arm.TryGetComponent<SpriteRenderer>(out var sr)) return;
        Sprite sp = Resources.Load<Sprite>("zombies/zombie_snorkle/Zombie_snorkle_outerarm_upper2");
        if (sp != null) sr.sprite = sp;
    }
}
