using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public static class Port41Round8Tests
{
	public static void TestE12()
	{
		Port41Round8CatalogTests.Run();
		TestFinalWaveElites();
		Debug.Log("[E12 PASS] Full manifest, almanac text and flagship prefab checks.");
	}

	private static void TestFinalWaveElites()
	{
		var schedule = typeof(InitZombieList).GetMethod("GetExtendedWaveCandidates", BindingFlags.NonPublic | BindingFlags.Static);
		Port41EngineeringTests.Require(schedule != null, "E12 extended wave scheduler must be available.");
		IEnumerable<int> Candidates(int wave, int maxWave) =>
			(IEnumerable<int>)schedule.Invoke(null, new object[] { wave, maxWave });

		bool wasEnabled = EvolutionModeDirector.ExtendedWavesEnabled;
		try
		{
			EvolutionModeDirector.SetExtendedWavesEnabled(false);
			Port41EngineeringTests.Require(!Candidates(10, 10).Any(), "E12 extra elites must stay disabled by default.");
			EvolutionModeDirector.SetExtendedWavesEnabled(true);
			Port41EngineeringTests.Require(!Candidates(9, 10).Contains(339), "E12 the pool boss must wait for the final wave.");
			var finalWave = Candidates(10, 10).ToArray();
			Port41EngineeringTests.Require(finalWave.Count(id => id == 339) == 1 && finalWave.Contains(46)
				&& Port41ContentBootstrap.TryGetZombieEntry(339, out var boss) && boss.isWater,
				"E12 one additional water boss belongs in the final wave alongside the existing boss.");
			Debug.Log("[E12 WAVE PASS] Final pool boss schedule verified with the extended-wave option on and off.");
		}
		finally
		{
			EvolutionModeDirector.SetExtendedWavesEnabled(wasEnabled);
		}
	}

	public static IEnumerator RunLive() => Port41Round4PlayRunner.RunSuites(8,
		("Plants", Port41Round8PlantTests.RunLive()),
		("Zombies", Port41Round8ZombieTests.RunLive()),
		("Catalog", Port41Round8CatalogTests.RunLive()));
}
