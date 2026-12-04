using UnityEngine;

public class PresentCard : MonoBehaviour
{
	private void Start()
	{
		Board board = Board.Instance;
		if (board != null && board.boardTag.isSuperRandom) return;

		ChallengeLevel level = (ChallengeLevel)GameAPP.theBoardLevel;
		gameObject.SetActive(GameAPP.theBoardType == (int)LevelType.Challenge &&
			(level == ChallengeLevel.FlagRandomPlant || level == ChallengeLevel.FlagRandomAll
			|| level == ChallengeLevel.SuperPresent || level == ChallengeLevel.UltimatePresent
			|| level == ChallengeLevel.RandomTower || level == ChallengeLevel.OppositeRandom));
	}
}
