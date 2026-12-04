using UnityEngine;

public class DriverZombie : Zombie
{
	protected float startSpeed = 0.8f;

	protected float currentSpeed = 0.8f;

	protected override void Start()
	{
		base.Start();
		if (GameAPP.theGameStatus == 0)
		{
			GameAPP.PlaySound(76);
			currentSpeed = startSpeed;
		}
	}

	public override void Tick(float dt)
	{
		base.Tick(dt);
		if (GameAPP.theGameStatus != 0 || theStatus == 1)
		{
			StopDriver();
		}
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if (GameAPP.theGameStatus != 0 || theStatus == 1 || isChangingRow || HasBuff(EffectType.Launch) || HasBuff(EffectType.Portal))
		{
			return;
		}
		if (shadow == null || Mouse.Instance == null || !TryGetComponent<Rigidbody2D>(out var body)
			|| body.bodyType == RigidbodyType2D.Static)
		{
			return;
		}
		Vector2 footOffset = (Vector2)shadow.transform.position - (Vector2)transform.position;
		Vector2 nextPos = body.position + body.velocity * Time.fixedDeltaTime;
		float landY = Mouse.Instance.GetLandY(nextPos.x + footOffset.x, theZombieRow);
		if (board != null && board.boardTag.isRoof)
		{
			landY += 0.3f;
		}
		body.MovePosition(new Vector2(nextPos.x, landY - footOffset.y));
	}

	protected override void OnAnimatorMove()
	{
		// Driver movement comes from the physics step.
	}

	public override void SetFreeze(float time)
	{
	}

	public override void SetCold(float time)
	{
	}

	protected virtual void DriverPositionUpdate()
	{
		PositionUpdate(Time.deltaTime);
	}

	private void CreateIceRoad()
	{
		if (board == null || transform.childCount <= 2 || theZombieRow < 0 ||
			board.iceRoadX == null || theZombieRow >= board.iceRoadX.Length ||
			board.iceRoadFadeTime == null || theZombieRow >= board.iceRoadFadeTime.Length)
		{
			return;
		}

		float wheelX = transform.GetChild(2).position.x;
		if (board.iceRoadX[theZombieRow] > wheelX)
		{
			board.iceRoadX[theZombieRow] = board.boardTag.isRoof ? Mathf.Max(1.5f, wheelX) : wheelX;
		}
		board.iceRoadFadeTime[theZombieRow] = 30f;
	}

	protected override void BodyTakeDamage(int theDamage)
	{
		theHealth -= theDamage;
		if (theHealth >= (float)theMaxHealth / 3f && theHealth < (float)theMaxHealth * 2f / 3f)
		{
			base.transform.GetChild(0).GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[29];
			base.transform.GetChild(1).GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[31];
		}
		if (theHealth < (float)theMaxHealth / 3f)
		{
			ShowHeavyDamage();
		}
		if (theHealth <= 0f)
		{
			DieAndExplode();
		}
	}

	public virtual void KillByCaltrop()
	{
		if (theStatus == 1)
		{
			return;
		}

		ShowHeavyDamage();
		anim?.SetTrigger("GoDie");
		if (TryGetComponent<Collider2D>(out var collider))
		{
			collider.enabled = false;
		}
		StopDriver();
		theStatus = 1;
		Invoke(nameof(DieAndExplode), 2f);
	}

	private void ShowHeavyDamage()
	{
		anim?.SetTrigger("shake");
		transform.GetChild(0).GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[30];
		Transform tires = transform.GetChild(1);
		tires.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[32];
		GameObject smoke = tires.GetChild(0).gameObject;
		smoke.SetActive(true);
		foreach (Transform item in smoke.transform)
		{
			if (item.TryGetComponent<Renderer>(out var renderer))
			{
				renderer.sortingLayerName = $"zombie{board?.VisualRow(theZombieRow) ?? theZombieRow}";
				renderer.sortingOrder = 140;
			}
		}
	}

	private void StopDriver()
	{
		if (TryGetComponent<Rigidbody2D>(out var body))
		{
			body.velocity = Vector2.zero;
		}
	}

	public override void Die(int reason = 0)
	{
		CancelInvoke(nameof(DieAndExplode));
		StopDriver();
		base.Die(reason == 1 ? 1 : 2);
	}

	protected void DieAndExplode()
	{
		Die(2);
	}

	protected override void DieEvent()
	{
		GameAPP.PlaySound(43, 0.5f);
		if (shadow != null && board != null && GameAPP.particlePrefab[34] != null)
		{
			Vector2 position = shadow.transform.position;
			Instantiate(GameAPP.particlePrefab[34], position + new Vector2(0f, 0.6f), Quaternion.identity, board.transform);
		}
	}

	public override bool CanAttack(IDamageable target) => false;

	protected override void OnTriggerStay2D(Collider2D collision)
	{
		if (board == null || theStatus == 1 || GameAPP.theGameStatus != 0)
		{
			return;
		}

		CrashEntity(collision);
	}

	protected override Plant CrashEntity(Collider2D collision, bool inWater = false, float knockBack = 1f)
	{
		if (!isMindControlled && collision.TryGetComponent<Plant>(out var plant))
		{
			if (plant.thePlantRow != theZombieRow || plant.thePlantHealth <= 0 || TypeMgr.IsCaltrop(plant.thePlantType) ||
				(board.isTowerDefense && board.GetBoxType(plant.thePlantColumn, plant.thePlantRow) == BoxType.Grass))
			{
				return null;
			}

			bool obsidianNut = plant.thePlantType == (int)MixData.PlantType.ObsidianWallNut;
			bool caltropNut = plant.thePlantType == (int)MixData.PlantType.CaltropNut;
			bool uncrashable = TypeMgr.UncrashablePlant(plant);
			bool protectedByCaltropPumpkin = (caltropNut || !obsidianNut && !uncrashable) &&
				plant.TryProtectByCaltropPumpkin(this);
			if (obsidianNut || caltropNut)
			{
				GameAPP.PlaySound(77, 0.5f);
				KillByCaltrop();
			}
			if (protectedByCaltropPumpkin)
			{
				PushBackFromPlant(knockBack);
				return plant;
			}
			if (!obsidianNut && !caltropNut && !uncrashable)
			{
				GameAPP.PlaySound(Random.Range(8, 10), 0.5f);
				plant.Crashed(this);
				return plant;
			}

			plant.FlashOnce();
			plant.TakeDamage(500, 20);
			PushBackFromPlant(knockBack);
			return plant;
		}

		if (collision.TryGetComponent<Zombie>(out var zombie) && zombie.theZombieRow == theZombieRow &&
			zombie.isMindControlled != isMindControlled && zombie.theStatus != (int)ZombieStatus.Flying && zombie.theStatus != (int)ZombieStatus.Miner_digging)
		{
			zombie.TakeDamage(4, 20);
		}
		return null;
	}

	private void PushBackFromPlant(float knockBack)
	{
		float distance = Lawnf.TravelDebuff(TravelDebuff.死追不放) ? knockBack * 0.5f : knockBack;
		transform.Translate(distance, 0f, 0f);
		GameAPP.PlaySound(Random.Range(72, 74), 0.5f);
	}

	protected override void PositionUpdate(float dt)
	{
		if (beforeDying)
		{
			StopDriver();
			return;
		}
		if (!isMindControlled)
		{
			CreateIceRoad();
		}
		SetGroundedDriverVelocity(isMindControlled ? currentSpeed : -currentSpeed);
		if (currentSpeed > 0.2f)
		{
			currentSpeed -= 0.05f * dt;
		}
	}

	protected void SetGroundedDriverVelocity(float vx)
	{
		if (HasBuff(EffectType.Launch) || !TryGetComponent<Rigidbody2D>(out var body))
		{
			return;
		}
		body.velocity = new Vector2(vx, 0f);
	}
}
