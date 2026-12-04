using UnityEngine;

public class PauseMenu_Btn : MonoBehaviour
{
	public int buttonNumber;

	public GameObject thisMenu;

	private Vector3 originPosition;

	private RectTransform rectTransform;

	private void Start()
	{
		rectTransform = GetComponent<RectTransform>();
		originPosition = rectTransform.anchoredPosition;
	}

	private void OnMouseEnter()
	{
		CursorChange.SetClickCursor();
	}

	private void OnMouseExit()
	{
		rectTransform.anchoredPosition = originPosition;
		CursorChange.SetDefaultCursor();
	}

	private void OnMouseDown()
	{
		GameAPP.PlaySoundNotPause(28);
		rectTransform.anchoredPosition = new Vector2(originPosition.x + 1f, originPosition.y - 1f);
	}

	private void OnMouseUp()
	{
		CursorChange.SetDefaultCursor();
		rectTransform.anchoredPosition = originPosition;
		switch (buttonNumber)
		{
		case 1:
			PauseMenuMgr.Instance.checkRestart.SetActive(value: true);
			PauseMenuMgr.Instance.btnQuit.GetComponent<Collider2D>().enabled = false;
			PauseMenuMgr.Instance.btnRestart.GetComponent<Collider2D>().enabled = false;
			break;
		case 2:
			PauseMenuMgr.Instance.checkQuit.SetActive(value: true);
			PauseMenuMgr.Instance.btnQuit.GetComponent<Collider2D>().enabled = false;
			PauseMenuMgr.Instance.btnRestart.GetComponent<Collider2D>().enabled = false;
			break;
		case 4:
			PauseMenuMgr.Instance.checkQuit.SetActive(value: false);
			PauseMenuMgr.Instance.checkRestart.SetActive(value: false);
			PauseMenuMgr.Instance.btnQuit.GetComponent<Collider2D>().enabled = true;
			PauseMenuMgr.Instance.btnRestart.GetComponent<Collider2D>().enabled = true;
			break;
		case 5:
			Board.Instance?.ClearTheBoard();
			Restart();
			break;
		case 6:
			Board.Instance?.ClearTheBoard();
			if (GameAPP.board != null)
			{
				if (Application.isPlaying) Object.Destroy(GameAPP.board);
				else Object.DestroyImmediate(GameAPP.board);
			}
			GameAPP.board = null;
			UIMgr.EnterMainMenu();
			break;
		case 10:
			UIMgr.BackToGame(thisMenu);
			break;
		case 3:
		case 7:
		case 8:
		case 9:
			break;
		}
	}

	private void Restart()
	{
		if (GameAPP.canvasUp != null)
		{
			for (int i = GameAPP.canvasUp.transform.childCount - 1; i >= 0; i--)
			{
				Transform item = GameAPP.canvasUp.transform.GetChild(i);
				if (item != null)
				{
					if (Application.isPlaying) Object.Destroy(item.gameObject);
					else Object.DestroyImmediate(item.gameObject);
				}
			}
		}
		if (GameAPP.canvas != null)
		{
			for (int i = GameAPP.canvas.transform.childCount - 1; i >= 0; i--)
			{
				Transform item2 = GameAPP.canvas.transform.GetChild(i);
				if (item2 != null)
				{
					if (Application.isPlaying) Object.Destroy(item2.gameObject);
					else Object.DestroyImmediate(item2.gameObject);
				}
			}
		}
		var boardObj = GameAPP.board;
		var board = Board.Instance ?? (boardObj != null ? boardObj.GetComponent<Board>() : null);
		if (board != null)
			board.theCurrentSurvivalRound = 1;
		if (boardObj != null)
		{
			if (Application.isPlaying) Object.Destroy(boardObj);
			else Object.DestroyImmediate(boardObj);
		}
		GameAPP.board = null;
		UIMgr.EnterGame(GameAPP.theBoardType, GameAPP.theBoardLevel);
	}
}
