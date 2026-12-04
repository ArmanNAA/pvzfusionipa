using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

internal static class Port41Round3Tests
{
	private const int Pot = 70101;
	private const int Main = 70102;
	private const int Pumpkin = 70103;
	private const int Fly = 70104;
	private const int Aquatic = 70105;
	private const int Result = 70106;
	private const int HighZombie = 70149;

	internal static void Run()
	{
		var originalBoard = Board.Instance;
		var originalGameBoard = GameAPP.board;
		var originalMouse = Mouse.Instance;
		var originalCreator = CreatePlant.Instance;
		var originalZombieCreator = CreateZombie.Instance;
		var originalRandom = UnityEngine.Random.state;
		int originalType = GameAPP.theBoardType, originalLevel = GameAPP.theBoardLevel;
		int previousRecipe = MixData.data[Main, Pumpkin];
		bool wasWater = CreatePlant.ExtraWaterPlantIds.Contains(Aquatic);
		var root = new GameObject("E7 inactive test board");
		root.SetActive(false);
		var cleanup = new List<Action>();
		try
		{
			// Keep regular Board.Awake (which constructs a real level) outside this fixture.
			Board board = root.AddComponent<Board>();
			Board.Instance = board;
			GameAPP.board = root;
			GameAPP.theBoardType = GameAPP.theBoardLevel = 0;
			board.isIZ = true;
			board.isEveStarted = true;
			Mouse.Instance = root.AddComponent<Mouse>();
			var factory = root.AddComponent<CreatePlant>();
			typeof(CreatePlant).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(factory, null);
			GameObject templates = NewChild(root.transform, "Test templates");
			foreach (int id in new[] { Pot, Main, Pumpkin, Fly, Aquatic, Result })
			{
				GameObject template = NewChild(templates.transform, "Plant " + id);
				template.SetActive(false);
				GameObject shadow = NewChild(template.transform, "Shadow");
				shadow.AddComponent<SpriteRenderer>();
				NewChild(template.transform, "Body").AddComponent<SpriteRenderer>();
				Plant plant = id == Main ? (Plant)template.AddComponent<Port41EditModeIngredient>() : template.AddComponent<Plant>();
				plant.shadow = shadow;
				plant.thePlantType = id;
				plant.isPot = id == Pot;
				plant.isPumpkin = id == Pumpkin;
				plant.isFly = id == Fly;
				RegisterFixtureAsset(GameAPP.plantPrefab, id, template, cleanup);
			}
			TestLayers(board, factory);
			TestTerrainAndLegacyRules(board, factory);
			TestSaveOrder();
			TestZombieAndMechanismIndex(board, templates.transform, cleanup);
			Debug.Log("[E7 PASS] Four occupied layers, duplicate rejection, pot elevation and sorting, recipe-first replacement, legacy terrain and support, sparse wave and zombie IDs, save ordering and both almanac sources.");
		}
		finally
		{
			MixData.data[Main, Pumpkin] = previousRecipe;
			if (wasWater) CreatePlant.ExtraWaterPlantIds.Add(Aquatic);
			else CreatePlant.ExtraWaterPlantIds.Remove(Aquatic);
			for (int i = cleanup.Count - 1; i >= 0; i--) cleanup[i]();
			Object.DestroyImmediate(root);
			GameAPP.theBoardType = originalType;
			GameAPP.theBoardLevel = originalLevel;
			Board.Instance = originalBoard;
			GameAPP.board = originalGameBoard;
			Mouse.Instance = originalMouse;
			CreatePlant.Instance = originalCreator;
			CreateZombie.Instance = originalZombieCreator;
			UnityEngine.Random.state = originalRandom;
		}
	}

	private static void TestLayers(Board board, CreatePlant factory)
	{
		const int col = 2, row = 1;
		board.boxType[col, row] = (int)BoxType.Roof;
		Require(!factory.CheckBox(col, row, Main), "A bare roof rejects an ordinary main plant.");
		board.boxType[col, row] = (int)BoxType.Dirt;
		foreach (int id in new[] { 3, 4, 17 })
			Require(factory.CheckBox(col, row, id), "Dirt retains the nut, mine and spike placement exceptions.");
		board.boxType[col, row] = (int)BoxType.Roof;

		Plant pot = Place(factory, col, row, Pot);
		Require(!factory.CheckBox(col, row, Pot), "Only one pot may occupy a cell.");
		Plant pumpkin = Place(factory, col, row, Pumpkin);
		Plant fly = Place(factory, col, row, Fly);
		Require(factory.CheckBox(col, row, Main), "Pot with both overlays still accepts a main plant.");
		Plant main = Place(factory, col, row, Main);
		Require(Mathf.Approximately(main.shadow.transform.position.y - pot.shadow.transform.position.y, 0.25f),
			"The main plant rests 0.25 world units above the pot.");
		Require(Order(pot) < Order(main) && Order(main) < Order(pumpkin), "A later main plant renders between pot and pumpkin.");
		foreach (int id in new[] { Main, Pot, Pumpkin, Fly })
			Require(!factory.CheckBox(col, row, id), $"Duplicate layer for {id} must be blocked.");
		Require(board.plantArray.Count(x => x != null) == 4, "Exactly four plants share the cell.");

		MixData.data[Main, Pumpkin] = Result;
		Require(!factory.CheckBox(col, row, Pumpkin), "A matching pair must flow into CheckMix.");
		var fused = factory.SetPlant(col, row, Pumpkin);
		Require(fused && fused.GetComponent<Plant>().thePlantType == Result, "SetPlant chooses the registered fusion.");
		Require(!board.plantArray.Contains(main.gameObject) && board.plantArray.Contains(fused)
			&& board.plantArray.Contains(pot.gameObject) && board.plantArray.Contains(fly.gameObject)
			&& board.plantArray.Contains(pumpkin.gameObject) && board.plantArray.Count(x => x != null) == 4,
			"Fusion replaces just the ingredient while preserving all other layers.");
		MixData.data[Main, Pumpkin] = 0;

		// Exercise fusion priority even when the destination overlay slot would otherwise be empty.
		Place(factory, col + 1, row, Main);
		Require(factory.CheckBox(col + 1, row, Pumpkin), "A pumpkin can wrap a ground main.");
		MixData.data[Main, Pumpkin] = Result;
		Require(!factory.CheckBox(col + 1, row, Pumpkin), "A free overlay slot cannot mask a fusion.");
		MixData.data[Main, Pumpkin] = 0;
	}

	private static Plant Place(CreatePlant factory, int col, int row, int id)
	{
		Require(factory.CheckBox(col, row, id), $"Expected available placement for {id} at {col},{row}.");
		var instance = factory.SetPlant(col, row, id);
		Require(instance != null, $"Factory did not place {id}.");
		return instance.GetComponent<Plant>();
	}

	private static int Order(Plant plant) => plant.transform.Find("Body").GetComponent<SpriteRenderer>().sortingOrder;

	private static void TestTerrainAndLegacyRules(Board board, CreatePlant factory)
	{
		const int col = 0, row = 0;
		board.boxType[col, row] = 1;
		CreatePlant.ExtraWaterPlantIds.Remove(Aquatic);
		Require(!factory.IsWaterPlant(Aquatic) && !factory.CheckBox(col,row,Aquatic), "Unregistered water plant requires support.");
		CreatePlant.ExtraWaterPlantIds.Add(Aquatic);
		Require(factory.IsWaterPlant(Aquatic) && factory.CheckBox(col,row,Aquatic), "Dynamic aquatic registration permits bare water.");
		Require(!factory.CheckBox(1,row,Aquatic), "Aquatic plant cannot be planted on plain ground.");
		Require(factory.CheckBox(col,row,12) && !factory.CheckBox(col,row,6), "Lily may occupy water; small puff requires support.");
		var lily = NewChild(board.transform, "Synthetic lily").AddComponent<Plant>();
		lily.isLily = true;
		lily.thePlantType = 12;
		lily.thePlantRow = row;
		lily.thePlantColumn = col;
		int slot = Array.FindIndex(board.plantArray, obj => obj == null);
		board.plantArray[slot] = lily.gameObject;
		Require(factory.CheckBox(col,row,Main) && factory.CheckBox(col,row,6), "Lily supports ordinary plants and small puffs.");
		Require(!factory.CheckBox(col,row,4), "Potato mine remains restricted on water.");
		board.plantArray[slot] = null;
		board.boxType[col,row] = 0;

		var puff = NewChild(board.transform, "Synthetic puff").AddComponent<Plant>();
		puff.thePlantType = 6;
		puff.thePlantRow = row;
		puff.thePlantColumn = col;
		var puffs = new List<int>();
		for (int i = 0; i < 3; i++)
		{
			Require(factory.CheckBox(col,row,6), "Each available small-puff slot is usable.");
			var other = Object.Instantiate(puff.gameObject, board.transform, false);
			int free = Array.FindIndex(board.plantArray, obj => obj == null);
			board.plantArray[free] = other;
			puffs.Add(free);
		}
		Require(!factory.CheckBox(col,row,6), "Small puff capacity remains three.");
		foreach (int free in puffs) board.plantArray[free] = null;

		board.boxType[col,row] = (int)BoxType.Roof;
		Require(!factory.CheckBox(col,row,6), "Small puff cannot occupy an empty roof.");
		board.boxType[col,row] = 0;
		var crater = NewChild(board.transform, "Crater").AddComponent<GridItem>();
		crater.theItemColumn = col;
		crater.theItemRow = row;
		board.griditemArray[0] = crater.gameObject;
		Require(!factory.CheckBox(col,row,Pot) && !factory.CheckBox(col,row,Main) && factory.CheckBox(col,row,Fly),
			"Crater blocks ground-layer placements and allows the floating layer.");
		board.griditemArray[0] = null;
		board.iceRoadX[row] = -20;
		Require(!factory.CheckBox(col,row,Main), "Ice road blocks normal placement.");
		board.iceRoadX[row] = 15;
		GameAPP.theBoardType = 1;
		GameAPP.theBoardLevel = 29;
		Require(!factory.CheckBox(col,row,Main) && factory.CheckBox(col,row,6), "Puff-only challenge preserves its card restriction.");
		GameAPP.theBoardType = GameAPP.theBoardLevel = 0;

		board.isIZ = false;
		puff.thePlantType = 0;
		board.plantArray[slot] = puff.gameObject;
		Require(factory.CheckBox(col,row,256), "Present remains available on an eligible existing plant.");
		puff.thePlantType = 256;
		Require(!factory.CheckBox(col,row,256), "Two gift boxes cannot overlap.");
		board.plantArray[slot] = null;
		board.isIZ = true;
	}

	private static void TestSaveOrder()
	{
		var previous = PlantsInLevel.plant;
		try
		{
			PlantsInLevel.plant = new int[4];
			foreach (int id in new[] { Fly, Main, Pot, Pumpkin, 12 })
				PlantsInLevel.AddPlant(6,2,id);
			int[] records = PlantsInLevel.plant;
			Require(records.Length >= 20 && records[0] == Fly + 1 && records[1] == 6 && records[2] == 2 && records[3] == 0
				&& records[16] == 13 && records[19] == 1, "Expanded saves retain the legacy four-integer encoding.");
			Require(PlantsInLevel.GetRestoreOrder(records).SequenceEqual(new[] { 8,16,4,0,12 }),
				"Scrambled save data restores support before the main plant and overlays in original order.");
		}
		finally { PlantsInLevel.plant = previous; }
	}

	private static void TestZombieAndMechanismIndex(Board board, Transform templates, List<Action> cleanup)
	{
		foreach (int id in new[] { 0,24,44 })
		{
			Require(EvolutionZombieIndex.TryGetZombie(id,out var info) && info.theZombieType == id
				&& !string.IsNullOrWhiteSpace(info.name) && !string.IsNullOrWhiteSpace(info.info),
				$"Almanac must find the exact zombie entry {id}.");
		}
		Require(EvolutionZombieIndex.TryGetDetail("玩法-融合",out var detail) && detail.type == "玩法"
			&& detail.title == "玩法-融合" && !string.IsNullOrWhiteSpace(detail.text), "Mechanism lookup by authored title.");
		Require(!EvolutionZombieIndex.TryGetZombie(-70149,out _) && !EvolutionZombieIndex.TryGetDetail("E7-missing-detail",out _),
			"Unknown almanac keys are handled safely.");

		GameObject template = NewChild(templates,"High zombie");
		template.SetActive(false);
		var shadow = NewChild(template.transform,"Shadow");
		shadow.AddComponent<SpriteRenderer>();
		template.AddComponent<Zombie>().shadow = shadow;
		var preview = NewChild(templates,"High zombie preview");
		var portrait = Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.zero);
		cleanup.Add(() => Object.DestroyImmediate(portrait));
		preview.AddComponent<SpriteRenderer>().sprite = portrait;
		RegisterFixtureAsset(GameAPP.preZombiePrefab,HighZombie,preview,cleanup);
		RegisterFixtureAsset(GameAPP.zombiePrefab,HighZombie,template,cleanup);
		Require(EvolutionZombieIndex.GetRegisteredIds().Contains(HighZombie) && EvolutionZombieIndex.GetPortrait(HighZombie) == portrait,
			"Registered high-ID zombie participates in almanac navigation and preview.");
		var spawner = board.gameObject.AddComponent<CreateZombie>();
		var unit = spawner.SetZombie(0,1,HighZombie);
		Require(unit && unit.GetComponent<Zombie>().theZombieType == HighZombie && board.zombieArray.Contains(unit),
			"High zombie ID spawns into the live board list.");
		var allowed = (SparseAssetMap<bool>)typeof(InitZombieList)
			.GetField("allowZombieTypeSpawn", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
		RegisterFixtureAsset(allowed,HighZombie,true,cleanup);
		Require(allowed[HighZombie], "Wave generation accepts a high zombie ID.");
	}

	private static void RegisterFixtureAsset<T>(SparseAssetMap<T> map, int id, T asset, List<Action> cleanup)
	{
		Require(!map.GetRegisteredIds().Contains(id), "Synthetic ID is reserved for an existing registration: " + id);
		// Remove just this test override on exit, preserving every path registration and other test/player value.
		var overrides = (Dictionary<int,T>)typeof(SparseAssetMap<T>)
			.GetField("values", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(map);
		cleanup.Add(() => overrides.Remove(id));
		map[id] = asset;
	}

	private static GameObject NewChild(Transform parent, string name)
	{
		var child = new GameObject(name);
		child.transform.SetParent(parent,false);
		return child;
	}
}
