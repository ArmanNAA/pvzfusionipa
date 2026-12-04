using Unity.VisualScripting;
using UnityEngine;

public class PolevaulterZombie : Zombie
{
	private float coachPush;

	public enum PolStatus
	{
		run = 0,
		jump = 1,
		walk = 2
	}

	public int polevaulterStatus;

	private Vector2 jumpPos2;

	private Vector2 range = new Vector2(0.7f, 2f);

	protected override void Awake()
	{
		base.Awake();
		if (polevaulterStatus == (int)PolStatus.run && theStatus == 0)
		{
			theStatus = (int)ZombieStatus.Pol_run;
		}
	}

	protected override void FixedUpdate()
	{
		base.FixedUpdate();
		OnFixedUpdate();
	}

	protected override void OnTriggerStay2D(Collider2D collision)
	{
		if (polevaulterStatus == (int)PolStatus.walk)
		{
			base.OnTriggerStay2D(collision);
		}
		else if (!isMindControlled && CanCheckForVault() &&
			collision.TryGetComponent<Plant>(out var plant) && plant.thePlantRow == theZombieRow)
		{
			PolUpdate();
		}
	}

	public virtual void JumpOver()
	{
		if (shadow != null)
		{
			shadow.SetActive(value: true);
		}
		polevaulterStatus = (int)PolStatus.walk;
		if (theStatus != 1)
		{
			theStatus = 0;
		}
	}

	public void PlayJumpSound1()
	{
		GameAPP.PlaySound(50);
	}

	public void PlayJumpSound2()
	{
		GameAPP.PlaySound(51);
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
					ChangeArmSpirte(child.gameObject);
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
		LoseHeadEvent();
	}

	protected virtual void LoseHeadEvent()
	{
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
				child2.AddComponent<ZombieHead>();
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
		if (polevaulterStatus != (int)PolStatus.jump && shadow != null && (theStatus == 0 || theStatus == (int)ZombieStatus.Pol_run))
		{
			GameObject gameObject = Object.Instantiate(Resources.Load<GameObject>("zombies/charred/Zombie_Charred"), Vector2.zero, Quaternion.identity, board.transform);
			Vector3 position = gameObject.transform.Find("Shadow").gameObject.transform.position;
			Vector3 vector = shadow.transform.position - position;
			gameObject.transform.position += vector;
			SetLayer(theZombieRow, gameObject);
		}
		Die(2);
	}

	protected virtual void JumpFail()
	{
		if (theStatus != (int)ZombieStatus.Pol_jump || polevaulterStatus != (int)PolStatus.jump || shadow == null || board == null)
		{
			return;
		}

		Vector3 landing = shadow.transform.position;
		foreach (var hit in Physics2D.OverlapBoxAll(landing, new Vector2(1f, 2f), 0f, plantLayer))
		{
			if (!hit.TryGetComponent<Plant>(out var plant) || plant.thePlantRow != theZombieRow ||
				!TypeMgr.IsTallNut(plant.thePlantType) || board.HasClimbingLadder(plant) || plant.shadow == null)
			{
				continue;
			}

			anim?.Play("walk2");
			shadow.SetActive(true);
			polevaulterStatus = (int)PolStatus.walk;
			theStatus = 0;
			landing.x = plant.shadow.transform.position.x + 0.5f;
			AdjustPosition(gameObject, landing);
			if (GameAPP.particlePrefab[23] != null)
			{
				Instantiate(GameAPP.particlePrefab[23], landing + new Vector3(0f, 1.75f), Quaternion.identity, board.transform);
			}
			GameAPP.PlaySound(64, 0.5f);
			break;
		}
	}

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null || !arm.TryGetComponent<SpriteRenderer>(out var sr)) return;
        Sprite sp = Resources.Load<Sprite>("zombies/zombie_polevaulter/Zombie_polevaulter_outerarm_upper2");
        if (sp != null) sr.sprite = sp;
    }

	public void AddCoachPush(float speed)
	{
		coachPush = Mathf.Min(coachPush, speed);
	}

	protected override void OnFixedUpdate()
	{
		if (GameAPP.theGameStatus != 0)
		{
			return;
		}

		if (theStatus == (int)ZombieStatus.Pol_jump && coachPush != 0f)
		{
			RealKnockBack(coachPush * Time.fixedDeltaTime);
		}
		coachPush = 0f;

		if (CanCheckForVault())
		{
			PolUpdate();
		}
	}

	private bool CanCheckForVault()
	{
		return GameAPP.theGameStatus == 0 && theStatus == (int)ZombieStatus.Pol_run && polevaulterStatus == (int)PolStatus.run &&
			!isChangingRow && !HasBuff(EffectType.Freeze);
	}

	protected virtual void PolUpdate()
	{
		if (shadow == null || board == null)
		{
			return;
		}

		Vector3 foot = shadow.transform.position;
		float direction = transform.right.x < 0f ? 1f : -1f;
		jumpPos2 = new Vector2(foot.x + direction * 0.7f, foot.y + 1f);
		foreach (var hit in Physics2D.OverlapBoxAll(jumpPos2, range, 0f, plantLayer))
		{
			if (!hit.TryGetComponent<Plant>(out var plant) || plant.thePlantRow != theZombieRow ||
				plant.isFly || TypeMgr.FlyingPlants(plant.thePlantType) || TypeMgr.IsCaltrop(plant.thePlantType) ||
				board.HasClimbingLadder(plant) || plant.shadow == null ||
				(board.isTowerDefense && board.GetBoxType(plant.thePlantColumn, plant.thePlantRow) != BoxType.Dirt))
			{
				continue;
			}

			if ((plant.shadow.transform.position.x - foot.x) * direction > 0f)
			{
				StartJump();
				return;
			}
		}
	}

	public void StartJump()
	{
		if (theStatus != (int)ZombieStatus.Pol_run || polevaulterStatus != (int)PolStatus.run)
		{
			return;
		}

		polevaulterStatus = (int)PolStatus.jump;
		theStatus = (int)ZombieStatus.Pol_jump;
		anim?.SetTrigger("jump");
		shadow?.SetActive(false);
	}
}
