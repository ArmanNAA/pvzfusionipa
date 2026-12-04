using System;
using UnityEngine;
using PlantType = MixData.PlantType;

public class DoomCaltrop : Caltrop
{
	private int filledPitCount;
	private bool puncturedVehicle;

	public override void OnCreate(int theColumn, int theRow)
	{
		base.OnCreate(theColumn, theRow);
		FillCraters(theColumn, theRow);
	}

	public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
	{
		base.OnMove(originalColumn, originalRow, newColumn, newRow);
		FillCraters(newColumn, newRow);
	}

	protected override void HitContactTarget(Zombie zombie)
	{
		if (thePlantHealth <= 0 || zombie == null)
		{
			return;
		}
		zombie.SetEmbered(false);
		base.HitContactTarget(zombie);
	}

	protected override void KillCar()
	{
		if (thePlantHealth <= 0)
		{
			return;
		}

		int boomDamage = (int)Math.Min(int.MaxValue, (long)attackDamage * 60L);
		puncturedVehicle = false;
		base.KillCar();

		if (puncturedVehicle && board != null && board.boardAction != null)
		{
			board.boardAction.SetDoom(thePlantColumn, thePlantRow, true, default(Vector2), boomDamage, null, true, (PlantType)thePlantType, ParticleType.Doom);
		}
	}

	protected override void OnVehiclesPunctured(int count)
	{
		puncturedVehicle = count > 0;
		base.OnVehiclesPunctured(count);
	}

	private void FillCraters(int column, int row)
	{
		if (board == null) return;
		GridSystem grid = board.EnsureGridSystem();
		if (grid == null || !grid.HasPit(column, row))
		{
			return;
		}

		GameObject[] items = board.griditemArray;
		if (items == null) return;

		for (int i = 0; i < items.Length; i++)
		{
			GameObject entry = items[i];
			if (entry == null || !entry.TryGetComponent<Crater>(out var crater) || crater == null)
			{
				continue;
			}
			if (crater.theItemColumn != column || crater.theItemRow != row)
			{
				continue;
			}

			crater.Die();
			int boost = Math.Max(1, 10 - filledPitCount);
			filledPitCount++;
			ModifyDamage(PlantDamageAdder.DoomCaltropPit, boost, true);
		}
	}
}
