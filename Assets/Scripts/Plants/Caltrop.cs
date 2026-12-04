using System.Collections.Generic;
using UnityEngine;

public class Caltrop : Attacker
{
	private readonly HashSet<Zombie> vehiclesThisHit = new HashSet<Zombie>();

	protected override void Update()
	{
		base.Update();
		if (thePlantAttackCountDown > 0f)
		{
			UpdateAttackCountDown();
			if (thePlantAttackCountDown <= 0f)
			{
				ReadyToAttack();
				thePlantAttackCountDown = thePlantAttackInterval + Random.Range(-0.1f, 0.1f);
			}
		}
	}

	protected override void UpdateAttackCountDown() => thePlantAttackCountDown -= Time.deltaTime;

	protected virtual Collider2D[] GetContactColliders() =>
		Physics2D.OverlapBoxAll(shadow.transform.position, Vector2.one, 0f);

	protected virtual void HitContactTarget(Zombie zombie) =>
		zombie.TakeSourcedDamage(DamageType.Shieldless, attackDamage, (MixData.PlantType)thePlantType);

	protected virtual void ReadyToAttack()
	{
		Collider2D[] array = GetContactColliders();
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].TryGetComponent<Zombie>(out var component) && SearchUniqueZombie(component) && component.theZombieRow == thePlantRow)
			{
				anim.SetTrigger("attack");
			}
		}
	}

	protected void OnTriggerEnter2D(Collider2D collision)
	{
		if (FindPuncturableVehicle(collision) != null)
			anim.SetTrigger("attack");
	}

	private Zombie FindPuncturableVehicle(Collider2D collider)
	{
		var z = collider.GetComponentInParent<Zombie>();
		if (z == null || z.theZombieRow != thePlantRow || z.isMindControlled || z.theStatus == 1)
			return null;
		return z is DriverZombie || z.theZombieType == 201 || TypeMgr.IsVehicleZombie(z) ? z : null;
	}

	protected virtual void KillCar()
	{
		// The animation event owns the hit. Compound colliders can report the same vehicle twice.
		int unprotectedHits = 0;
		foreach (var collider in GetContactColliders())
		{
			var vehicle = FindPuncturableVehicle(collider);
			if (vehicle != null && vehiclesThisHit.Add(vehicle))
			{
				vehicle.gameObject.SendMessage("KillByCaltrop", SendMessageOptions.DontRequireReceiver);
				GameAPP.PlaySound(77, 0.5f, 1f);
				if (!TryProtectByCaltropPumpkin(vehicle))
					unprotectedHits++;
			}
		}
		vehiclesThisHit.Clear();
		if (unprotectedHits != 0)
			OnVehiclesPunctured(unprotectedHits);
	}

	protected virtual void OnVehiclesPunctured(int count)
	{
		Die();
	}

	protected virtual void AnimAttack()
	{
		if (this.GetMaLiangDamageMultiplier() >= 1f) KillCar();
		Collider2D[] array = GetContactColliders();
		bool flag = false;
		Collider2D[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			if (array2[i].TryGetComponent<Zombie>(out var component) && component.theZombieRow == thePlantRow && SearchUniqueZombie(component))
			{
				flag = true;
				HitContactTarget(component);
			}
		}
		if (flag)
		{
			GameAPP.PlaySound(Random.Range(0, 3));
		}
	}
}
