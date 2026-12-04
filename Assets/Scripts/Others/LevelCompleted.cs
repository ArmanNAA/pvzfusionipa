using System;
using System.Collections.Generic;

[Serializable]
public class LevelCompleted
{
	private const int LegacyUnlockSlots = 2048;

	public bool isSaved;

	public bool[] advLevelCompleted;

	public bool[] clgLevelCompleted;

	public bool[] gameLevelCompleted;

	public int difficulty = 2;

	public float gameMusicVolume = 1f;

	public float gameSoundVolume = 1f;

	public float gameSpeed = 1f;

	public bool[] unlockMixPlant;

	public int[] additionalUnlockedMixPlantIds;

	public bool[] survivalLevelCompleted;

	public SavedCardGroup[] savedCardGroups;

	public int[] exploreLevelCompleted;

	public int[] skinLevelCompleted;

	public GameConfig config;

	public void ReadPlantUnlocks(SparseAssetMap<bool> unlocks)
	{
		if (unlockMixPlant == null && additionalUnlockedMixPlantIds == null)
		{
			return;
		}
		unlocks.Clear();
		if (unlockMixPlant != null)
		{
			for (int id = 0; id < unlockMixPlant.Length; id++)
			{
				if (unlockMixPlant[id])
				{
					unlocks[id] = true;
				}
			}
		}
		if (additionalUnlockedMixPlantIds != null)
		{
			foreach (int id in additionalUnlockedMixPlantIds)
			{
				unlocks[id] = true;
			}
		}
	}

	public void WritePlantUnlocks(SparseAssetMap<bool> unlocks)
	{
		unlockMixPlant = new bool[LegacyUnlockSlots];
		var additionalIds = new List<int>();
		foreach (int id in unlocks.GetRegisteredIds())
		{
			if (!unlocks[id])
			{
				continue;
			}
			if (id < LegacyUnlockSlots)
			{
				unlockMixPlant[id] = true;
			}
			else
			{
				additionalIds.Add(id);
			}
		}
		additionalUnlockedMixPlantIds = additionalIds.ToArray();
	}
}
