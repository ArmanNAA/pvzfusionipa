using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IZECard : MonoBehaviour
{
	public int theZombieType;

	public int theZombieCost = 100;

	private Slider slider;
	private int portraitType = int.MinValue;

	public bool isPickUp;
	public bool isMindControlled { get; private set; }
	public System.Action<Zombie> onSetZombie;

	internal void SetZombieType(ZombieType type)
	{
		theZombieType = (int)type;
		RefreshPortrait();
	}

	private void RefreshPortrait()
	{
		portraitType = theZombieType;
		var icon = transform.Find("Icon")?.GetComponent<Image>();
		if (icon == null) return;
		var portrait = GameAPP.resourcesManager?.GetZombieSprite((ZombieType)theZombieType)
			?? Round17MenuBindings.GetZombiePortrait(theZombieType)
			?? EvolutionZombieIndex.GetPortrait(theZombieType);
		if (portrait != null)
		{
			icon.sprite = portrait;
			icon.preserveAspect = true;
		}
	}

	internal void ConfigureMindControlReward(ZombieType type)
	{
		SetZombieType(type);
		theZombieCost = 0;
		isMindControlled = true;
		// The pickup shares the authored card's collider in world space.
		transform.localScale = Vector3.one * 0.0075f;
		if (!TryGetComponent<Canvas>(out var canvas)) canvas = gameObject.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.WorldSpace;
		canvas.sortingLayerName = "up";
		canvas.sortingOrder = 29999;
	}

	internal void Die()
	{
		gameObject.SetActive(false);
		Destroy(gameObject);
	}

	private void Start()
	{
		if (!isMindControlled && theZombieType <= 20 && theZombieType >= 14 && GameAPP.theBoardLevel <= 12)
		{
			var parent = transform.parent;
			bool destroyCard = parent == null || GetComponentInParent<InGameUI_IZ>() != null;
			Object.Destroy(destroyCard ? gameObject : parent.gameObject);
			return;
		}
		if (portraitType != theZombieType) RefreshPortrait();
	}

	private void OnMouseEnter()
	{
		if (GameAPP.board != null && GameAPP.board.TryGetComponent<Mouse>(out var mouse)
			&& mouse.theItemOnMouse == null)
		{
			CursorChange.SetClickCursor();
		}
	}

	private void OnMouseExit()
	{
		CursorChange.SetDefaultCursor();
	}

	public void PickUp()
	{
		base.transform.GetChild(2).gameObject.SetActive(value: true);
		isPickUp = true;
	}

	public void PutDown()
	{
		base.transform.GetChild(2).gameObject.SetActive(value: false);
		isPickUp = false;
	}

	private void Update()
	{
		if (portraitType != theZombieType) RefreshPortrait();
		if (GameAPP.board != null && GameAPP.board.GetComponent<Board>().theSun >= theZombieCost && !isPickUp)
		{
			base.transform.GetChild(2).gameObject.SetActive(value: false);
		}
		else
		{
			base.transform.GetChild(2).gameObject.SetActive(value: true);
		}
		base.transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = theZombieCost.ToString();
	}
}
