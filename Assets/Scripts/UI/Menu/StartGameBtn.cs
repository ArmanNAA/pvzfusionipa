using UnityEngine;
using UnityEngine.UI;

public class StartGameBtn : MonoBehaviour
{
	public Sprite highLightSprite;

	private Sprite originSprite;

	private Image image;

	private Vector3 originPosition;

	private RectTransform rectTransform;

	private bool clicked;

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
		base.transform.GetChild(2).gameObject.SetActive(value: true);
		CursorChange.SetClickCursor();
	}

	private void OnMouseExit()
	{
		rectTransform.anchoredPosition = originPosition;
		base.transform.GetChild(2).gameObject.SetActive(value: false);
		CursorChange.SetDefaultCursor();
	}

	private void OnMouseDown()
	{
		if (!CanReceiveInput())
			return;
		GameAPP.PlaySound(19);
		rectTransform.anchoredPosition = new Vector2(originPosition.x + 1f, originPosition.y - 1f);
	}

	private void OnMouseUp()
	{
		if (rectTransform != null) rectTransform.anchoredPosition = originPosition;
		if (clicked || !CanReceiveInput() || GameAPP.theGameStatus != (int)GameAPP.GameStatus.Selecting)
			return;

		var hud = InGameUIMgr.Instance;
		var init = InitBoard.Instance;
		if (hud == null || init == null || hud.cardOnBank == null) return;

		GameAPP.lastCards.Clear();
		GameObject[] cardOnBank = hud.cardOnBank;
		foreach (GameObject gameObject in cardOnBank)
		{
			if (gameObject != null && gameObject.TryGetComponent<CardUI>(out var component))
			{
				if (component.theSeedType != 256)
				{
					GameAPP.LastCards lastCards = default(GameAPP.LastCards);
					lastCards.theSeedType = component.theSeedType;
					lastCards.isExtra = component.isExtra;
					GameAPP.LastCards item = lastCards;
					GameAPP.lastCards.Add(item);
				}
			}
		}
		clicked = true;
		CursorChange.SetDefaultCursor();
		init.RemoveUI();
	}
}
