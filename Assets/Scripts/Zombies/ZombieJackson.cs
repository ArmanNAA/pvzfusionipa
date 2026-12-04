using UnityEngine;

public class ZombieJackson : Zombie
{
	private float moonWalkTime;

	private GameObject[] dancer = new GameObject[4];

	private bool isMoonWalkFinish;

	private bool isAbledToAttack;

	public override void Tick(float dt)
	{
		base.Tick(dt);
		if (GameAPP.theGameStatus != 0 || theStatus == 1 || isMoonWalkFinish)
		{
			return;
		}

		moonWalkTime += dt;
		if (moonWalkTime > 3f)
		{
			FinishMoonWalk();
		}
	}

	protected override void FixedUpdate()
	{
		base.FixedUpdate();
		if (board != null && (dancer[1] == null || dancer[2] == null ||
			(theZombieRow > 0 && dancer[0] == null) || (theZombieRow < board.roadNum - 1 && dancer[3] == null)))
		{
			anim?.SetBool("loseDancer", true);
		}
	}

	protected override void OnTriggerStay2D(Collider2D collision)
	{
		if (theStatus == 1 || isAbledToAttack)
		{
			base.OnTriggerStay2D(collision);
			return;
		}
		if (isMoonWalkFinish || GameAPP.theGameStatus != 0 || IgnoreMoonWalkContact() || board == null)
		{
			return;
		}

		if (collision.TryGetComponent<Zombie>(out var zombie) && zombie.theZombieRow == theZombieRow &&
			zombie.isMindControlled != isMindControlled)
		{
			FinishMoonWalk();
		}
		else if (!isMindControlled && collision.TryGetComponent<Plant>(out var plant) &&
			plant.thePlantRow == theZombieRow && plant.thePlantHealth > 0 &&
			!TypeMgr.IsCaltrop(plant.thePlantType) && !board.HasClimbingLadder(plant) &&
			(!board.isTowerDefense || board.GetBoxType(plant.thePlantColumn, plant.thePlantRow) == BoxType.Dirt))
		{
			FinishMoonWalk();
		}
		else if (!isMindControlled && board.isIZ && collision.TryGetComponent<IZEBrains>(out var brains) &&
			brains.theRow == theZombieRow)
		{
			FinishMoonWalk();
		}
	}

	private void PointOver()
	{
		isAbledToAttack = true;
	}

	private void FinishMoonWalk()
	{
		if (isMoonWalkFinish)
		{
			return;
		}

		anim?.SetTrigger("summon");
		isMoonWalkFinish = true;
	}

	private bool IgnoreMoonWalkContact()
	{
		return !isMoonWalkFinish && Lawnf.TravelDebuff(TravelDebuff.白舞王无视植物);
	}

	private void AnimSummon()
	{
		if (board == null || shadow == null || CreateZombie.Instance == null)
		{
			return;
		}

		float x = shadow.transform.position.x;
		if (Lawnf.EveBalaced() && x < 1.5f)
		{
			return;
		}
		GameAPP.PlaySound(69, 0.5f);
		if (theStatus != 0)
		{
			return;
		}

		anim?.SetBool("loseDancer", false);
		RecruitDancer(0, x, theZombieRow - 1);
		RecruitDancer(1, x + 1f, theZombieRow);
		RecruitDancer(2, x - 1.5f, theZombieRow);
		RecruitDancer(3, x, theZombieRow + 1);
	}

	protected virtual ZombieType GetZombieType() => ZombieType.DancePolZombie2;

	private void RecruitDancer(int slot, float x, int row)
	{
		if (dancer[slot] != null || row < 0 || row >= board.roadNum ||
			board.GetBoxType(Lawnf.GetColumnFromX(x), row) == BoxType.Water)
		{
			return;
		}

		dancer[slot] = SetZombie(x, row);
	}

	protected virtual GameObject SetZombie(float x, int row)
	{
		if (board.isTowerDefense)
		{
			row = theZombieRow;
			x = shadow.transform.position.x;
		}

		int dancerType = (int)GetZombieType();
		GameObject obj = CreateZombie.Instance.SpawnCombatZombie(row, dancerType, x, isMindControlled);
		if (obj != null && obj.TryGetComponent<Zombie>(out var recruit))
		{
			recruit.targetCorner = targetCorner;
			CreateParticle(recruit.Position, row);
			return recruit.gameObject;
		}
		return obj;
	}

	public override void SetMindControl(bool mustControl = false)
	{
		base.SetMindControl(mustControl);
		for (int i = 0; i < dancer.Length; i++)
		{
			dancer[i] = null;
		}
	}

	private void LookForward()
	{
		if (shadow != null)
		{
			if (isMindControlled)
			{
				Vector2 vector = shadow.transform.position;
				base.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
				AdjustPosition(base.gameObject, vector);
			}
			else
			{
				Vector2 vector2 = shadow.transform.position;
				base.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
				AdjustPosition(base.gameObject, vector2);
			}
		}
	}

	private void LookBack()
	{
		if (shadow != null)
		{
			if (isMindControlled)
			{
				Vector2 vector = shadow.transform.position;
				base.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
				AdjustPosition(base.gameObject, vector);
			}
			else
			{
				Vector2 vector2 = shadow.transform.position;
				base.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
				AdjustPosition(base.gameObject, vector2);
			}
		}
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
					child.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[26];
				}
				if (child.name == "LoseArm")
				{
					child.gameObject.SetActive(value: true);
					child.gameObject.GetComponent<ParticleSystemRenderer>().sortingLayerName = $"zombie{theZombieRow}";
					child.gameObject.GetComponent<ParticleSystemRenderer>().sortingOrder += baseLayer + 29;
					child.gameObject.GetComponent<ParticleSystem>().collision.AddPlane(board.transform.GetChild(2 + theZombieRow));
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
				child2.gameObject.GetComponent<ParticleSystem>().collision.AddPlane(board.transform.GetChild(2 + theZombieRow));
				child2.gameObject.GetComponent<ParticleSystemRenderer>().sortingLayerName = $"zombie{theZombieRow}";
				child2.gameObject.GetComponent<ParticleSystemRenderer>().sortingOrder += baseLayer + 29;
				child2.gameObject.AddComponent<ZombieHead>();
				Vector3 localScale = child2.transform.localScale;
				child2.transform.SetParent(board.transform);
				child2.transform.localScale = localScale;
			}
		}
	}

	private void AdjustAttackPosition()
	{
		if (shadow != null)
		{
			if (isMindControlled)
			{
				Vector2 vector = shadow.transform.position;
				base.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
				AdjustPosition(base.gameObject, vector);
			}
			else
			{
				Vector2 vector2 = shadow.transform.position;
				base.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
				AdjustPosition(base.gameObject, vector2);
			}
		}
	}

	private void CreateParticle(Vector2 position, int row)
	{
		position += Vector2.up * 0.5f;
		if (ParticleManager.Instance != null)
		{
			ParticleManager.Instance.SetParticle(11, position, row);
		}
		else if (GameAPP.particlePrefab[11] != null)
		{
			Instantiate(GameAPP.particlePrefab[11], position, Quaternion.identity, board.transform);
		}
	}

	protected override void AttackUpdate()
	{
		if (IgnoreMoonWalkContact())
		{
			return;
		}

		base.AttackUpdate();
		if (isAttacking)
		{
			FinishMoonWalk();
		}
	}

    protected override void Awake()
    {
        base.Awake();
        transform.localRotation = Quaternion.identity;
        if (shadow != null)
            AdjustPosition(gameObject, transform.position);
    }

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null || !arm.TryGetComponent<SpriteRenderer>(out var sr)) return;
        if (GameAPP.spritePrefab != null && GameAPP.spritePrefab[5] != null)
            sr.sprite = GameAPP.spritePrefab[5];
    }
}
