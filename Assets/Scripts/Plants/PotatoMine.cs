using System.Collections.Generic;
using UnityEngine;

public class PotatoMine : Plant
{
	protected bool isAready;
	private GameObject nearestZombie;
	protected float flashInterval = 3f;
	protected float flashTime;
	private bool riseRequested;
	protected bool exploded;
	private BoxCollider2D[] armedContactTriggers;
	private readonly List<Collider2D> contacts = new List<Collider2D>();

	private bool IsCoreMine => thePlantType == (int)MixData.PlantType.PotatoMine
		|| thePlantType == (int)MixData.PlantType.SunMine || this is HypnoMine or PeaMine or Potathisom;

	protected override void Awake()
	{
		base.Awake();
		attributeCountdown = Random.Range(14f, 16f);
		if (this is HypnoMine or Potathisom) armedContactTriggers = GetComponents<BoxCollider2D>();
	}

	protected override void OnFixedUpdate()
	{
		if (armedContactTriggers == null || exploded) return;
		// These prefabs have two authored sensors. Recheck the attack sensor when an enemy is already there on arming.
		if (!isAready && anim.GetCurrentAnimatorStateInfo(0).IsName("armed")) AnimRiseOver();
		if (!isAready) return;

		var filter = new ContactFilter2D { useTriggers = true };
		filter.SetLayerMask(zombieLayer);
		foreach (var trigger in armedContactTriggers)
		{
			if (!trigger.enabled || !trigger.isTrigger || trigger.callbackLayers.value == 0) continue;
			trigger.OverlapCollider(filter, contacts);
			foreach (var contact in contacts)
			{
				OnTriggerStay2D(contact);
				if (exploded) return;
			}
		}
	}

	protected override void Update()
	{
		base.Update();
		UpdateMine();
	}

	protected virtual void UpdateMine()
	{
		if (exploded || GameAPP.theGameStatus != 0 || !this.IsPlantActive()
			|| thePlantSpeed <= 0f || anim == null || anim.speed == 0f)
			return;

		if (!riseRequested && attributeCountdown <= 0f)
		{
			attributeCountdown = 0f;
			riseRequested = true;
			anim.SetTrigger("rise");
		}
		SetFlash();
		if (!isAready) return;

		flashTime += Time.deltaTime;
		if (flashTime > flashInterval)
		{
			flashTime = 0f;
			anim.Play("flash");
		}
	}

	protected virtual void OnTriggerStay2D(Collider2D collision)
	{
		if (!isAready || exploded || !collision.TryGetComponent<Zombie>(out var zombie)
			|| zombie.theZombieRow != thePlantRow)
			return;
		if (IsCoreMine)
		{
			if (PotatoSearchZombie(zombie)) Explode();
		}
		else if (collision.CompareTag("Zombie") && !zombie.isMindControlled && zombie.theStatus != 1
			&& (zombie is not PolevaulterZombie polevaulter || polevaulter.polevaulterStatus == 2))
		{
			Explode();
		}
	}

	protected static bool PotatoSearchZombie(Zombie zombie)
	{
		if (zombie.beforeDying || zombie.isMindControlled) return false;
		if (zombie is PolevaulterZombie polevaulter && polevaulter.polevaulterStatus != 2)
			return false;
		return (ZombieStatus)zombie.theStatus switch
		{
			ZombieStatus.Dying or ZombieStatus.Pol_run or ZombieStatus.Pol_jump
				or ZombieStatus.Flying or ZombieStatus.Polo_jump or ZombieStatus.Imp_fly => false,
			_ => true,
		};
	}

	public override void Crashed()
	{
		if (uncrashable || exploded) return;
		if (isAready && IsCoreMine)
			Explode();
		else
			base.Crashed();
	}

	public void AnimStartRise() => BeginRise(1f);

	protected void BeginRise(float delay)
	{
		if (isAshy || exploded) return;
		riseRequested = true;
		GameAPP.PlaySound(48);
		isAshy = true;
		Invoke(nameof(AnimRiseOver), delay);
		Object.Instantiate(GameAPP.particlePrefab[9], transform.position + Vector3.up * 0.5f,
			Quaternion.identity, board.transform);
	}

	public void AnimRiseOver()
	{
		isAready = true;
		var filter = new ContactFilter2D { useTriggers = true };
		var overlap = new List<Collider2D>();
		foreach (Collider2D col in GetComponents<Collider2D>())
		{
			if (col == null) continue;
			overlap.Clear();
			col.OverlapCollider(filter, overlap);
			foreach (Collider2D hit in overlap)
			{
				Rigidbody2D rb = hit != null ? hit.attachedRigidbody : null;
				if (rb != null && rb.IsSleeping())
					rb.WakeUp();
			}
		}
	}

	public virtual void AnimMeshed()
	{
		Invoke("Die", 2f);
	}

	protected virtual void Explode()
	{
		if (!IsCoreMine)
		{
			ExplodeLegacyMine();
			return;
		}
		exploded = true;
		Vector3 axis = shadow != null ? shadow.transform.position : transform.position;
		Die();
		BombEffect();
		CreateParticle.SetParticle(ParticleType.PotaoExplode, axis, thePlantRow);
		GameAPP.PlaySound(47);
		ScreenShake.TriggerShake(0.15f);
	}

	protected virtual void BombEffect()
	{
		Vector3 axis = shadow != null ? shadow.transform.position : transform.position;
		int damage = attackDamage > 0 ? attackDamage : this.CalculateAttackDamage(1800);
		var hitZombies = new HashSet<Zombie>();
		foreach (Collider2D hit in Physics2D.OverlapCircleAll(axis, 1f, zombieLayer))
		{
			if (!hit.TryGetComponent<Zombie>(out var zombie) || zombie.board != board
				|| zombie.isMindControlled || zombie.theZombieRow != thePlantRow
				|| zombie.theStatus == (int)ZombieStatus.Dying
				|| zombie.theStatus == (int)ZombieStatus.Flying
				|| zombie.theStatus == (int)ZombieStatus.Imp_fly
				|| !hitZombies.Add(zombie))
				continue;

			zombie.TakeSourcedDamage(DamageType.Explode, damage, (MixData.PlantType)thePlantType);
		}
	}

	// Fusion mines that still use this base trigger retain their legacy detonation.
	private void ExplodeLegacyMine()
	{
		exploded = true;
		int damage = this.ScaleMaLiangDamage(1800);
		foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, 1f))
		{
			if (hit.CompareTag("Zombie") && hit.TryGetComponent<Zombie>(out var zombie)
				&& zombie.theZombieRow == thePlantRow && !zombie.isMindControlled)
				zombie.TakeDamage((int)DamageType.Explode, damage);
		}
		Object.Instantiate(GameAPP.particlePrefab[8], transform.position + Vector3.up,
			Quaternion.LookRotation(Vector3.up), board.transform);
		GameAPP.PlaySound(47);
		ScreenShake.TriggerShake();
		Invoke(nameof(DelayDie), 0.2f);
	}

	private void DelayDie()
	{
		Die();
	}

	protected void SetFlash()
	{
		GameObject target = GetNearestZombie();
		if (target == null)
		{
			flashInterval = 6f;
			return;
		}

		float distance = target.transform.position.x - transform.position.x;
		if (distance > 6f)
			flashInterval = 6f;
		else if (distance < 1f)
			flashInterval = 0.2f;
		else
			flashInterval = distance / 2f;
	}

	protected virtual GameObject GetNearestZombie()
	{
		nearestZombie = null;
		float nearestDistance = float.MaxValue;
		foreach (GameObject entry in board.zombieArray)
		{
			if (entry == null || entry.transform.position.x < transform.position.x
				|| !entry.TryGetComponent<Zombie>(out var zombie) || zombie.isMindControlled
				|| zombie.theZombieRow != thePlantRow || zombie.theStatus == (int)ZombieStatus.Dying)
				continue;

			float distance = Vector3.Distance(entry.transform.position, transform.position);
			if (distance < nearestDistance)
			{
				nearestDistance = distance;
				nearestZombie = entry;
			}
		}
		return nearestZombie;
	}
}
