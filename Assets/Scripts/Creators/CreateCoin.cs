using UnityEngine;

public class CreateCoin : MonoBehaviour
{
	public static CreateCoin Instance;

	private void Awake()
	{
		Instance = this;
	}

	public GameObject SetCoin(int theColumn, int theRow, int theCoinType, int theMoveType, Vector3 pos = default(Vector3))
	{
		Board owner = GetComponentInParent<Board>();
		if (owner == null) owner = Board.Instance;
		if (owner == null) return null;

		GameObject gameObject = GameAPP.coinPrefab[theCoinType];
		if (gameObject == null && theCoinType == (int)ItemType.LittleSun)
			gameObject = GameAPP.coinPrefab[(int)ItemType.SmallSun];
		if (gameObject == null) return null;
		var layout = owner.SceneLayout;
		float x = layout != null && theColumn >= 0 && theColumn < layout.Columns
			? layout.CellToWorld(theColumn, 0).x : -4.8f + 1.35f * theColumn;
		float y = layout != null && theRow >= 0 && theRow < layout.Rows
			? layout.CellToWorld(0, theRow).y : 2.3f - (owner.roadNum == 5 ? 1.67f : 1.45f) * theRow;
		Vector3 position = pos != default(Vector3) ? pos : new Vector3(x, y + 1f, -0.1f);
		GameObject gameObject2 = Object.Instantiate(gameObject, position, gameObject.transform.rotation, owner.transform);
		gameObject2.name = gameObject.name;

		owner.theTotalNumOfCoin++;
		Board.TrackInstance(ref owner.coinArray, gameObject2);
		if (!gameObject2.TryGetComponent<Coin>(out var coin))
			coin = gameObject2.AddComponent<Coin>();
		coin.theCoinType = theCoinType;
		coin.theMoveType = theMoveType;
		ApplyUiSortingLayer(gameObject2, 5 * owner.theTotalNumOfCoin);
		return gameObject2;
	}

	internal static void ApplyUiSortingLayer(GameObject coin, int orderOffset)
	{
		if (coin == null) return;
		// SeedBank lives on UI:-100, held plant cursors on UI:1000, modals on UI:31000.
		int baseOrder = 100 + Mathf.Abs(orderOffset) % 700;
		foreach (var group in coin.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>(true))
		{
			group.sortingLayerName = "UI";
			group.sortingOrder = baseOrder;
		}
		foreach (var rend in coin.GetComponentsInChildren<Renderer>(true))
		{
			int sub = rend.sortingOrder >= 0 && rend.sortingOrder < 20
				? rend.sortingOrder
				: (rend is ParticleSystemRenderer ? 4 : 0);
			rend.sortingLayerName = "UI";
			rend.sortingOrder = baseOrder + sub;
		}
	}
}
