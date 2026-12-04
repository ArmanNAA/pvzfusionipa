using UnityEngine;
using UnityEngine.UI;

public class Advanture_Btn : MonoBehaviour
{
	public Sprite highLightSprite;

	public int levelType;

	public int buttonNumber;

	public GameObject thisMenu;

	public ClgLevelMgr levelCtrl;

	private Sprite originSprite;

	private Image image;

	private Vector3 originPosition;

	private RectTransform rectTransform;

	private void Start()
	{
		if (base.name == "Window")
		{
			rectTransform = base.transform.parent.gameObject.GetComponent<RectTransform>();
		}
		else
		{
			rectTransform = GetComponent<RectTransform>();
		}
		originPosition = rectTransform.anchoredPosition;
		image = GetComponent<Image>();
		originSprite = image.sprite;
		if (buttonNumber > 0 && (
			(levelType == (int)LevelType.Advanture && !CheckAdv.CanEnter(buttonNumber))
			|| (levelType == (int)LevelType.NewAdvanture && !CheckNewAdv.CanEnter(buttonNumber))
			|| (levelType == (int)LevelType.StarAdvanture && !CheckAdv2.CanEnter(buttonNumber))))
		{
			var slotObj = base.name == "Window" && transform.parent != null ? transform.parent.gameObject : gameObject;
			slotObj.SetActive(false);
			return;
		}
		CheckTropy();
	}

	private void OnMouseEnter()
	{
		if (!enabled || !UIModalInput.CanReceive(this)) return;
		if (image != null && highLightSprite != null) image.sprite = highLightSprite;
		CursorChange.SetClickCursor();
	}

	private void OnMouseExit()
	{
		if (image != null) image.sprite = originSprite;
		if (rectTransform != null) rectTransform.anchoredPosition = originPosition;
		CursorChange.SetDefaultCursor();
	}

	private void OnMouseDown()
	{
		if (!enabled || !UIModalInput.CanReceive(this)) return;
		GameAPP.PlaySound(29);
		if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
		if (rectTransform != null)
			rectTransform.anchoredPosition = new Vector2(originPosition.x + 1f, originPosition.y - 1f);
		CursorChange.SetClickCursor();
	}

	private void OnMouseUp()
	{
		if (!enabled || !UIModalInput.CanReceive(this)) return;
		if (rectTransform != null) rectTransform.anchoredPosition = originPosition;
		switch (buttonNumber)
		{
		case -1:
			CursorChange.SetDefaultCursor();
			var parentMenu = GetComponentInParent<BaseMenu>();
			if (parentMenu != null) parentMenu.PopMenu();
			else UIMgr.EnterMainMenu();
			break;
		case -3:
			if (levelCtrl != null && levelCtrl.currentPage > 0)
			{
				levelCtrl.ChangePage(levelCtrl.currentPage - 1);
			}
			break;
		case -2:
			if (levelCtrl != null && levelCtrl.currentPage < levelCtrl.transform.childCount - 1)
			{
				levelCtrl.ChangePage(levelCtrl.currentPage + 1);
			}
			break;
		default:
			CursorChange.SetDefaultCursor();
			if (levelType == (int)LevelType.Advanture && !CheckAdv.CanEnter(buttonNumber)) return;
			if (levelType == (int)LevelType.NewAdvanture && !CheckNewAdv.CanEnter(buttonNumber)) return;
			if (levelType == (int)LevelType.StarAdvanture && !CheckAdv2.CanEnter(buttonNumber)) return;
			if (levelType == (int)LevelType.TowerLevel && !TowerWindowCheck.IsUnlocked(buttonNumber)) return;
			var owner = GetComponentInParent<BaseMenu>();
			UIMgr.EnterGame(levelType, buttonNumber, owner != null ? owner.gameObject : null);
			break;
		}
	}

	private void CheckTropy()
	{
		if (transform.childCount <= 1 || buttonNumber <= 0) return;
		transform.GetChild(1).gameObject.SetActive(UIMgr.IsLevelComplete(levelType, buttonNumber));
	}
}
