using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class LanternSquashFogLight : MonoBehaviour
{
	internal static readonly HashSet<LanternSquashFogLight> ActiveLights = new HashSet<LanternSquashFogLight>();

	private Plant owner;
	private bool projected;
	private int column;
	private int row;

	private void OnEnable()
	{
		owner = GetComponent<Plant>();
		projected = false;
		ActiveLights.Add(this);
	}

	private void OnDisable()
	{
		ActiveLights.Remove(this);
	}

	private void Update()
	{
		if (owner == null || owner.board == null || owner.board != Board.Instance || owner.thePlantHealth <= 0)
		{
			return;
		}
		if (EvolutionFogSystem.IsFogEnabled)
		{
			EvolutionFogSystem.RegisterLightPlant(owner, 1);
		}
	}

	public void SetProjection(int c, int r)
	{
		projected = true;
		column = c;
		row = r;
	}

	internal bool Covers(FogBlock fog)
	{
		if (owner == null || owner.board != Board.Instance || owner.thePlantHealth <= 0 || !owner.IsPlantActive())
		{
			return false;
		}
		Animator plantAnim = owner.GetComponent<Animator>();
		if (plantAnim == null || plantAnim.speed <= 0f)
		{
			return false;
		}

		int centerCol = projected ? column : owner.thePlantColumn;
		int centerRow = projected ? row : owner.thePlantRow;
		if (fog == null)
		{
			return false;
		}
		return Math.Abs(centerCol - fog.fogColumn) + Math.Abs(centerRow - fog.fogRow) <= 1;
	}
}
