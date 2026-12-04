using UnityEngine;

public class DolphinriderZ : Zombie
{
	private Vector2 jumpPos2;

	private Vector2 range = new Vector2(0.7f, 2f);

	private bool willJumpFail;

	private Vector3 failPos;

	protected override void Start()
	{
		base.Start();
		if (GameAPP.theGameStatus == 0 || GameAPP.theGameStatus == 1)
		{
			GameAPP.PlaySound(78, 1f);
			theStatus = 8;
			anim.Play("ride");
			inWater = true;
			AdjustPosition();
			SetMaskLayer();
		}
	}

	public override void Die(int reason = 0)
	{
		if (anim != null)
		{
			AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);
			if (state.IsName("ride") || state.IsName("dolphinjump"))
				reason = 2;
		}
		base.Die(reason);
	}

	protected override void FixedUpdate()
	{
		base.FixedUpdate();
		if (GameAPP.theGameStatus != 0 || theStatus != (int)ZombieStatus.Dolphinrider_fast
			|| isMindControlled || HasBuff(EffectType.Freeze) || shadow == null || anim == null
			|| IsAwaitingVisibleEntrance)
			return;

		Vector2 feet = shadow.transform.position;
		jumpPos2 = feet + new Vector2(-0.4f, 1f);
		foreach (Collider2D hit in Physics2D.OverlapBoxAll(jumpPos2, range, 0f, plantLayer))
		{
			if (!hit.TryGetComponent<Plant>(out var plant) || plant.thePlantRow != theZombieRow
				|| plant.thePlantHealth <= 0 || TypeMgr.IsTangkelp(plant.thePlantType)
				|| plant.isFly || TypeMgr.FlyingPlants(plant.thePlantType))
				continue;

			willJumpFail = TypeMgr.IsTallNut(plant.thePlantType)
				|| FindTallNut(plant.thePlantColumn, theZombieRow);
			if (willJumpFail)
			{
				float plantX = plant.shadow != null ? plant.shadow.transform.position.x : plant.transform.position.x;
				failPos = new Vector3(plantX + 0.5f, feet.y, 1f);
			}

			theStatus = (int)ZombieStatus.Dolphinrider_jump;
			anim.SetTrigger("jump");
			GameAPP.PlaySound(79, 0.5f);
			break;
		}
	}

	protected override void OnTriggerStay2D(Collider2D collision)
	{
		if (theStatus == 0)
		{
			base.OnTriggerStay2D(collision);
		}
	}

	public virtual void JumpOver()
	{
		if (theStatus != 1)
		{
			theStatus = 0;
		}
	}

	private void CreateWaterSplash()
	{
		if (shadow == null)
			return;

		Vector2 feet = shadow.transform.position;
		int visualRow = board?.VisualRow(theZombieRow) ?? theZombieRow;
		var splashPrefab = Resources.Load<GameObject>("particle/anim/water/WaterSplashPrefab");
		if (splashPrefab != null && board != null)
		{
			var splash = Instantiate(splashPrefab, feet - Vector2.up * 0.4f, Quaternion.identity, board.transform);
			splash.transform.localScale = new Vector3(0.4f, 0.4f, 1f);
			foreach (var renderer in splash.GetComponentsInChildren<SpriteRenderer>())
				renderer.sortingLayerName = $"particle{visualRow}";
		}

		ParticleManager.Instance?.SetParticle(32, feet, visualRow);
		GameAPP.PlaySound(75, 0.5f);
	}

	protected override void BodyTakeDamage(int theDamage)
	{
		theHealth -= theDamage;
		if (!isLoseHand && theStatus == (int)ZombieStatus.Default && theHealth < theMaxHealth * 2f / 3f)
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

	public override void Charred()
	{
		if (GameAPP.difficulty == 4 && theHealth + (float)theFirstArmorHealth > 1800f)
		{
			TakeDamage(10, 1800);
			return;
		}
		if (GameAPP.difficulty == 5 && theHealth + (float)theFirstArmorHealth > 900f)
		{
			TakeDamage(10, 1800);
			return;
		}
		if (theStatus != 9 && shadow != null && theStatus == 0)
		{
			GameObject gameObject = Object.Instantiate(Resources.Load<GameObject>("zombies/charred/Zombie_Charred"), Vector2.zero, Quaternion.identity, board.transform);
			Vector3 position = gameObject.transform.Find("Shadow").gameObject.transform.position;
			Vector3 vector = shadow.transform.position - position;
			gameObject.transform.position += vector;
			SetLayer(theZombieRow, gameObject);
		}
		Die(2);
	}

	private void JumpFail()
	{
		if (!willJumpFail)
		{
			return;
		}
		willJumpFail = false;
		GameAPP.PlaySound(64);
		if (theStatus != 1)
		{
			anim.Play("swim", 0, 0f);
			if (shadow != null)
			{
				theStatus = 0;
				AdjustPosition(base.gameObject, failPos);
				Object.Instantiate(GameAPP.particlePrefab[23], new Vector3(shadow.transform.position.x, shadow.transform.position.y + 1.75f), Quaternion.identity, board.transform);
			}
		}
	}

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (theStatus == (int)ZombieStatus.Dolphinrider_fast || theStatus == (int)ZombieStatus.Dolphinrider_jump
            || arm == null || !arm.TryGetComponent<SpriteRenderer>(out var sr))
            return;
        Sprite sp = Resources.Load<Sprite>("zombies/zombie_dolphinrider/Zombie_dolphinrider_outerarm_upper2");
        if (sp != null) sr.sprite = sp;
    }

    private bool FindTallNut(int theColumn, int theRow)
    {
        if (board?.plantArray == null)
            return false;

        foreach (var candidate in board.plantArray)
        {
            if (candidate != null && candidate.TryGetComponent<Plant>(out var plant)
                && plant.thePlantHealth > 0 && plant.thePlantColumn == theColumn && plant.thePlantRow == theRow
                && TypeMgr.IsTallNut(plant.thePlantType))
                return true;
        }
        return false;
    }
}
