using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class SaveMgr : MonoBehaviour
{
	public static int[] plant = new int[1024];

	public static int[] boardData = new int[3];

	public static bool[] travelData = new bool[5];

	[Serializable]
	internal sealed class RoundCheckpoint : Survival
	{
		public int formatVersion;
		public SurvivalData state;
		public SceneType entryScene;
		public Board.SavedJigsaw[] jigsaws;
	}

	private static RoundCheckpoint enteringRound;
	private static int enteringLevel;

	internal static RoundCheckpoint ReadRound(int level) => enteringRound != null && level == enteringLevel
		? enteringRound : EvolutionSaveProfiles.Current.LegacySaves().Load<RoundCheckpoint>($"level{level}.json");

	public static bool ExistSaves(int level)
	{
		if (enteringRound != null && level == enteringLevel)
		{
			plant = enteringRound.plant;
			boardData = enteringRound.boardData;
			travelData = enteringRound.travelData;
			return true;
		}
		var saves = SaveInfo.Instance;
		if (saves == null) return false;
		saves.LoadSurvivalData(level);
		return boardData[0] == 1;
	}

	public static void ClearBoard(int level)
	{
		boardData = new int[3];
		travelData = new bool[5];
		ClearPlant();
		var saves = SaveInfo.Instance;
		if (saves != null) saves.TrySaveLegacySurvivalData(level, preservePrevious: false);
	}

	public static void SaveBoard(int level)
	{
		if (Board.Instance != null && SaveInfo.Instance != null) CaptureAndSaveRound(Board.Instance, level);
	}

	internal static void EnterNextTravelBoard(Board board)
	{
		// Entry is synchronous. Use the same snapshot for the next board even when the
		// disk write fails or the previous file must be recovered on a later launch.
		int level = GameAPP.theBoardLevel;
		enteringLevel = level;
		enteringRound = CaptureAndSaveRound(board, level);
		try { UIMgr.EnterTravelGame(GameAPP.theBoardType, level, board.theCurrentSurvivalRound); }
		finally { enteringRound = null; }
	}

	private static RoundCheckpoint CaptureAndSaveRound(Board board, int level)
	{
		boardData[0] = 1;
		boardData[1] = board.theSun;
		boardData[2] = Mathf.Max(1, board.theCurrentSurvivalRound);
		travelData = GameAPP.unlocked != null ? (bool[])GameAPP.unlocked.Clone() : new bool[5];
		SavePlants(level);
		var field = SaveBoardData.Capture(board);
		var checkpoint = new RoundCheckpoint
		{
			formatVersion = 1,
			plant = plant,
			boardData = boardData,
			travelData = travelData,
			entryScene = board.nextTravelScene ?? field.sceneType,
			jigsaws = board.CaptureJigsaws(),
			state = new SurvivalData
			{
				version = TravelMgr.RoundSaveVersion,
				boardData = field,
				travelData = board.isTravel ? TravelMgr.Instance?.data : null
			}
		};
		if (EvolutionSaveProfiles.Current.LegacySaves().TrySave($"level{level}.json", checkpoint))
			Debug.Log("关卡已保存");
		return checkpoint;
	}

	public static SurvivalData loadedSurvivalData;

	public static void LoadBoard(int level)
	{
		var board = Board.Instance;
		if (board == null || !ExistSaves(level)) return;
		GameAPP.unlocked = (bool[])travelData.Clone();
		var checkpoint = board.entryTravelCheckpoint ?? ReadRound(level);
		if (checkpoint.formatVersion == 1 && checkpoint.state?.boardData != null)
		{
			board.RestoreJigsaws(checkpoint.jigsaws);
			RestoreCustomTravelBoard(board, checkpoint.state);
			ClampRestoredTravel2Round(board, level);
			return;
		}
		LoadPlant(level);
		board.theSun = boardData[1];
		board.theCurrentSurvivalRound = Mathf.Max(1, boardData[2]);
		ClampRestoredTravel2Round(board, level);
	}

	private static void ClampRestoredTravel2Round(Board board, int level)
	{
		if (GameAPP.theBoardType == (int)LevelType.Survival && level == (int)SurvivalLevel.Travel2)
			board.theCurrentSurvivalRound = Mathf.Min(21, board.theCurrentSurvivalRound);
	}

	public static void LoadBoard(int level, int id)
	{
		var data = SaveInfo.Instance != null ? SaveInfo.Instance.GetSurvivalData(level, id) : null;
		loadedSurvivalData = data;
		var board = Board.Instance;
		if (data != null && board != null)
		{
			if (data.boardData != null)
			{
				RestoreBoardState(board, data.boardData);
				board.theWave = Mathf.Max(0, data.boardData.theWave);
				ClampRestoredTravel2Round(board, level);
			}
			var savedPlants = (data.plants != null && data.plants.Count > 0)
				? data.plants
				: data.boardData?.plants;
			if (CreatePlant.Instance != null)
			{
				foreach (var (saved, _) in GetPlantsInRestoreOrder(board, savedPlants))
					saved.SetPlant();
			}
			return;
		}
		if (id < 0)
			LoadBoard(level);
	}

	internal static void RestoreCustomTravelBoard(Board board, SurvivalData checkpoint)
	{
		if (board == null || checkpoint?.boardData == null) return;
		var state = checkpoint.boardData;
		RestoreBoardState(board, state);
		var plants = checkpoint.plants?.Count > 0 ? checkpoint.plants : state.plants;
		var factory = CreatePlant.Instance;
		if (factory == null) return;

		bool sameTerrain = (board.SceneLayout?.Type ?? board.sceneType) == state.sceneType;
		var supports = new HashSet<(int column, int row)>();
		foreach (var (saved, layer) in GetPlantsInRestoreOrder(board, plants))
		{
			if (sameTerrain)
			{
				var restoredPlant = saved.SetPlant();
				if (checkpoint.travelData != null)
					TravelMgr.Instance?.ApplyTravelPlantRules(restoredPlant, preserveSavedHealth: saved.thePlantHealth > 0);
				continue;
			}

			int column = saved.thePlantColumn, row = saved.thePlantRow;
			int type = (int)saved.thePlantType;
			var cell = (column, row);
			var terrain = (BoxType)board.boxType[column, row];
			if (layer == 1 && !supports.Contains(cell) && !factory.IsWaterPlant(type))
			{
				int support = terrain == BoxType.Roof ? (int)MixData.PlantType.Pot
					: terrain == BoxType.Water && !factory.OnHardLand(type) ? (int)MixData.PlantType.LilyPad : -1;
				if (support >= 0 && factory.SetPlant(column, row, support) != null) supports.Add(cell);
			}
			var restored = factory.SetPlant(column, row, type, allowSpecialSeed: true);
			if (restored == null || !restored.TryGetComponent<Plant>(out var plant)) continue;
			if (layer == 0) supports.Add(cell);
			saved.LoadData(plant);
			if (checkpoint.travelData != null)
				TravelMgr.Instance?.ApplyTravelPlantRules(plant, preserveSavedHealth: saved.thePlantHealth > 0);
		}
	}

	private static void RestoreBoardState(Board board, SaveBoardData state)
	{
		board.theSun = state.theBoardSun;
		board.theMoney = state.theBoardMoney;
		board.thePoints = state.theBoardPoints;
		board.theCurrentSurvivalRound = Mathf.Max(1, state.theCurrentSurvivalRound);
		board.goldFlagSerial = state.goldFlagSerial;
		board.goldLeaderSeenSerial = state.goldLeaderSeenSerial;
		board.goldNormalTarget = state.goldNormalTarget;
		board.goldSpTarget = state.goldSpTarget;
		board.goldNormalConsumedSerial = state.goldNormalConsumedSerial;
		board.goldSpConsumedSerial = state.goldSpConsumedSerial;
		if (state.boardStatistics != null)
		{
			// The checkpoint may still be used by the save menu or a retry.
			var statistics = JsonUtility.FromJson<BoardStatistics>(JsonUtility.ToJson(state.boardStatistics));
			statistics.Repair(board);
			board.boardStatistics = statistics;
		}
	}

	private static IEnumerable<(SavePlantData plant, int layer)> GetPlantsInRestoreOrder(
		Board board, List<SavePlantData> plants)
	{
		if (plants == null || board.boxType == null) return Enumerable.Empty<(SavePlantData, int)>();

		int columns = board.boxType.GetLength(0);
		int rows = Mathf.Min(board.roadNum, board.boxType.GetLength(1));
		var candidates = new List<(SavePlantData plant, int layer)>();
		foreach (var saved in plants)
		{
			if (saved == null || saved.thePlantColumn < 0 || saved.thePlantColumn >= columns
				|| saved.thePlantRow < 0 || saved.thePlantRow >= rows) continue;
			int type = (int)saved.thePlantType;
			var prefab = GameAPP.plantPrefab[type];
			if (prefab == null || !prefab.TryGetComponent<Plant>(out var plant)) continue;
			var flags = CreatePlant.GetLayerFlags(type, plant);
			int layer = flags.isPot || flags.isLily ? 0 : flags.isFly || flags.isPumpkin ? 2 : 1;
			candidates.Add((saved, layer));
		}

		return candidates.OrderBy(candidate => candidate.layer);
	}

	public static void LoadBoard(AdvantureLevel level, int id = -1) => LoadBoard((int)level, id);

	private static void SavePlants(int level)
	{
		ClearPlant();
		GameObject[] plantArray = Board.Instance.plantArray;
		foreach (GameObject gameObject in plantArray)
		{
			if (gameObject != null && gameObject.TryGetComponent<Plant>(out var component))
				PlantsInLevel.AddPlant(ref plant, component.thePlantColumn, component.thePlantRow, component.thePlantType);
		}
	}

	private static void LoadPlant(int level)
	{
		var factory = CreatePlant.Instance;
		var board = Board.Instance;
		if (factory == null || board == null || board.boxType == null) return;
		int rows = Mathf.Min(board.roadNum, board.boxType.GetLength(1));
		var supported = new HashSet<(int, int)>();
		foreach (int slot in PlantsInLevel.GetRestoreOrder(plant))
		{
			int type = plant[slot] - 1;
			int column = plant[slot + 1];
			int row = plant[slot + 2];
			if (column < 0 || column >= board.boxType.GetLength(0) || row < 0 || row >= rows)
				continue;
			var prefab = GameAPP.plantPrefab[type];
			if (prefab == null || !prefab.TryGetComponent<Plant>(out var savedPlant))
				continue;

			var flags = CreatePlant.GetLayerFlags(type, savedPlant);
			if (board.boxType[column, row] == 1)
			{
				if (factory.OnHardLand(type) && !flags.isFly) continue;
				// Survival maps can change between rounds. Give ordinary land plants
				// their legacy lily support, but do not invent one for a floating overlay.
				if (!flags.isPumpkin && !flags.isFly && !flags.isPot && !flags.isLily &&
					!factory.IsWaterPlant(type) && supported.Add((column, row)))
					factory.SetPlant(column, row, 12);
			}
			var restored = factory.SetPlant(column, row, type, isFreeSet: factory.SpecialPlant(type));
			if (restored != null && flags.isLily)
				supported.Add((column, row));
		}
	}

	private static void ClearPlant()
	{
		Array.Clear(plant, 0, plant.Length);
	}
}
