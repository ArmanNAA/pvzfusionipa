using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class CardUI : MonoBehaviour, IPointerClickHandler, IPointerUpHandler
{
    public float travelRogueCooldownScale = 1f;
    public bool disabled;
    public bool useLimited;
    public TravelRogueCardData travelRogueCard;
	public TreasureCardData data;
    public bool safe;
    public int Durability;
    public int MaxDurability;

	public int theSeedType;

	public MixData.PlantType thePlantType
	{
		get => (MixData.PlantType)theSeedType;
		set => theSeedType = (int)value;
	}

	public int theSeedCost = 100;

	public bool isSelected;

	public int theNumberInCardSort;

	public InGameUIMgr thisUI;

	public GameObject parent;

	public bool isAvailable = true;

	public float CD;

	public float fullCD = 7.5f;

	private Slider slider;
	private TextMeshProUGUI costLabel;
	private GameObject availabilityMask;
	private int lastDisplayedCost;
	private bool lastDisplayedLock;
	private bool libraryRequiresUnlock;
	// Optional unlock rule for library cards. When null, library locks use the fusion unlock list.
	private System.Func<int, bool> libraryUnlockCheck;
	private bool pendingLibraryPortrait;
	private bool daytimePenaltyApplied;
	private bool progressionApplied;
	private bool greedyPriceApplied;
	private bool investChallengePriceApplied;
	private static readonly Color ExtraCardTint = new Color(0.72f, 0.72f, 0.72f, 1f);

	public bool isPickUp;

	public bool isExtra;

	public bool preSelected;

	public System.Action<Plant> plantAction;

	public bool IsEvolutionCard { get; private set; }
	public bool CanSelectFromLibrary => !libraryRequiresUnlock || GameAPP.developerMode ||
		(libraryUnlockCheck != null ? libraryUnlockCheck(theSeedType) : EvolutionCardIndex.IsUnlocked(theSeedType));

	/// <summary>Lock this library card behind a custom unlock rule (e.g. Adventure progress for basic plants).</summary>
	internal void SetLibraryUnlockCheck(System.Func<int, bool> check)
	{
		libraryUnlockCheck = check;
		libraryRequiresUnlock = check != null;
		RefreshCost();
	}
	internal Sprite IconSprite => Icon()?.sprite;

	internal void ApplyExtraCardVisual(bool extra)
	{
		Color tint = extra ? ExtraCardTint : Color.white;
		if (TryGetComponent<Image>(out var bg) && bg != null)
			bg.color = tint;
		var icon = Icon();
		if (icon != null && icon.gameObject != gameObject)
			icon.color = tint;
	}

	public static bool TryGetEvolutionStats(int id, out int price, out float cooldown)
	{
		price = 0;
		cooldown = 0f;
		var data = PlantData.plantData;
		if (id < 0) return false;
		if (data != null && id < data.Length && data[id].coolDownTime > 0f)
		{
			price = Mathf.RoundToInt(data[id].cardPrice);
			cooldown = data[id].coolDownTime;
			return true;
		}
		if (!TypeConfiguration.TryGetPlantAsset(id, out var asset) || asset == null || !asset.HasStats
			|| asset.Data == null || asset.Data.cd <= 0f)
			return false;
		price = asset.Data.cost;
		cooldown = asset.Data.cd;
		return true;
	}

	internal void ConfigureEvolution(int id, InGameUIMgr owner, Sprite portrait)
	{
		IsEvolutionCard = true;
		thisUI = owner;
		parent = null;
		theSeedType = id;
		progressionApplied = false;
		greedyPriceApplied = false;
		investChallengePriceApplied = false;
		TryGetEvolutionStats(id, out theSeedCost, out fullCD);
		if (GameLevel.LevelManager.TryGetLevelData(out var ld) && ld?.PlantCostOverrides != null && ld.PlantCostOverrides.TryGetValue(id, out int overrideCost))
		{
			theSeedCost = overrideCost;
		}
		CD = fullCD;
		isPickUp = false;
		isAvailable = true;
		isExtra = false;
		libraryRequiresUnlock = false;
		libraryUnlockCheck = null;
		pendingLibraryPortrait = false;
		daytimePenaltyApplied = false;
		var icon = Icon();
		if (icon != null)
		{
			icon.sprite = portrait;
			icon.preserveAspect = true;
			if (icon.transform != transform)
			{
				icon.rectTransform.localScale = Vector3.one;
				icon.rectTransform.sizeDelta = new Vector2(90f, 90f);
				icon.rectTransform.anchoredPosition = new Vector2(0f, 9f);
			}
		}
		ApplyExtraCardVisual(false);
		RefreshCost();
		SetMask(false);
	}

	internal void ConfigureLibrary(int id, int cost, float cooldown, bool extra, InGameUIMgr owner, GameObject holder,
		bool requiresUnlock = false, bool deferPortrait = false)
	{
		ConfigureEvolution(id, owner, null);
		IsEvolutionCard = false;
		parent = holder;
		int effectiveCost = cost;
		if (Board.Instance != null && !Board.Instance.isNight && (uint)(id - 6) <= 5u)
		{
			effectiveCost += 75;
			daytimePenaltyApplied = true;
		}
		else
		{
			daytimePenaltyApplied = false;
		}
		if (extra) effectiveCost *= 2;
		theSeedCost = effectiveCost;
		fullCD = cooldown;
		CD = fullCD;
		isExtra = extra;
		isSelected = false;
		libraryRequiresUnlock = requiresUnlock;
		libraryUnlockCheck = null;
		pendingLibraryPortrait = true;
		ApplyExtraCardVisual(extra);
		RefreshCost();
		if (!deferPortrait) LoadLibraryPortrait();
	}

	internal bool LoadLibraryPortrait()
	{
		if (!pendingLibraryPortrait) return false;
		pendingLibraryPortrait = false;
		var icon = Icon();
		if (icon != null)
		{
			Sprite portrait = Round17MenuBindings.GetPlantPortrait(theSeedType);
			if (portrait == null)
			{
				var preview = GameAPP.prePlantPrefab[theSeedType] ?? GameAPP.plantPrefab[theSeedType];
				if (preview != null && preview.TryGetComponent<SpriteRenderer>(out var renderer))
					portrait = renderer.sprite;
			}
			if (portrait != null)
			{
				icon.sprite = portrait;
				icon.preserveAspect = true;
			}
		}
		return true;
	}

	protected virtual void Awake() { }

	public virtual void ClickedEvent() { }

	protected virtual void Start()
	{
		slider = Child(2)?.GetComponent<Slider>();
		if (GameAPP.theBoardType == 1)
		{
			switch (GameAPP.theBoardLevel)
			{
			case 15:
			case 17:
				if (theSeedType != 256)
				{
					Object.Destroy(base.gameObject);
				}
				else
				{
					theSeedCost = isExtra ? 150 : 75;
				}
				break;
			case 39:
				if (theSeedType != 256)
				{
					Object.Destroy(base.gameObject);
				}
				else
				{
					theSeedCost = isExtra ? 400 : 200;
				}
				break;
			case 25:
			case 26:
				if (theSeedType == 9)
				{
					Object.Destroy(base.gameObject);
				}
				break;
			case 35:
			case 36:
			{
				int num = theSeedType;
				if (num == 1 || num == 8 || num == 256)
				{
					Object.Destroy(base.gameObject);
				}
				break;
			}
			}
		}
		if (!daytimePenaltyApplied && Board.Instance != null && !Board.Instance.isNight)
		{
			int num2 = theSeedType;
			if ((uint)(num2 - 6) <= 5u)
			{
				theSeedCost += isExtra ? 150 : 75;
				daytimePenaltyApplied = true;
			}
		}
		ApplyProgressionModifiers();

		RefreshCost();
	}

	private void ApplyProgressionModifiers()
	{
		if (progressionApplied) return;
		progressionApplied = true;
		int baseCost = theSeedCost;
		float oldCooldown = fullCD;
		var adventure = AdvantureConfig.data;
		if (GameAPP.theBoardType == (int)LevelType.StarAdvanture && adventure != null)
		{
			if (adventure.CheckTalent((TalentType)3)) theSeedCost -= 2;
			if (adventure.CheckTalent((TalentType)15)) theSeedCost -= 3;
			if (adventure.CheckTalent((TalentType)16)) theSeedCost -= Mathf.Max(5, (int)(baseCost * 0.05f));
			if (adventure.CheckTalent((TalentType)11)) fullCD *= 0.9f;
			if (adventure.CheckTalent((TalentType)25)) fullCD *= 0.9f;
			if (adventure.CheckTalent((TalentType)26)) fullCD *= 0.8f;
			switch (theSeedType)
			{
			case 1: if (AdvantureData.GetResult(13, 1)) theSeedCost -= 5; break;
			case 12: if (AdvantureData.GetResult(25, 2)) theSeedCost = 0; break;
			case 27: if (AdvantureData.GetResult(50, 2)) theSeedCost = 0; break;
			case 35: if (AdvantureData.GetResult(61, 2)) theSeedCost = 0; break;
			case 36: if (AdvantureData.GetResult(62, 1)) theSeedCost -= 50; break;
			case 38: if (AdvantureData.GetResult(65, 1)) theSeedCost -= 50; break;
			case 20:
				if (AdvantureData.GetResult(38, 1)) { theSeedCost -= 10; fullCD *= 0.7f; }
				break;
			case 14: if (AdvantureData.GetResult(27, 2)) theSeedCost -= 75; break;
			case 6: if (AdvantureData.GetResult(13, 2)) fullCD *= 0.8f; break;
			case 11: if (AdvantureData.GetResult(18, 2)) fullCD *= 0.9f; break;
			case 15: if (AdvantureData.GetResult(28, 2)) fullCD *= 0.8f; break;
			}
			theSeedCost = baseCost > 0 ? Mathf.Max(0, theSeedCost) : baseCost;
		}
		ApplyGreedyPrice();
		ApplyInvestChallengePrice();
		if (CD >= oldCooldown) CD = fullCD;
		else CD = Mathf.Min(CD, fullCD);
	}

	private void ApplyGreedyPrice()
	{
		if (greedyPriceApplied || Board.Instance == null || !Board.Instance.boardTag.isTravel
			|| !Lawnf.TravelAdvanced(AdvBuff.Curse_贪婪诅咒)) return;
		greedyPriceApplied = true;
		fullCD = CD = 0f;
		theSeedCost = (int)System.Math.Min(int.MaxValue, (long)theSeedCost * 15);
	}

	internal void ApplyInvestChallengePrice()
	{
		// Inactive library cards will finish their authored price and daytime adjustments in Start.
		if (!progressionApplied || investChallengePriceApplied || Board.Instance == null
			|| !Board.Instance.boardTag.isTravel || TravelMgr.Instance?.data?.invest_challenge != true) return;
		investChallengePriceApplied = true;
		long price = (long)theSeedCost * 5 / 2;
		theSeedCost = (int)System.Math.Min(int.MaxValue, (price + 4) / 5 * 5);
		RefreshCost();
	}

	private void MarkCursePurchase(Plant plant)
	{
		var board = Board.Instance;
		if (plant != null && board != null && Mouse.Instance?.theCardOnMouse == this)
			board.pendingCurseCard = this;
	}

	private void OnMouseEnter()
	{
		if (Mouse.Instance != null && Mouse.Instance.theItemOnMouse == null)
		{
			CursorChange.SetClickCursor();
		}
	}

	private void OnMouseExit()
	{
		CursorChange.SetDefaultCursor();
	}

	private void OnMouseDown()
	{
		if (this is SpecialCard || GetComponentInParent<InGameUI>() != null
			|| EvolutionCardPanel.BlocksLegacyPointer)
			return;
		CursorChange.SetDefaultCursor();
		if (GameAPP.theGameStatus == 3)
		{
			GameAPP.PlaySound(19);
			if (!isSelected)
			{
				thisUI?.AddCardToBank(base.gameObject);
			}
			else
			{
				thisUI?.RemoveCardFromBank(base.gameObject);
			}
		}
	}

	public virtual void OnPointerUp(PointerEventData data)
	{
		if (RetinaPointerInput.CommitOnPointerUp(data, this, data.pressPosition))
			OnPointerClick(data);
	}

	public virtual void OnPointerClick(PointerEventData data)
	{
		if (disabled || GameAPP.theGameStatus != 3 || !RetinaPointerInput.IsTap(data, this, data.pressPosition)
			|| !UIModalInput.CanReceive(this)) return;
		var owner = GetComponentInParent<InGameUI>();
		if (owner == null) return;
		if (isSelected) owner.RemoveCardFromBank(this);
		else owner.AddCardToBank(this);
	}

	public virtual void PickUp()
	{
		// Dropped packets have their own Start. Every planted packet passes through PickUp.
		plantAction -= MarkCursePurchase;
		if (Board.Instance != null && Board.Instance.boardTag.isTravel && Lawnf.TravelAdvanced(AdvBuff.Curse_贪婪诅咒))
			plantAction += MarkCursePurchase;
		SetMask(true);
		isPickUp = true;
	}

	public void PutDown()
	{
		if (Board.Instance != null && Board.Instance.pendingCurseCard == this)
			Board.Instance.pendingCurseCard = null;
		SetMask(false);
		isPickUp = false;
	}

	protected virtual void Update()
	{
		Board board = Board.Instance;
		if (board == null) return;
		if (!progressionApplied) ApplyProgressionModifiers();
		else if (!greedyPriceApplied && board.boardTag.isTravel) ApplyGreedyPrice();

		if (board.freeCD && !disabled)
			CD = fullCD;

		if (GameAPP.theGameStatus == 0)
		{
			if (CD < fullCD)
			{
				float delta = Time.deltaTime;
				float cdRate = TravelRogueManager.IsLevel && travelRogueCooldownScale > 0f
					? delta / travelRogueCooldownScale
					: delta;
				if (Lawnf.TravelAdvanced(AdvBuff.全息制冷)) cdRate += delta;
				CD = Mathf.Min(fullCD, CD + cdRate);
			}
			else
			{
				CD = fullCD;
			}

			isAvailable = !disabled && CD >= fullCD && board.theSun >= theSeedCost && !isPickUp;
			SetMask(!isAvailable);
			CDUpdate();
		}
		RefreshCost();
	}

	protected virtual void CDUpdate()
	{
		if (slider == null) return;
		slider.value = fullCD > 0f ? 1f - CD / fullCD : 0f;
	}

	public void ChangeCardSprite(MixData.PlantType plantType)
	{
		pendingLibraryPortrait = false;
		theSeedType = (int)plantType;
		var img = Icon();
		if (img != null)
		{
			Sprite portrait = Round17MenuBindings.GetPlantPortrait(theSeedType);
			if (portrait == null)
			{
				var preview = GameAPP.prePlantPrefab[theSeedType] ?? GameAPP.plantPrefab[theSeedType];
				if (preview != null && preview.TryGetComponent<SpriteRenderer>(out var sr))
					portrait = sr.sprite;
			}
			if (portrait != null)
			{
				img.sprite = portrait;
				img.preserveAspect = true;
			}
		}
	}

	private Transform Child(int index) => index < transform.childCount ? transform.GetChild(index) : null;

	private Image Icon()
	{
		var child = Child(0);
		var icon = child != null ? child.GetComponent<Image>() : null;
		return icon != null ? icon : GetComponent<Image>();
	}

	private void RefreshCost()
	{
		bool locked = !CanSelectFromLibrary && !isSelected;
		if (costLabel == null)
		{
			costLabel = Child(1)?.GetComponent<TextMeshProUGUI>();
			if (costLabel == null) return;
		}
		else if (lastDisplayedCost == theSeedCost && lastDisplayedLock == locked) return;
		lastDisplayedCost = theSeedCost;
		lastDisplayedLock = locked;
		costLabel.text = locked ? "未解锁" : theSeedCost.ToString();
	}

	private void SetMask(bool visible)
	{
		if (availabilityMask == null)
			availabilityMask = Child(3)?.gameObject;
		if (availabilityMask != null && availabilityMask.activeSelf != visible)
			availabilityMask.SetActive(visible);
	}
}

