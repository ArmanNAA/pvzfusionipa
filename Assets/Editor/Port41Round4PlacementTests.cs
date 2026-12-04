using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

internal static class Port41Round4PlacementTests
{
	internal static void Run()
	{
		// A blank PlayMode scene has no GameAPP.Awake to register the base catalog.
		if (GameAPP.plantPrefab[12] == null)
		{
			typeof(GameAPP).GetMethod("LoadResources", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
			MixData.InitMixData();
		}

		// Re-register from the shipped manifests; the test itself never adds a water ID.
		CreatePlant.ExtraWaterPlantIds.Remove(19);
		Port41ContentBootstrap.ForceRegisterInEditorOrTests();
		Require(CreatePlant.ExtraWaterPlantIds.Contains(19), "Batch 3 must register SeaShroom's water ID.");

		var previousBoard = Board.Instance;
		var previousBoardObject = GameAPP.board;
		var previousApp = GameAPP.gameAPP;
		var previousMouse = Mouse.Instance;
		var previousFactory = CreatePlant.Instance;
		var previousRandom = UnityEngine.Random.state;
		int previousType = GameAPP.theBoardType, previousLevel = GameAPP.theBoardLevel;

		var root = new GameObject("Batch 3 placement test board");
		root.SetActive(false);
		try
		{
			var board = root.AddComponent<Board>();
			Board.Instance = board;
			GameAPP.board = root;
			if (GameAPP.gameAPP == null) GameAPP.gameAPP = root;
			GameAPP.theBoardType = GameAPP.theBoardLevel = 0;
			board.isIZ = true; // Skip audio and planting particles; run normal occupancy, sorting and transforms.
			board.isEveStarted = true;
			Mouse.Instance = root.AddComponent<Mouse>();
			var factory = root.AddComponent<CreatePlant>();
			typeof(CreatePlant).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(factory, null);

			int[] pots = { 27, 1112, 1114, 1125, 1184 };
			const int row = 1;
			for (int col = 0; col < pots.Length; col++)
			{
				board.boxType[col, row] = (int)BoxType.Roof;
				Require(!factory.CheckBox(col, row, 32), "A bare roof must reject an ordinary melon.");
				var pot = Place(factory, col, row, pots[col]);
				Require(pot.isPot && factory.GetPot(col, row), $"Pot {pots[col]} must provide roof support immediately.");
				if (pots[col] == 27)
				{
					Require(MixData.data[27, 32] == 1125 && !factory.CheckBox(col, row, 32),
						"The shipped 27 + 32 recipe has priority and produces MelonPot.");
					if (!Application.isPlaying) continue;
					GameObject original = pot.gameObject;
					GameObject fused = factory.SetPlant(col, row, 32);
					Require(fused != null && fused.GetComponent<Plant>().thePlantType == 1125 &&
						!board.plantArray.Contains(original) && board.plantArray.Contains(fused),
						"Playing the real 32 packet on 27 must replace the original support with 1125.");
					pot = fused.GetComponent<Plant>();
					Require(pot.isPot && factory.GetPot(col,row), "The fused melon-pot support must immediately accept a main plant.");
				}

				var main = Place(factory, col, row, 32);
				var mainPosition = main.transform.position;
				var pumpkin = Place(factory, col, row, 24);
				var fly = Place(factory, col, row, 211);
				Require(pumpkin.isPumpkin && fly.isFly && board.plantArray.Count(unit =>
					unit != null && unit.GetComponent<Plant>().thePlantColumn == col &&
					unit.GetComponent<Plant>().thePlantRow == row) == 4, "Expected four registered, independent layers.");
				Require(main.transform.position == mainPosition, "Overlay placement displaced the supporting melon.");
				Vector3 potBase = pot.transform.Find("Shadow").position;
				foreach (var unit in new[] { main, pumpkin, fly })
				{
					Vector3 anchor = unit.transform.Find("Shadow").position;
					Require(Mathf.Abs(anchor.x - potBase.x) < 0.001f, "Column anchors must match.");
					float expectedOffset = unit == fly ? 0f : 0.25f;
					Require(Mathf.Abs(anchor.y - potBase.y - expectedOffset) < 0.001f, "Incorrect pot lift or flight origin.");
				}
				Require(DrawsBehind(pot, main, row) && DrawsBehind(main, pumpkin, row) && DrawsBehind(pumpkin, fly, row),
					"Authored SpriteRenderers must draw pot, melon, shell, then flyer without crossing layer bands.");
			}

			board.boxType[6, row] = board.boxType[7, row] = 1;
			var inWater = Place(factory, 6, row, 19);
			Require(inWater.thePlantType == 19 && !factory.CheckBox(6, row, 19), "SeaShroom occupies the open-water main layer.");
			var lily = Place(factory, 7, row, 12);
			var onLily = Place(factory, 7, row, 19);
			Require(lily.isLily && onLily.thePlantType == 19 && board.plantArray.Contains(lily.gameObject),
				"SeaShroom must coexist with a live lily in water.");
			Require(!factory.CheckBox(8, row, 19), "A water-only unit must still reject ordinary dry ground.");

			int[] saved = { 212, 1, row, 0, 25, 1, row, 0, 33, 1, row, 0, 1113, 1, row, 0 };
			Require(PlantsInLevel.GetRestoreOrder(saved).SequenceEqual(new[] { 12, 8, 0, 4 }),
				"Saved real prefabs resolve support and overlay roles before Awake.");
			string roof = Application.isPlaying
				? "Five complete stacks including real 27+32 -> 1125, then 32/24/211"
				: "Five pots and four complete stacks, with 27+32 routed to fusion";
			Debug.Log($"[E8 PLACEMENT PASS] {roof}; real render order, saved layers and SeaShroom on water and lily.");
		}
		finally
		{
			Object.DestroyImmediate(root);
			Board.Instance = previousBoard;
			GameAPP.board = previousBoardObject;
			GameAPP.gameAPP = previousApp;
			Mouse.Instance = previousMouse;
			CreatePlant.Instance = previousFactory;
			GameAPP.theBoardType = previousType;
			GameAPP.theBoardLevel = previousLevel;
			UnityEngine.Random.state = previousRandom;
		}
	}

	private static Plant Place(CreatePlant factory, int col, int row, int id)
	{
		Require(factory.CheckBox(col, row, id), $"Real prefab {id} rejected at {col},{row}.");
		var go = factory.SetPlant(col, row, id);
		Require(go != null && go.GetComponent<Plant>().thePlantType == id, $"Ordinary placement of {id} failed.");
		return go.GetComponent<Plant>();
	}

	private static bool DrawsBehind(Plant lower, Plant upper, int row)
	{
		string layer = $"plant{row}";
		var a = lower.GetComponentsInChildren<SpriteRenderer>(true).Where(renderer => renderer.sortingLayerName == layer).ToArray();
		var b = upper.GetComponentsInChildren<SpriteRenderer>(true).Where(renderer => renderer.sortingLayerName == layer).ToArray();
		return a.Length > 0 && b.Length > 0 && a.Max(renderer => renderer.sortingOrder) < b.Min(renderer => renderer.sortingOrder);
	}
}
