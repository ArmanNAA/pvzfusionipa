using UnityEngine;

public class BrainMgr : MonoBehaviour
{
	public GameObject[] brains = new GameObject[6];

	private Board board;

	public int winRoad = -1;

	public int loseRoadNum;

	public static void EnsurePuzzleBrains(Board board)
	{
		if (board == null || board.SceneLayout == null || board.GetComponentInChildren<BrainMgr>() != null)
			return;
		var source = Resources.Load<GameObject>("background/backgroundIZE");
		var sample = source != null ? source.GetComponentInChildren<IZEBrains>(true) : null;
		if (sample == null) return;

		var holder = new GameObject("Brains");
		holder.transform.SetParent(board.transform, false);
		var manager = holder.AddComponent<BrainMgr>();
		manager.board = board;
		manager.brains = new GameObject[board.roadNum];
		for (int row = 0; row < board.roadNum; row++)
		{
			var brain = Instantiate(sample, holder.transform);
			brain.theRow = row;
			brain.transform.position = board.SceneLayout.CellToWorld(0, row) + new Vector2(-1.1f, .3f);
			manager.brains[row] = brain.gameObject;
		}
	}

	private void Start()
	{
		if (board == null) board = GetComponentInParent<Board>();
	}

	private void Update()
	{
		if (board == null) return;
		if (loseRoadNum == board.roadNum - 1 && board.isAutoEve && !EveManager.ControlsRounds(board))
		{
			loseRoadNum = 0;
			Invoke("Restart", 3f);
		}
		GameObject[] array = brains;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] != null)
			{
				return;
			}
		}
		if (!board.isEveStarted && !board.over)
		{
			board.over = true;
			Victory();
		}
		Object.Destroy(base.gameObject);
	}

	private void Victory()
	{
		var position = transform.position + Vector3.up;
		var camera = Camera.main;
		if (camera != null)
		{
			var viewport = camera.WorldToViewportPoint(position);
			viewport.x = Mathf.Clamp(viewport.x, 0.2f, 0.8f);
			viewport.y = Mathf.Clamp(viewport.y, 0.2f, 0.8f);
			position = camera.ViewportToWorldPoint(viewport);
		}
		var prize = Lawnf.SetAward(board, position);
		if (prize != null) prize.gameObject.name = "TrophyPrefab";
	}

	private void Restart()
	{
		if (board == null || GameAPP.board != board.gameObject) return;
		if (GameAPP.canvasUp != null)
		{
			foreach (Transform item in GameAPP.canvasUp.transform)
			{
				if (item != null) Object.Destroy(item.gameObject);
			}
		}
		Object.Destroy(GameObject.Find("InGameUIIZE"));
		Object.Destroy(board.gameObject);
		GameAPP.board = null;
		UIMgr.EVEAuto(winRoad);
	}
}
