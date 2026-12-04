using System.Collections;
using UnityEngine;

public static class Port41Round7Tests
{
	public static void TestE11()
	{
		Port41Round7ModeTests.Run();
		Port41Round7WaveTests.Run();
		Port41Round7ClimateTests.Run();
		var manifest = Port41ContentBootstrap.GetLoadedManifest();
		Port41EngineeringTests.Require(manifest.plants.Count >= 361 && manifest.bullets.Count >= 171
			&& manifest.zombies.Count >= 132, "E11 expected Wave 5 and 6 content.");
		Debug.Log("[E11 PASS] Evolution modes, expanded wave scheduling, environment and unit checks.");
	}

	public static IEnumerator RunLive() => Port41Round4PlayRunner.RunSuites(7,
		("Mode", Port41Round7ModeTests.RunLive()),
		("Waves", Port41Round7WaveTests.RunLive()),
		("Climate", Port41Round7ClimateTests.RunLive()));
}
