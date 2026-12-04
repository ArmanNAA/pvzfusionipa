using UnityEngine;

public class Card : MonoBehaviour
{
	public enum Unlock
	{
		CattailGirl = -3,
		Wheat = -2,
		EndoFlame = -1,
		Unlocked = 0,
		Advantrue1 = 1,
		Advantrue2 = 2,
		Advantrue3 = 3,
		Advantrue4 = 4,
		Advantrue5 = 5,
		Advantrue6 = 6,
		Advantrue7 = 7,
		Advantrue8 = 8,
		Advantrue9 = 9,
		Advantrue10 = 10,
		Advantrue11 = 11,
		Advantrue12 = 12,
		Advantrue13 = 13,
		Advantrue14 = 14,
		Advantrue15 = 15,
		Advantrue16 = 16,
		Advantrue17 = 17,
		Advantrue18 = 18,
		Advantrue19 = 19,
		Advantrue20 = 20,
		Advantrue21 = 21,
		Advantrue22 = 22,
		Advantrue23 = 23,
		Advantrue24 = 24,
		Advantrue25 = 25,
		Advantrue26 = 26,
		Advantrue27 = 27
	}

	public Unlock unlockLevel;

	public bool isNormalCard = true;

	[SerializeField] private bool dontdestory = false;

	private bool avaliable;

	private void Start()
	{
		if (GameAPP.developerMode || dontdestory)
		{
			return;
		}
		bool hasPacket = false;
		bool starAdventure = GameAPP.theBoardType == (int)LevelType.StarAdvanture;
		foreach (Transform child in transform)
		{
			if (!child.TryGetComponent<CardUI>(out var packet)) continue;
			hasPacket = true;
			if (starAdventure)
			{
				avaliable = AdvantureConfig.CheckPlantUnlock(packet.thePlantType);
				break;
			}
			if (PlantDataManager.IsUnlocked(packet.thePlantType))
			{
				avaliable = true;
				break;
			}
		}
		if (!hasPacket) avaliable = IsLegacyProgressUnlocked();
		if (!avaliable)
		{
			foreach (Transform child in transform)
				child.gameObject.SetActive(false);
		}
	}

	private bool IsLegacyProgressUnlocked()
	{
		switch ((int)unlockLevel)
		{
		case -3:
			return HasCompleted(GameAPP.survivalLevelCompleted, 8);
		case -2:
			return HasCompleted(GameAPP.gameLevelCompleted, 1);
		case -1:
			return HasCompleted(GameAPP.advLevelCompleted, 13);
		default:
			return unlockLevel == Unlock.Unlocked
				|| HasCompleted(GameAPP.advLevelCompleted, (int)unlockLevel);
		}
	}

	private static bool HasCompleted(bool[] progress, int index)
	{
		return progress != null && index >= 0 && index < progress.Length && progress[index];
	}
}
