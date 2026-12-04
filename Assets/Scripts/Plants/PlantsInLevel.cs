using System.Collections.Generic;
using UnityEngine;

public class PlantsInLevel : MonoBehaviour
{
	public static int[] plant = new int[1024];

	public static int[] boardData = new int[3];

	public static int maxRound = 0;

	public static int wave;

	public static void ClearBoard()
	{
		wave = 0;
		for (int i = 0; i < boardData.Length; i++)
		{
			boardData[i] = 0;
		}
		ClearPlant();
	}

	public static void SaveBoard()
	{
		boardData[0] = 1;
		boardData[1] = Board.Instance.theSun;
		boardData[2] = Board.Instance.theCurrentSurvivalRound;
		wave = Board.Instance.theWave;
		if (maxRound < boardData[2] - 1)
		{
			maxRound = boardData[2] - 1;
		}
		SavePlants();
	}

	public static bool LoadBoard()
	{
		if (boardData[0] == 0)
		{
			return false;
		}
		if (boardData[0] == 1)
		{
			LoadPlant();
			Board.Instance.theSun = boardData[1];
			Board.Instance.theCurrentSurvivalRound = Mathf.Max(1, boardData[2]);
			Board.Instance.theWave = Mathf.Max(0, wave);
			return true;
		}
		Debug.LogError("boardData error");
		return false;
	}

	public static void SavePlants()
	{
		ClearPlant();
		GameObject[] plantArray = Board.Instance.plantArray;
		foreach (GameObject gameObject in plantArray)
		{
			if (gameObject != null && gameObject.TryGetComponent<Plant>(out var component))
				AddPlant(component.thePlantColumn, component.thePlantRow, component.thePlantType);
		}
	}

	public static void AddPlant(int theColumn, int theRow, int thePlantType)
	{
		AddPlant(ref plant, theColumn, theRow, thePlantType);
	}

	internal static void AddPlant(ref int[] records, int column, int row, int type)
	{
		int slot = 0;
		while (slot + 3 < records.Length && records[slot] != 0)
			slot += 4;
		if (slot + 3 >= records.Length)
			System.Array.Resize(ref records, System.Math.Max(slot + 4, checked(slot * 2)));
		records[slot] = unchecked(type + 1);
		records[slot + 1] = column;
		records[slot + 2] = row;
		records[slot + 3] = type == 12 ? 1 : 0;
	}

	// Board slots are reused, so a saved occupant can appear before its support.
	public static List<int> GetRestoreOrder(int[] records)
	{
		var supports = new List<int>();
		var mainPlants = new List<int>();
		var overlays = new List<int>();
		for (int i = 0; i + 3 < records.Length; i += 4)
		{
			if (records[i] == 0) continue;
			GameObject prefab = GameAPP.plantPrefab[records[i] - 1];
			Plant plant = prefab == null ? null : prefab.GetComponent<Plant>();
			var layers = plant != null ? CreatePlant.GetLayerFlags(records[i] - 1, plant) : default;
			if (records[i + 3] == 1 || layers.isPot || layers.isLily)
				supports.Add(i);
			else if (layers.isPumpkin || layers.isFly)
				overlays.Add(i);
			else
				mainPlants.Add(i);
		}
		supports.AddRange(mainPlants);
		supports.AddRange(overlays);
		return supports;
	}

	public static void LoadPlant()
	{
		var board = Board.Instance;
		if (board == null || board.createPlant == null || board.boxType == null) return;

		int columns = board.boxType.GetLength(0);
		int rows = Mathf.Min(board.roadNum, board.boxType.GetLength(1));
		foreach (int slot in GetRestoreOrder(plant))
		{
			int type = plant[slot] - 1;
			int column = plant[slot + 1];
			int row = plant[slot + 2];
			if (column < 0 || column >= columns || row < 0 || row >= rows)
				continue;

			var prefab = GameAPP.plantPrefab[type];
			if (prefab != null && prefab.TryGetComponent<Plant>(out _))
				board.createPlant.SetPlant(column, row, type, isFreeSet: true);
		}
	}

	public static void ClearPlant()
	{
		for (int i = 0; i < plant.Length; i++)
		{
			plant[i] = 0;
		}
	}
}
