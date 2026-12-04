using UnityEngine;

public class IceRoad : MonoBehaviour
{
	public int theRow;
	public LineRenderer r;
	public float x;
	public float roadStartX = 10f;
	public float fadeTimer;
	public bool active;

	public int theIceRoadRow;

	public void PositionUpdate()
	{
		int row = r != null && theRow >= 0 ? theRow : theIceRoadRow;
		var board = Board.Instance;
		bool hasLaneState = board != null && board.iceRoadX != null && board.iceRoadFadeTime != null &&
			row >= 0 && row < board.iceRoadX.Length && row < board.iceRoadFadeTime.Length;
		if (hasLaneState)
		{
			fadeTimer = board.iceRoadFadeTime[row];
			x = fadeTimer > 0f ? board.iceRoadX[row] : roadStartX;
		}
		active = fadeTimer > 0f;

		if (r == null)
		{
			if (transform.childCount > 0)
			{
				Transform cap = transform.GetChild(0);
				Vector3 capPosition = cap.position;
				capPosition.x = hasLaneState ? board.iceRoadX[row] : x;
				cap.position = capPosition;
			}
			return;
		}

		float y = Mouse.Instance != null ? Mouse.Instance.GetLandY(x, row) + 0.5f : transform.position.y;
		transform.position = new Vector3(x, y, transform.position.z);
		if (r.positionCount >= 2)
		{
			r.SetPosition(0, new Vector3(roadStartX, y, 0f));
			r.SetPosition(1, transform.position);
		}
	}

	private void Update()
	{
		if (GameAPP.theGameStatus != 0)
		{
			return;
		}

		int row = r != null && theRow >= 0 ? theRow : theIceRoadRow;
		var timers = Board.Instance != null ? Board.Instance.iceRoadFadeTime : null;
		if ((timers == null || row < 0 || row >= timers.Length) && fadeTimer > 0f)
		{
			fadeTimer -= Time.deltaTime;
			if (fadeTimer <= 0f)
			{
				x = roadStartX;
			}
		}
		PositionUpdate();
	}
}
