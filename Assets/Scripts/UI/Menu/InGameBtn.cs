using UnityEngine;
using UnityEngine.UI;

public class InGameBtn : MonoBehaviour
{
	public Sprite highLightSprite;

	public int buttonNumber;

	public GameObject thisMenu;

	private Sprite originSprite;

	private Image image;

	private Vector3 originPosition;

	private RectTransform rectTransform;

	private bool CanReceiveInput() =>
		isActiveAndEnabled && UIModalInput.CanReceive(this) && !EvolutionCardPanel.BlocksLegacyPointer;

	private void Start()
	{
		rectTransform = GetComponent<RectTransform>();
		originPosition = rectTransform.anchoredPosition;
		image = GetComponent<Image>();
		originSprite = image.sprite;
	}

	private void OnMouseEnter()
	{
		if (!CanReceiveInput()) return;
		image.sprite = highLightSprite;
		CursorChange.SetClickCursor();
	}

	private void OnMouseExit()
	{
		image.sprite = originSprite;
		if (buttonNumber != 3 && buttonNumber != 1)
		{
			rectTransform.anchoredPosition = originPosition;
		}
		CursorChange.SetDefaultCursor();
	}

	private void OnMouseDown()
	{
		if (!CanReceiveInput()) return;
		if (buttonNumber == 0 || buttonNumber == 3 || buttonNumber == 1)
		{
			GameAPP.PlaySound(28);
		}
		else
		{
			GameAPP.PlaySound(19);
		}
		if (buttonNumber != 3 && buttonNumber != 1)
		{
			rectTransform.anchoredPosition = new Vector2(originPosition.x + 1f, originPosition.y - 1f);
		}
	}

	private void Update()
	{
		if (GameAPP.theGameStatus == 0 && buttonNumber == 3 && Input.GetKeyDown(KeyCode.Alpha3) && CanReceiveInput())
		{
			SpeedTrigger();
		}
	}

	private void SpeedTrigger()
	{
		if (Time.timeScale != 0.2f)
		{
			Time.timeScale = 0.2f;
		}
		else
		{
			Time.timeScale = GameAPP.gameSpeed;
		}
	}

	private void GetLastCards()
	{
		var grid = transform.parent != null ? transform.parent.Find("Grid") : null;
		foreach (GameAPP.LastCards lastCard in GameAPP.lastCards)
		{
			if (EvolutionCardIndex.IsRegistered(lastCard.theSeedType))
				InGameUIMgr.Instance?.TrySelectEvolutionCard(lastCard.theSeedType);
			else if (grid != null)
				GetAllCard(grid.gameObject, lastCard.theSeedType, lastCard.isExtra);
		}
	}

	private void SelectUniqueCard(CardUI card, int theSeedType, bool isExtra)
	{
		if (card.theSeedType == theSeedType && card.isExtra == isExtra)
		{
			card.thisUI.AddCardToBank(card.gameObject);
		}
	}

	private void GetAllCard(GameObject obj, int theSeedType, bool isExtra)
	{
		if (obj.TryGetComponent<CardUI>(out var component))
		{
			SelectUniqueCard(component, theSeedType, isExtra);
		}
		else
		{
			if (obj.transform.childCount <= 0)
			{
				return;
			}
			foreach (Transform item in obj.transform)
			{
				GetAllCard(item.gameObject, theSeedType, isExtra);
			}
		}
	}

	private void OnMouseUpAsButton()
	{
		if (buttonNumber != 3 && buttonNumber != 1 && rectTransform != null)
			rectTransform.anchoredPosition = originPosition;
		if (!CanReceiveInput()) return;

		CursorChange.SetDefaultCursor();
		bool inGame = GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame;
		switch (buttonNumber)
		{
		case 0:
			var board = Board.Instance;
			if (board == null) return;
			if (board.isIZ)
			{
				if (inGame) GetComponentInParent<IZEMgr>()?.PauseGame();
			}
			else
			{
				Object.Destroy(board.gameObject);
				UIMgr.EnterMainMenu();
			}
			break;
		case 1:
			if (inGame) InGameUIMgr.Instance?.PauseGame();
			break;
		case 2:
			GetLastCards();
			break;
		case 3:
			if (inGame) SpeedTrigger();
			break;
		}
	}

	private void ShowCards()
	{
		if (!CanReceiveInput() || transform.parent == null) return;
		var gridTr = transform.parent.Find("Grid");
		if (gridTr == null) return;
		bool next = !gridTr.gameObject.activeSelf;
		gridTr.gameObject.SetActive(next);
		if (InGameUIMgr.Instance != null) Time.timeScale = next ? 0f : GameAPP.gameSpeed;
		GameAPP.PlaySound(19);
	}
}
