using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Port41Round6Tests
{
	public static void TestE10()
	{
		Port41Round6AirTests.Run();
		Port41Round6CombatTests.Run();
		Port41Round6CatalogTests.Run();
		Debug.Log("[E10 PASS] Batch 4 terrain, combat, economy and catalog checks.");
	}

	public static IEnumerator RunLive()
	{
		IEnumerator[] suites =
		{
			Port41Round6CombatTests.RunLive(),
			Port41Round6AirTests.RunLive(),
			Port41Round6CatalogTests.RunLive()
		};
		var failures = new List<Exception>();
		foreach (var suite in suites)
		{
			try
			{
				while (true)
				{
					bool pending;
					try
					{
						pending = suite.MoveNext();
					}
					catch (Exception error)
					{
						failures.Add(error);
						break;
					}
					if (!pending) break;
					yield return suite.Current;
				}
			}
			finally
			{
				(suite as IDisposable)?.Dispose();
			}
		}
		if (failures.Count != 0)
			throw new AggregateException("Round 6 PlayMode failures.", failures);
	}
}
