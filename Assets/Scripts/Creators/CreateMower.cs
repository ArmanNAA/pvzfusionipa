using UnityEngine;

public class CreateMower : MonoBehaviour
{
	public void SetMower(int[] roadtype)
	{
		var lawn = GetComponent<Board>();
		if (roadtype == null || lawn == null)
			return;
		for (int row = 0; row < Mathf.Min(roadtype.Length, lawn.roadNum); row++)
		{
			int terrain = roadtype[row];
			if (terrain < 0)
				continue;
			var type = terrain switch
			{
				1 => MowerType.PoolMower,
				2 => MowerType.Cleaner,
				4 => MowerType.SolarMower,
				5 => MowerType.LunarMower,
				_ => IsRoofLane(lawn, row) ? MowerType.Cleaner : MowerType.LawnMower
			};
			SpawnMower(type, row);
		}
	}

	public Mower SpawnMower(MowerType type, int row)
	{
		var lawn = GetComponent<Board>();
		if (lawn == null || row < 0 || row >= lawn.roadNum)
			return null;
		foreach (var existing in lawn.mowerArray)
		{
			if (existing != null && existing.TryGetComponent<Mower>(out var mowerOnLane) && mowerOnLane.theMowerRow == row)
				return mowerOnLane;
		}

		string path = type switch
		{
			MowerType.PoolMower => "Mower/pool/PoolCleanerPrefab",
			MowerType.Cleaner => "Mower/cleaner/CleanerPrefab",
			MowerType.SolarMower => "Mower/solarmower/SolarMower",
			MowerType.LunarMower => "Mower/solarmower/lunarmower/LunarMower",
			_ => "Mower/lawn/LawnMower"
		};
		var prefab = Resources.Load<GameObject>(path);
		if (prefab == null)
			return null;

		float y = lawn.roadNum == 5 ? 1.9f - 1.7f * row : 2.2f - 1.45f * row;
		float x = lawn.SceneLayout?.Bounds.xMin - 1f ?? -6.6f;
		if (lawn.SceneLayout != null) y = lawn.SceneLayout.HeightAtX(row, x) - 0.4f;
		var instance = Instantiate(prefab, new Vector3(x, y, 0f), Quaternion.identity, lawn.transform);
		instance.name = prefab.name;
		var mower = instance.GetComponent<Mower>();
		if (mower == null)
			mower = instance.AddComponent<Mower>();
		mower.Bind(lawn, type, row);
		Board.TrackInstance(ref lawn.mowerArray, instance);

		var local = instance.transform.localPosition;
		if (lawn.SceneLayout == null)
		{
			local.x = 3f; // InitBoard animates the legacy mower into position.
			instance.transform.localPosition = local;
		}
		foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
			if (renderer.name != "Shadow")
				renderer.sortingLayerName = $"mower{lawn.VisualRow(row)}";
		return mower;
	}

	private static bool IsRoofLane(Board lawn, int row)
	{
		for (int col = 0; col < lawn.boxType.GetLength(0); col++)
		{
			int tile = lawn.boxType[col, row];
			if (tile == (int)BoxType.Roof || (lawn.SceneLayout == null && tile == 2))
				return true;
		}
		return false;
	}

    public Mower SetMower(int row, MowerType type) => SpawnMower(type, row);

    public void SetMowers(int[] roadtype) => SetMower(roadtype);

    public void CreateMowers() { var b = GetComponent<Board>(); if (b != null) SetMower(b.roadType); }


    private void SetTransform(Mower theMower, int theRow)
    {
        if (theMower == null) return;
        var lawn = GetComponent<Board>();
        if (lawn == null) lawn = Board.Instance;
        var layout = lawn != null ? lawn.SceneLayout : null;
        float x = layout != null ? layout.Bounds.xMin - 1f : -6.6f;
        float y = Mouse.Instance != null ? Mouse.Instance.GetLandY(x, theRow) : (lawn != null && lawn.roadNum == 5 ? 1.9f - 1.7f * theRow : 2.2f - 1.45f * theRow);
        theMower.transform.position = new Vector3(x, y, 0f);
        if (layout == null)
        {
            var local = theMower.transform.localPosition;
            local.x = 3f;
            theMower.transform.localPosition = local;
        }
    }
}

