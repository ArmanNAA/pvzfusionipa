using UnityEngine;

public class LoseMenuBtn : MonoBehaviour
{
	public bool tryAgain;

	[SerializeField] private int type = -1;

	private Vector3 originPosition;

	private RectTransform rectTransform;

	private bool CanReceivePointer => isActiveAndEnabled && UIModalInput.CanReceive(this)
		&& !EvolutionCardPanel.BlocksLegacyPointer;

	private void Start()
	{
		rectTransform = GetComponent<RectTransform>();
		originPosition = rectTransform.anchoredPosition;
	}

	private void OnMouseEnter()
	{
		if (CanReceivePointer) CursorChange.SetClickCursor();
	}

	private void OnMouseExit()
	{
		rectTransform.anchoredPosition = originPosition;
		CursorChange.SetDefaultCursor();
	}

	private void OnMouseDown()
	{
		if (!CanReceivePointer) return;
		GameAPP.PlaySoundNotPause(28);
		rectTransform.anchoredPosition = new Vector2(originPosition.x + 1f, originPosition.y - 1f);
	}

	private void OnMouseUp()
	{
		OnMouseExit();
		if (CanReceivePointer) Activate();
	}

	internal void Activate()
	{
		int action = type >= 0 ? type : tryAgain ? 1 : 0;
		var garden = HoverGardenManager.Instance;
		if (HoverGardenManager.IsLevel && garden != null)
		{
			switch (action)
			{
				case 0: garden.LeaveRun(); break;
				case 1: garden.RestartRun(); break;
				case 2: garden.RetryCheckpoint(); break;
			}
			return;
		}

		var board = Board.Instance;
		switch (action)
		{
			case 0:
				if (board != null) board.ClearTheBoard();
				UIMgr.EnterMainMenu();
				break;
			case 1:
				UIMgr.RestartCurrentLevel();
				break;
			case 2:
				if (board != null && board.boardTag.isTreasure && TreasureData.difficulty != TreasureDifficulty.Normal)
				{
					GameAPP.PlaySoundNotPause(26);
					InGameText.EnsureToastHost()?.ShowText("非普通神秘只能在主菜单进入", 2f, -400f);
					return;
				}
				if (GameAPP.board != null && GameAPP.theBoardLevel >= 0)
					UIMgr.EnterGame(GameAPP.theBoardType, GameAPP.theBoardLevel);
				break;
		}
	}
}
