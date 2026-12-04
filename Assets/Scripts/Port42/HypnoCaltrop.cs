using System;
using UnityEngine;

public class HypnoCaltrop : Caltrop
{
	private bool punctured;

	protected override void KillCar()
	{
		if (punctured)
		{
			return;
		}

		Collider2D[] colliders = GetContactColliders();
		long chargeHealth = (long)attackDamage * 60L;
		for (int i = 0; i < colliders.Length; i++)
		{
			Collider2D col = colliders[i];
			if (col == null) continue;

			Zombie vehicle = col.GetComponentInParent<Zombie>();
			if (vehicle == null || vehicle.theZombieRow != thePlantRow)
			{
				continue;
			}

			if (HypnoVehicleCharge.TryStart(vehicle, chargeHealth))
			{
				GameAPP.PlaySound(77, 0.5f, 1f);
				if (!this.TryProtectByCaltropPumpkin(vehicle))
				{
					punctured = true;
					Die();
					return;
				}
			}
		}
	}
}
