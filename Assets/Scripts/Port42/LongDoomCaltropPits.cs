using System.Collections.Generic;
using UnityEngine;

internal sealed class LongDoomCaltropPits : MonoBehaviour
{
	private Board board;

	internal void Initialize(Board owner)
	{
		board = owner;
	}

	internal static LongDoomCaltrop Smallest(Board board)
	{
		if (board == null) return null;

		LongDoomCaltrop best = null;
		IEnumerable<Plant> plants = board.boardEntity != null ? board.boardEntity.plantArray : null;
		if (plants != null)
		{
			foreach (Plant p in plants)
			{
				if (p is not LongDoomCaltrop caltrop || caltrop.isAshy || caltrop.thePlantHealth <= 0)
					continue;
				if (best == null || caltrop.Stacks < best.Stacks)
					best = caltrop;
			}
		}
		if (best == null && board.plantArray != null)
		{
			foreach (GameObject go in board.plantArray)
			{
				if (go != null && go.TryGetComponent<LongDoomCaltrop>(out var caltrop)
					&& !caltrop.isAshy && caltrop.thePlantHealth > 0
					&& (best == null || caltrop.Stacks < best.Stacks))
				{
					best = caltrop;
				}
			}
		}
		return best;
	}

	private void Update()
	{
		if (board == null || GameAPP.theGameStatus != 0 || board.griditemArray == null)
			return;

		for (int i = board.griditemArray.Length - 1; i >= 0; i--)
		{
			GameObject go = board.griditemArray[i];
			if (go == null || !go.TryGetComponent<Crater>(out var crater))
				continue;
			if (crater.existTime < 0.5f)
				continue;
			if (crater.itemType != 0 && crater.itemType != 1)
				continue;

			LongDoomCaltrop target = Smallest(board);
			if (target == null)
				return;

			crater.Die();
			AbsorbPit(board, target);
		}
	}

	internal static void SuppressedPit(Board board)
	{
		LongDoomCaltrop target = Smallest(board);
		if (target != null)
			AbsorbPit(board, target);
	}

	private static void AbsorbPit(Board board, LongDoomCaltrop target)
	{
		if (target == null) return;

		if (target.Stacks < LongDoomCaltrop.MaxStacks)
		{
			target.Grow();
			return;
		}

		if (board == null) return;
		List<LongDoomCaltrop> list = new List<LongDoomCaltrop>();
		if (board.boardEntity != null && board.boardEntity.plantArray != null)
		{
			foreach (Plant p in board.boardEntity.plantArray)
			{
				if (p is LongDoomCaltrop caltrop && !caltrop.isAshy && caltrop.thePlantHealth > 0)
					list.Add(caltrop);
			}
		}
		if (list.Count == 0 && board.plantArray != null)
		{
			foreach (GameObject go in board.plantArray)
			{
				if (go != null && go.TryGetComponent<LongDoomCaltrop>(out var caltrop)
					&& !caltrop.isAshy && caltrop.thePlantHealth > 0)
					list.Add(caltrop);
			}
		}

		if (list.Count == 0) return;
		float shieldPerPlant = (LongDoomCaltrop.GrowthShield + list.Count - 1) / list.Count;
		foreach (LongDoomCaltrop caltrop in list)
			caltrop.GetShield(shieldPerPlant);
	}
}
