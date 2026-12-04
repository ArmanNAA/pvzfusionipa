using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round5ZombieTests
{
	private const int HighId = 84031;
	private const int DetailId = 44;

	// Restore the sparse override itself, so pre-existing lazy path registrations still work.
	private sealed class Override : IDisposable
	{
		private readonly Dictionary<int, GameObject> values;
		private readonly int id;
		private readonly GameObject oldValue;
		private readonly bool hadValue;

		public Override(SparseAssetMap<GameObject> map, int id, GameObject value)
		{
			this.id = id;
			values = (Dictionary<int, GameObject>)typeof(SparseAssetMap<GameObject>)
				.GetField("values", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(map);
			hadValue = values.TryGetValue(id, out oldValue);
			values[id] = value;
		}

		public void Dispose()
		{
			if (hadValue) values[id] = oldValue;
			else values.Remove(id);
		}
	}

	public static void Run()
	{
		var prefab = Resources.Load<GameObject>("Zombies/Zombie/Zombie");
		Require(prefab != null, "E9 real zombie battle prefab.");
		var oldBoard = Board.Instance;
		var oldRandom = UnityEngine.Random.state;
		bool addedFlyer = false;
		var root = new GameObject("E9 dormant spawn board");
		root.SetActive(false);
		try
		{
			var board = root.AddComponent<Board>();
			Board.Instance = board;
			var spawner = root.AddComponent<CreateZombie>();
			root.AddComponent<Mouse>();
			board.roadType[1] = 1;
			board.boxType[0, 2] = 2;
			using (new Override(GameAPP.zombiePrefab, HighId, prefab))
			{
				Require(spawner.SetZombie(0, 1, HighId) == null, "E10 an unclassified high ID cannot bypass water rules.");
				addedFlyer = TypeMgr.ExtraFlyingZombieIds.Add(HighId);
				for (int row = 0; row < 3; row++)
				{
					var unit = spawner.SetZombie(0, row, HighId, 3.5f);
					VerifySpawn(board, unit, row, false);
					unit = spawner.SetZombieWithMindControl(0, row, HighId, 3.5f);
					VerifySpawn(board, unit, row, true);
				}
				var idle = spawner.SetZombie(0, 2, HighId, 3.5f, isIdle: true);
				CheckDisplay(idle);
				Require(!board.zombieArray.Contains(idle), "E9 public idle spawn stays outside the combat registry.");
				Require(spawner.SetZombie(0, -1, HighId) == null && spawner.SetZombieWithMindControl(0, board.roadNum, HighId) == null,
					"E9 both spawners reject invalid row numbers.");
				Require(spawner.SetZombie(0, 1, 16) == null, "E9 legacy sled water placement stays restricted.");
			}
			var malformed = new GameObject("E9 incomplete zombie");
			malformed.transform.SetParent(root.transform, false);
			using (new Override(GameAPP.zombiePrefab, HighId, malformed))
			{
				Require(spawner.SetZombie(0, 0, HighId) == null, "E9 prefab without Zombie.");
				malformed.AddComponent<Zombie>();
				Require(spawner.SetZombie(0, 0, HighId) == null, "E9 prefab without Shadow.");
				new GameObject("Shadow").transform.SetParent(malformed.transform, false);
				Require(spawner.SetZombieWithMindControl(0, 0, HighId) == null, "E9 missing mind-control collider.");
			}
			Require(board.zombieArray.Count == 6 && board.theTotalNumOfZombie == 6 && board.theCurrentNumOfZombieUncontroled == 3,
				"E9 rejected spawns leave combat counters and slots untouched.");
			using (new Override(GameAPP.preZombiePrefab, DetailId, prefab))
			{
				CheckPortrait(prefab);
				var cursor = ZombiePreview.CreateCursor(DetailId);
				try { CheckDisplay(cursor); }
				finally { if (cursor != null) Object.DestroyImmediate(cursor); }
			}
			Debug.Log("[E9 SPAWN/PREVIEW PASS] Real combat prefab at ID 84031 on grass, water and roof, mind control, malformed inputs, safe portrait and cursor.");
		}
		finally
		{
			if (addedFlyer) TypeMgr.ExtraFlyingZombieIds.Remove(HighId);
			Object.DestroyImmediate(root);
			Board.Instance = oldBoard;
			UnityEngine.Random.state = oldRandom;
		}
	}

	private static void VerifySpawn(Board board, GameObject unit, int row, bool mindControlled)
	{
		Require(unit != null && board.zombieArray.Contains(unit), "E9 real zombie tracked on board.");
		var z = unit.GetComponent<Zombie>();
		Require(z.board == board && z.theZombieRow == row && z.theZombieType == HighId && z.isMindControlled == mindControlled,
			"E9 spawned unit retains ID, row and allegiance.");
		var expected = new Vector3(3.5f, board.GetComponent<Mouse>().GetBoxYFromRow(row) + 0.1f, 1f);
		Require(Vector3.Distance(expected, z.shadow.transform.position) < 0.001f, "E9 shadow aligns with target cell.");
	}

	private static void CheckPortrait(GameObject prefab)
	{
		var expected = ZombiePreview.FindPortrait(prefab);
		Require(expected != null && expected.sprite != null && expected.transform != prefab.transform, "E9 real nested combat sprite.");
		Require(EvolutionZombieIndex.GetThumbnail(DetailId) == expected.sprite && EvolutionZombieIndex.GetPortrait(DetailId) == expected.sprite,
			"E9 thumbnail and portrait can read a combat prefab directly.");
		Require(EvolutionZombieIndex.TryGetZombie(DetailId, out var detail) && !string.IsNullOrWhiteSpace(detail.info), "E9 real zombie description.");
		Require(prefab.GetComponent<Zombie>().enabled && prefab.GetComponent<Collider2D>().enabled, "E9 source combat components stay enabled.");
	}

	private static void CheckDisplay(GameObject display)
	{
		Require(display != null && display.GetComponentsInChildren<SpriteRenderer>(true).Length > 0, "E9 preview renders sprites.");
		Require(display.GetComponentsInChildren<MonoBehaviour>(true).Length == 0
			&& display.GetComponentsInChildren<Collider2D>(true).Length == 0
			&& display.GetComponentsInChildren<Rigidbody2D>(true).Length == 0,
			"E9 display contains no gameplay behaviours, colliders or rigidbodies.");
	}

	public static IEnumerator RunLive()
	{
		var prefab = Resources.Load<GameObject>("Zombies/Zombie/Zombie");
		var root = new GameObject("E9 live zombie preview");
		try
		{
			using (new Override(GameAPP.preZombiePrefab, DetailId, prefab))
			using (new Override(GameAPP.zombiePrefab, HighId, prefab))
			{
				int before = Object.FindObjectsOfType<Zombie>().Length;
				CheckPortrait(prefab);
				var cursor = ZombiePreview.CreateCursor(DetailId);
				cursor.transform.SetParent(root.transform, false);
				var lineup = ZombiePreview.CreateLineup(HighId, root.transform);
				yield return null;
				yield return null;
				CheckDisplay(cursor);
				CheckDisplay(lineup);
				Require(Object.FindObjectsOfType<Zombie>().Length == before && cursor.activeInHierarchy && lineup.activeInHierarchy,
					"E9 cursor and lineup survive live frames without adding combat zombies.");
				Debug.Log("[E9 LIVE PREVIEW PASS] Cursor and lineup remained visual-only across active frames.");
			}
		}
		finally { Object.DestroyImmediate(root); }
	}
}
