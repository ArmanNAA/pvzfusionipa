using System.Collections;
using UnityEngine;

public static class Port41Round5Tests
{
	public static void TestE9()
	{
		Port41Round5VehicleTests.Run();
		Port41Round5ZombieTests.Run();
		Port41Round5EconomyTests.Run();
		Debug.Log("[E9 PASS] Zombie categories, tire puncture, spawning, previews and persistent wallet HUD.");
	}

	public static IEnumerator RunLive()
	{
		foreach (var steps in new[] { Port41Round5VehicleTests.RunLive(), Port41Round5ZombieTests.RunLive(),
			Port41Round5EconomyTests.RunLive() })
		{
			try
			{
				while (steps.MoveNext())
					yield return steps.Current;
			}
			finally
			{
				(steps as System.IDisposable)?.Dispose();
			}
		}
	}
}
