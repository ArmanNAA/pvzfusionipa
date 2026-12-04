using UnityEngine;

public class GiveFertilize : MonoBehaviour
{
	private int occurrences;

	private Vector2 pos = new Vector2(-7.5f, 4f);

	private void AnimGive()
	{
		if (!isActiveAndEnabled || GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame || !AvaliableToGive())
			return;
		var lawn = GameAPP.board;
		var owner = GetComponentInParent<Board>();
		if (lawn == null || (owner != null && owner.gameObject != lawn)) return;
		if (++occurrences <= 8) return;
		var prefab = Resources.Load<GameObject>("items/fertilize/Ferilize");
		if (prefab == null) return;
		Instantiate(prefab, pos, Quaternion.identity, lawn.transform);
		occurrences = 0;
		GameAPP.PlaySound(66);
	}

	public static bool AvaliableToGive()
	{
		var completed = GameAPP.advLevelCompleted;
		if (completed != null && completed.Length > 12 && completed[12])
		{
			return true;
		}
		if (GameAPP.theBoardType == 1)
		{
			int theBoardLevel = GameAPP.theBoardLevel;
			if ((uint)(theBoardLevel - 4) <= 2u)
			{
				return true;
			}
		}
		return false;
	}
}
