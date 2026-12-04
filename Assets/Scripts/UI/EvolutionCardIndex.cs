using System;
using System.Collections.Generic;

public static class EvolutionCardIndex
{
	private static readonly HashSet<int> legacyIds = BuildLegacyIds();

	private static HashSet<int> BuildLegacyIds()
	{
		var ids = new HashSet<int>();
		foreach (MixData.PlantType type in Enum.GetValues(typeof(MixData.PlantType))) ids.Add((int)type);
		return ids;
	}

	private static bool IsEvolutionId(int id) =>
		!legacyIds.Contains(id) || Port41ContentBootstrap.TryGetPlantEntry(id, out _);

	public static List<int> GetRegisteredIds()
	{
		List<int> ids = GameAPP.plantPrefab.GetRegisteredIds();
		ids.RemoveAll(id => !IsEvolutionId(id));
		return ids;
	}

	public static bool IsRegistered(int id)
	{
		return IsEvolutionId(id) &&
			GameAPP.plantPrefab.GetRegisteredIds().BinarySearch(id) >= 0;
	}

	public static bool IsUnlocked(int id) =>
		GameAPP.unlockMixPlant[id] || EvolutionModeDirector.GrantsUltimateFusion(id);

	/// <summary>Whether the Almanac shows this plant as discovered. Same rule as the PC game's
	/// AlmanacCardUI: its level unlock rule is met, or it has been met on the lawn
	/// (config.meetPlant_runTime, filled by CreatePlant.SetPlant), or developer mode.</summary>
	public static bool IsKnownInAlmanac(int id) =>
		GameAPP.developerMode
		|| PlantDataManager.PcUnlockRule(id) == 0
		|| (GameAPP.config?.meetPlant_runTime != null && GameAPP.config.meetPlant_runTime.Contains((MixData.PlantType)id));

	public static bool IsAdvanced(int id)
	{
		return MixData.data.TryGetParents(id, out int a, out int b)
			&& ((a != id && IsFusion(a)) || (b != id && IsFusion(b)));
	}

	private static bool IsFusion(int id)
	{
		return MixData.data.TryGetParents(id, out int a, out int b) && a != id && b != id;
	}
}
