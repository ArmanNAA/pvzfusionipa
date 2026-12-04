using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class CaltropUmbrella : Umbrellaleaf
{
	private readonly List<Collider2D> nearbyColliders = new List<Collider2D>();
	private readonly HashSet<Zombie> damagedThisSwing = new HashSet<Zombie>();
	private ContactFilter2D zombieFilter;
	private Zombie pendingVehicle;
	private bool canLaunchInBlock;

	private bool CanDeflect =>
		board != null &&
		!board.over &&
		this.IsPlantActive() &&
		thePlantHealth > 0 &&
		attributeCountdown <= 0f;

	protected override void Awake()
	{
		base.Awake();
		zombieFilter = new ContactFilter2D();
		zombieFilter.useLayerMask = true;
		zombieFilter.SetLayerMask(zombieLayer);
	}

	protected override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (!CanDeflect)
		{
			return;
		}

		thePlantAttackCountDown -= dt;
		if (thePlantAttackCountDown > 0f)
		{
			return;
		}

		thePlantAttackCountDown = thePlantAttackInterval + Random.Range(-0.1f, 0.1f);
		if (blocking)
		{
			return;
		}

		CollectNearbyZombies(new Vector2(1f, 2f));
		for (int i = 0; i < nearbyColliders.Count; i++)
		{
			Collider2D col = nearbyColliders[i];
			if (col == null) continue;
			Zombie zombie = col.GetComponentInParent<Zombie>();
			if (CanStab(zombie) && !TypeMgr.IsDriverZombie(zombie.theZombieType))
			{
				if (anim != null)
				{
					anim.SetTrigger("attack");
				}
				break;
			}
		}
	}

	public override void BlockStart()
	{
		base.BlockStart();
		if (anim != null)
		{
			anim.ResetTrigger("attack");
		}
	}

	public void AnimAttack()
	{
		if (!CanDeflect || blocking)
		{
			return;
		}

		CollectNearbyZombies(new Vector2(1f, 2f));
		damagedThisSwing.Clear();

		for (int i = 0; i < nearbyColliders.Count; i++)
		{
			Collider2D col = nearbyColliders[i];
			if (col == null) continue;
			Zombie zombie = col.GetComponentInParent<Zombie>();
			if (CanStab(zombie) && !TypeMgr.IsDriverZombie(zombie.theZombieType) && damagedThisSwing.Add(zombie))
			{
				zombie.TakeSourcedDamage(DamageType.Shieldless, this.ScaleMaLiangDamage(attackDamage), (PlantType)thePlantType);
			}
		}

		if (damagedThisSwing.Count > 0)
		{
			GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
		}
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if (CanDeflect && (!blocking || canLaunchInBlock))
		{
			CheckNearbyVehicles();
		}
	}

	public override void Crashed()
	{
		Zombie zombie = currentCrashAttacker;
		if (zombie != null && zombie.theZombieRow == thePlantRow &&
			zombie.TryGetComponent<CaltropUmbrellaVehicleFlight>(out var flight) && flight.isActiveAndEnabled)
		{
			return;
		}

		if (CanDeflect && CanThrowVehicle(zombie))
		{
			if (blocking && canLaunchInBlock)
			{
				ThrowVehicle(zombie);
			}
			else
			{
				pendingVehicle = zombie;
				OpenCanopy();
			}
			return;
		}

		base.Crashed();
	}

	public void AnimLaunchVehicles()
	{
		if (!CanDeflect)
		{
			pendingVehicle = null;
			return;
		}

		canLaunchInBlock = true;
		if (CaltropUmbrellaVehicleFlight.CanLaunch(pendingVehicle) &&
			pendingVehicle.board == board &&
			pendingVehicle.theZombieRow == thePlantRow)
		{
			ThrowVehicle(pendingVehicle);
		}
		pendingVehicle = null;
		CheckNearbyVehicles();
	}

	public void AnimLowerCanopy()
	{
		canLaunchInBlock = false;
		pendingVehicle = null;
	}

	private void CheckNearbyVehicles()
	{
		if (board == null)
		{
			return;
		}

		float colWidth = board.EnsureGridSystem().ColumnWidth;
		CollectNearbyZombies(new Vector2(colWidth * 2f, 2f));
		for (int i = 0; i < nearbyColliders.Count; i++)
		{
			Collider2D col = nearbyColliders[i];
			if (col == null) continue;
			Zombie zombie = col.GetComponentInParent<Zombie>();
			if (!CanThrowVehicle(zombie))
			{
				continue;
			}

			if (blocking)
			{
				ThrowVehicle(zombie);
			}
			else
			{
				pendingVehicle = zombie;
				OpenCanopy();
				break;
			}
		}
	}

	private void CollectNearbyZombies(Vector2 range)
	{
		if (shadow == null)
		{
			nearbyColliders.Clear();
			return;
		}
		Vector2 center = (Vector2)shadow.transform.position + Vector2.up * 0.5f;
		nearbyColliders.Clear();
		Physics2D.OverlapBox(center, range, 0f, zombieFilter, nearbyColliders);
	}

	private bool CanStab(Zombie zombie)
	{
		if (zombie == null || zombie.board != board || zombie.theZombieRow != thePlantRow)
		{
			return false;
		}
		return SearchUniqueZombie(zombie) && !TypeMgr.IsDriverZombie(zombie.theZombieType);
	}

	private bool CanThrowVehicle(Zombie zombie)
	{
		if (!CaltropUmbrellaVehicleFlight.CanLaunch(zombie))
		{
			return false;
		}
		return zombie != null && zombie.board == board && zombie.theZombieRow == thePlantRow;
	}

	private void OpenCanopy()
	{
		if (!blocking)
		{
			blocking = true;
			canLaunchInBlock = false;
			if (anim != null)
			{
				anim.SetTrigger("block");
			}
		}
	}

	private void ThrowVehicle(Zombie zombie)
	{
		if (CanDeflect && CaltropUmbrellaVehicleFlight.TryStart(zombie))
		{
			this.RealTakeDamage(500);
			GameAPP.PlaySound(106, 0.5f, 1f);
		}
	}
}
