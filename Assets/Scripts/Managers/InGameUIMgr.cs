using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InGameUIMgr : MonoBehaviour
{
	public static InGameUIMgr Instance;

	public GameObject[] cardOnBank = new GameObject[16];

	public GameObject[] seed = new GameObject[16];

	public TextMeshProUGUI sun;

	public GameObject ShovelBank;

	public GameObject Bottom;

	public GameObject SeedBank;

	public GameObject LevProgress;

	public GameObject LevelName1;

	public GameObject LevelName2;

	public GameObject LevelName3;

	public GameObject GloveBank;

	public GameObject BackToMenu;

	public GameObject SlowTrigger;

	public GameObject Difficulty;

	public GameObject IngameMenu;

	public GameObject ZombieNum;

	private CardUI packetTemplate;
	private TextMeshProUGUI moneyText;
	private InGameUI authoredHud;
	private Vector2 lastHudSize;
	private int lastToolStateMask = -1;
	private bool battleHudShown;

	private void Awake()
	{
		Instance = this;
		UISafeAreaAdapter.Attach(gameObject);
		if (TryGetComponent<InGameUI>(out authoredHud))
		{
			BindAuthoredHud();
			return;
		}
		ShovelBank = base.transform.GetChild(0).gameObject;
		Bottom = base.transform.GetChild(1).gameObject;
		SeedBank = base.transform.GetChild(2).gameObject;
		LevProgress = base.transform.GetChild(3).gameObject;
		LevelName1 = base.transform.GetChild(4).gameObject;
		LevelName2 = base.transform.GetChild(5).gameObject;
		LevelName3 = base.transform.GetChild(6).gameObject;
		GloveBank = base.transform.GetChild(7).gameObject;
		BackToMenu = base.transform.GetChild(8).gameObject;
		SlowTrigger = base.transform.GetChild(9).gameObject;
		Difficulty = base.transform.GetChild(10).gameObject;
		IngameMenu = base.transform.GetChild(11).gameObject;
		ZombieNum = base.transform.GetChild(12).gameObject;
		if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting)
			SetActive(LevelName1, false);
	}

	private void Start()
	{
		string text = ResolveLevelTitle();
		if (authoredHud != null)
		{
			SetIntroLevelName(text);
			SetUniqueText(authoredHud.levelNameText.ToArray());
			return;
		}
		TextMeshProUGUI[] array = new TextMeshProUGUI[6]
		{
			base.transform.GetChild(4).GetComponent<TextMeshProUGUI>(),
			base.transform.GetChild(4).GetChild(0).GetComponent<TextMeshProUGUI>(),
			base.transform.GetChild(5).GetComponent<TextMeshProUGUI>(),
			base.transform.GetChild(5).GetChild(0).GetComponent<TextMeshProUGUI>(),
			base.transform.GetChild(6).GetComponent<TextMeshProUGUI>(),
			base.transform.GetChild(6).GetChild(0).GetComponent<TextMeshProUGUI>()
		};
		TextMeshProUGUI[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i].text = text;
		}
		SetUniqueText(array);
	}

	public bool UsesAuthoredHud => authoredHud != null;

	private void BindAuthoredHud()
	{
		ShovelBank = authoredHud.ShovelBank;
		Bottom = authoredHud.Bottom;
		SeedBank = authoredHud.SeedBank;
		LevProgress = authoredHud.LevProgress;
		LevelName1 = authoredHud.LevelName1.gameObject;
		LevelName2 = authoredHud.LevelName2.gameObject;
		LevelName3 = authoredHud.LevelName3.gameObject;
		GloveBank = authoredHud.GloveBank;
		BackToMenu = authoredHud.BackToMenu;
		SlowTrigger = authoredHud.SlowTrigger;
		Difficulty = authoredHud.Difficulty;
		IngameMenu = authoredHud.IngameMenu;
		ZombieNum = authoredHud.ZombieNum;
		sun = authoredHud.sun;
		seed = authoredHud.seed.ToArray();
		cardOnBank = new GameObject[seed.Length];
		InGameHudControls.DisableSlotGraphics(seed);

		// Keep the authored upper group under this HUD's safe-area root for its whole lifetime.
		if (authoredHud.canvasUp != null && authoredHud.canvasUp.TryGetComponent<CanvasUpUI>(out var legacyReparent))
			legacyReparent.enabled = false;
		// These authored docks include ScrollRects even with no bound data. Keep them
		// out of the active standard HUD until their owning mode populates them.
		SetActive(authoredHud.bossHealth, false);
		SetActive(authoredHud.canvasUp != null ? authoredHud.canvasUp.transform.Find("Synergy")?.gameObject : null, false);
		InGameHudControls.BindTools(ShovelBank, GloveBank, authoredHud.HammerBank, authoredHud.WheelBank);
		HideToolHotkeyLabels(ShovelBank, GloveBank, authoredHud.HammerBank, authoredHud.WheelBank);
		if (authoredHud.buttonContainer != null && authoredHud.buttonContainer.TryGetComponent<GridLayoutGroup>(out var leftButtons))
		{
			// Keep the battle switches in the bottom margin without stacking into the lawn.
			leftButtons.constraint = GridLayoutGroup.Constraint.FixedRowCount;
			leftButtons.constraintCount = 1;
			leftButtons.spacing = new Vector2(8f, 8f);
			leftButtons.transform.localScale = Vector3.one;
		}
		InGameHudControls.BindButton(authoredHud.ChangeGlove, authoredHud.OnChangeGloveButtonClick);
		InGameHudControls.BindButton(authoredHud.CameraCtrl, authoredHud.OnCameraScaleButtonClick);
		InGameHudControls.UseRootGraphic(authoredHud.ShowCardBank);
		InGameHudControls.BindButton(BackToMenu, authoredHud.PauseGame);
		InGameHudControls.BindButton(IngameMenu, authoredHud.PauseGame);
		InGameHudControls.BindButton(SlowTrigger, () =>
		{
			if (GameAPP.theGameStatus == 0)
				Time.timeScale = Mathf.Approximately(Time.timeScale, 0.2f) ? GameAPP.gameSpeed : 0.2f;
		});
		if (SlowTrigger != null)
		{
			foreach (var label in SlowTrigger.GetComponentsInChildren<TextMeshProUGUI>(true))
				if (label != null && (EnglishRuntimeTranslator.SourceText(label) ?? "").Contains("时停")) label.text = "时停";
		}
		if (Bottom != null)
		{
			var library = Bottom.transform.Find("SeedLibrary");
			if (library != null)
			{
				InGameHudControls.BindButton(library.Find("StartGameButton")?.gameObject, authoredHud.OnStartBattleButtonClick);
				InGameHudControls.BindButton(library.Find("ReselectCard")?.gameObject, SelectLastDeck);
				InGameHudControls.BindButton(library.Find("LookAlmanac")?.gameObject, () => authoredHud.PushMenuUp("AlmanacMenu"));
				InGameHudControls.BindButton(library.Find("ShowLawn")?.gameObject, PreviewLawn);
				InGameHudControls.BindButton(library.Find("LookZombieInfo")?.gameObject, authoredHud.OnLookZombieButtonClicked);
				InGameHudControls.BindButton(library.Find("LookTravelBuff")?.gameObject, () => authoredHud.PushMenuUp("TravelLookMenu"));
				// SeedLibrary owns these buttons' UIButton listeners for the active page.
				var lastPage = library.Find("Grid/LastPage");
				var nextPage = library.Find("Grid/NextPage");
				if (lastPage != null) InGameHudControls.UseRootGraphic(lastPage.gameObject);
				if (nextPage != null) InGameHudControls.UseRootGraphic(nextPage.gameObject);
				var customCards = library.Find("CustomCards");
				var saveGroup = library.Find("CustomCards/SaveCardGroup")?.gameObject;
				SetActive(saveGroup, true);
				InGameHudControls.BindButton(saveGroup, () => SeedLibrary.Instance?.SaveCardGroup());
				StyleLibraryFooterButtons(
					saveGroup?.transform as RectTransform,
					library.Find("ShowLawn") as RectTransform,
					library.Find("LookZombieInfo") as RectTransform,
					library.Find("LookTravelBuff") as RectTransform,
					lastPage as RectTransform,
					nextPage as RectTransform);
			}
		}
		InGameHudControls.BindButton(authoredHud.StartBattle, authoredHud.OnStartBattleButtonClick);
		SetSelectionHud(GameAPP.theGameStatus == 3);
		if (GameAPP.theGameStatus == 0) ShowBattleHud();
		FitAuthoredHud();
	}

	private void SelectLastDeck()
	{
		if (GameAPP.theGameStatus != 3) return;
		foreach (var last in GameAPP.lastCards)
		{
			bool selected = false;
			foreach (var packet in cardOnBank)
				if (packet != null && packet.TryGetComponent<CardUI>(out var chosen)
					&& chosen.theSeedType == last.theSeedType && chosen.isExtra == last.isExtra)
				{
					selected = true;
					break;
				}
			if (selected) continue;
			bool restored = false;
			foreach (var card in Bottom.GetComponentsInChildren<CardUI>(true))
			{
				if (card.isSelected || !card.CanSelectFromLibrary || card.theSeedType != last.theSeedType || card.isExtra != last.isExtra) continue;
				AddCardToBank(card.gameObject);
				restored = true;
				break;
			}
			if (!restored) TrySelectEvolutionCard(last.theSeedType);
		}
	}

	internal void RestoreEndlessDeck(IEnumerable<GameAPP.LastCards> cards)
	{
		var preselected = new List<CardUI>();
		foreach (var item in cardOnBank)
			if (item != null && item.TryGetComponent<CardUI>(out var packet))
				preselected.Add(packet);

		foreach (var saved in cards)
		{
			int id = saved.theSeedType;
			if (!CardUI.TryGetEvolutionStats(id, out _, out _)) continue;
			int existing = preselected.FindIndex(card => card.theSeedType == id && card.isExtra == saved.isExtra);
			if (existing >= 0)
			{
				preselected.RemoveAt(existing);
				continue;
			}
			var restored = CreateAndAddCard(id, quick: true, reuseExisting: false);
			if (restored == null) break;
			if (!saved.isExtra) continue;
			restored.isExtra = true;
			restored.theSeedCost *= 2;
			restored.ApplyExtraCardVisual(true);
		}
	}

	internal void RememberSelectedDeck()
	{
		GameAPP.lastCards.Clear();
		if (cardOnBank == null) return;
		foreach (var packet in cardOnBank)
			if (packet != null && packet.TryGetComponent<CardUI>(out var card) && card.theSeedType != 256)
				GameAPP.lastCards.Add(new GameAPP.LastCards { theSeedType = card.theSeedType, isExtra = card.isExtra });
	}

	private bool previewingLawn;

	private void PreviewLawn()
	{
		if (GameAPP.theGameStatus == 3 && !previewingLawn) StartCoroutine(PreviewLawnBriefly());
	}

	private IEnumerator PreviewLawnBriefly()
	{
		previewingLawn = true;
		Bottom.SetActive(false);
		Camera cam = Camera.main;
		Vector3 savedPos = cam != null ? cam.transform.position : Vector3.zero;
		Vector3 lawnPos = cam != null && BoardViewportController.TryGetBattleCameraPosition(cam, out var frame)
			? new Vector3(frame.x, frame.y, savedPos.z)
			: new Vector3(0f, savedPos.y, savedPos.z);

		if (cam != null && Vector3.Distance(savedPos, lawnPos) > 0.05f)
		{
			float t = 0f;
			while (t < 0.35f && GameAPP.theGameStatus == 3)
			{
				t += Time.unscaledDeltaTime;
				cam.transform.position = Vector3.Lerp(savedPos, lawnPos, Mathf.SmoothStep(0f, 1f, t / 0.35f));
				yield return null;
			}
			if (GameAPP.theGameStatus == 3) cam.transform.position = lawnPos;
		}

		yield return new WaitForSecondsRealtime(2f);

		if (cam != null && GameAPP.theGameStatus == 3 && Vector3.Distance(cam.transform.position, savedPos) > 0.05f)
		{
			float t = 0f;
			Vector3 from = cam.transform.position;
			while (t < 0.35f && GameAPP.theGameStatus == 3)
			{
				t += Time.unscaledDeltaTime;
				cam.transform.position = Vector3.Lerp(from, savedPos, Mathf.SmoothStep(0f, 1f, t / 0.35f));
				yield return null;
			}
			if (GameAPP.theGameStatus == 3) cam.transform.position = savedPos;
		}

		if (GameAPP.theGameStatus == 3) Bottom.SetActive(true);
		previewingLawn = false;
	}

	private static void HideToolHotkeyLabels(params GameObject[] banks)
	{
		if (banks == null) return;
		foreach (var bank in banks)
		{
			if (bank == null) continue;
			var hotkey = bank.transform.Find("text");
			if (hotkey != null) hotkey.gameObject.SetActive(false);
		}
	}

	private static void StyleLibraryFooterButtons(params RectTransform[] rects)
	{
		if (rects == null) return;
		foreach (var rt in rects)
		{
			if (rt == null) continue;
			foreach (var tmp in rt.GetComponentsInChildren<TextMeshProUGUI>(true))
			{
				tmp.enableWordWrapping = false;
				tmp.enableAutoSizing = true;
				tmp.fontSizeMin = 12f;
				tmp.fontSizeMax = 20f;
				tmp.raycastTarget = false;
			}
		}
	}

	private int ComputeToolStateMask()
	{
		if (authoredHud == null) return 0;
		int mask = 0;
		if (SeedBank != null && SeedBank.activeSelf) mask |= 1 << 0;
		if (authoredHud.ConveyorBelt != null && authoredHud.ConveyorBelt.activeSelf) mask |= 1 << 1;
		if (ShovelBank != null && ShovelBank.activeSelf) mask |= 1 << 2;
		if (GloveBank != null && GloveBank.activeSelf) mask |= 1 << 3;
		if (authoredHud.HammerBank != null && authoredHud.HammerBank.activeSelf) mask |= 1 << 4;
		if (authoredHud.WheelBank != null && authoredHud.WheelBank.activeSelf) mask |= 1 << 5;
		if (authoredHud.MoneyBank != null && authoredHud.MoneyBank.activeSelf) mask |= 1 << 6;
		if (authoredHud.ChangeGlove != null && authoredHud.ChangeGlove.activeSelf) mask |= 1 << 7;
		if (authoredHud.BulletDamageButton != null && authoredHud.BulletDamageButton.gameObject.activeSelf) mask |= 1 << 8;
		if (authoredHud.TrackingButton != null && authoredHud.TrackingButton.gameObject.activeSelf) mask |= 1 << 9;
		return mask;
	}

	public void RefreshLayoutImmediate()
	{
		lastHudSize = new Vector2(-1f, -1f);
		FitAuthoredHud();
	}

	private void FitAuthoredHud()
	{
		if (authoredHud == null || !(transform is RectTransform rect)) return;
		int toolMask = ComputeToolStateMask();
		if (rect.rect.size == lastHudSize && toolMask == lastToolStateMask) return;
		lastHudSize = rect.rect.size;
		lastToolStateMask = toolMask;
		Vector2 topLeft = new Vector2(0, 1);
		Vector2 topRight = Vector2.one;
		int activeToolCount = 0;
		var activeTools = new GameObject[4];
		foreach (var tool in new[] { ShovelBank, GloveBank, authoredHud.HammerBank, authoredHud.WheelBank })
			if (tool != null && tool.activeSelf)
				activeTools[activeToolCount++] = tool;

		bool conveyorActive = authoredHud.ConveyorBelt != null && authoredHud.ConveyorBelt.activeSelf && (SeedBank == null || !SeedBank.activeSelf);
		float bankWidth = conveyorActive ? 692f : 810f;
		float bankHeightUnscaled = conveyorActive ? 86f : 87f;
		Canvas parentCanvas = GetComponentInParent<Canvas>();
		float canvasScale = parentCanvas != null && parentCanvas.rootCanvas != null ? parentCanvas.rootCanvas.scaleFactor : 1f;
		if (canvasScale <= 0.01f) canvasScale = 1f;
		float minTouchPx = UISafeAreaAdapter.TouchTargetPixels(Screen.dpi);
		const float toolWidth = 83f;
		const float toolGap = 10f;
		const float toolOffset = 18f;
		const float maxToolScale = 1.40f;
		float rowEnd = rect.rect.width - 286f;
		// Reserve the top strip immediately left of the pause and slow buttons.
		var switches = new[] { authoredHud.ChangeGlove,
			authoredHud.BulletDamageButton != null ? authoredHud.BulletDamageButton.gameObject : null,
			authoredHud.TrackingButton != null ? authoredHud.TrackingButton.gameObject : null };
		int switchCount = 0;
		foreach (var control in switches)
			if (control != null && control.activeSelf) switchCount++;
		float switchWidth = Mathf.Clamp(rowEnd / (switchCount + 2f) - toolGap, 60f, 125f);
		foreach (var control in switches)
		{
			if (control == null || !control.activeSelf) continue;
			rowEnd -= switchWidth;
			InGameHudControls.Pin(control, transform, topLeft, new Vector2(rowEnd, -10f));
			((RectTransform)control.transform).sizeDelta = new Vector2(switchWidth, 52f);
			UISafeAreaAdapter.EnsureTouchTarget(control.GetComponent<Graphic>());
			rowEnd -= toolGap;
		}
		float maxToolWidth = Mathf.Max(toolWidth * maxToolScale, minTouchPx / canvasScale);
		float maxToolStride = Mathf.Max(toolWidth * maxToolScale + toolGap, (minTouchPx + 4f) / canvasScale);
		float toolsWidth = activeToolCount > 0 ? (activeToolCount - 1) * maxToolStride + maxToolWidth : 0f;
		float minBankScale = switchCount == 0 ? 0.5f : Mathf.Clamp((rowEnd - toolOffset) / bankWidth, 0.1f, 0.5f);
		float bankScale = Mathf.Clamp((rowEnd - toolOffset - toolsWidth) / bankWidth, minBankScale, 1.45f);
		const float bankInset = 6f;
		if (IOSDisplayAdapter.UsesLetterbox && BoardViewportController.UsesStandardBattleFrame(Board.Instance))
		{
			float ortho = IOSDisplayAdapter.EffectiveBattleOrthoSize;
			float grassTop = Board.Instance.SceneLayout?.IsRoof == true
				? GameLevel.Scene.BoardSceneLayout.RoofTop : GameLevel.Scene.BoardSceneLayout.StandardGrassTop;
			float clearance = rect.rect.height * (ortho - grassTop)
				/ (2f * ortho) - bankInset - 4f;
			float bankHeight = (SeedBank?.transform as RectTransform)?.rect.height ?? 0f;
			float conveyorHeight = (authoredHud.ConveyorBelt?.transform as RectTransform)?.rect.height ?? 0f;
			float topHudHeight = Mathf.Max(bankHeight, conveyorHeight);
			if (topHudHeight > 0f)
			{
				// Keep the mobile SeedBank + tools comfortably tappable even at closer camera zoom.
				float minComfortableScale = 1.05f;
				bankScale = Mathf.Min(bankScale, Mathf.Max(minComfortableScale, clearance / topHudHeight));
			}
		}
		InGameHudControls.Pin(SeedBank, transform, topLeft, new Vector2(8, -bankInset), bankScale);
		InGameHudControls.Pin(authoredHud.ConveyorBelt, transform, topLeft, new Vector2(8, -bankInset), bankScale);
		InGameHudControls.Pin(BackToMenu, transform, topRight, new Vector2(-12, -10));
		InGameHudControls.Pin(IngameMenu, transform, topRight, new Vector2(-12, -10));
		if (IngameMenu != null && IngameMenu.transform is RectTransform menuRect
			&& (menuRect.sizeDelta.x < 10f || menuRect.sizeDelta.y < 10f))
			menuRect.sizeDelta = new Vector2(125f, 52f);
		InGameHudControls.Pin(SlowTrigger, transform, topRight, new Vector2(-150, -10));

		// Pack active 4.1 battle tools (铲子 / 手套 / 锤子 / 小推车) cleanly beside SeedBank / ConveyorBelt.
		float toolStartX = toolOffset + bankWidth * bankScale;
		float toolScale = Mathf.Clamp(bankScale * 1.12f, 1.0f, maxToolScale);
		float toolStride = Mathf.Max(toolWidth * toolScale + toolGap, (minTouchPx + 4f) / canvasScale);
		float lastToolWidth = Mathf.Max(toolWidth * toolScale, minTouchPx / canvasScale);
		float toolY = -bankInset;
		if (activeToolCount > 0 && toolStartX + (activeToolCount - 1) * toolStride + lastToolWidth > rowEnd + 0.01f)
		{
			toolStartX = 8f;
			toolScale = 0.85f;
			toolStride = Mathf.Max(toolWidth * toolScale + toolGap, (minTouchPx + 6f) / canvasScale);
			float upwardPad = Mathf.Max(0f, (minTouchPx / canvasScale - 70f * toolScale) * 0.5f);
			toolY = -bankInset - bankHeightUnscaled * bankScale - upwardPad - 14f;
		}
		float toolX = toolStartX;
		for (int i = 0; i < activeToolCount; i++)
		{
			InGameHudControls.Pin(activeTools[i], transform, topLeft, new Vector2(toolX, toolY), toolScale);
			toolX += toolStride;
		}
		if (authoredHud.MoneyBank != null)
		{
			InGameHudControls.Pin(authoredHud.MoneyBank, transform, Vector2.zero, new Vector2(18f, 10f), 1.35f);
			if (authoredHud.buttonContainer != null && authoredHud.MoneyBank.transform is RectTransform wallet)
			{
				var position = authoredHud.buttonContainer.anchoredPosition;
				position.y = wallet.gameObject.activeSelf ? wallet.anchoredPosition.y + wallet.rect.height * wallet.localScale.y + 8f : 0f;
				if (GameAPP.theBoardType == GameLevel.RogueShooting.ShootingManager.TouchBoardType)
					position.y = Mathf.Max(position.y, 286f); // Clear the lower-left movement stick.
				authoredHud.buttonContainer.anchoredPosition = position;
			}
		}
		bool fruitNinja = Board.Instance != null && Board.Instance.boardTag.isFruitNinjia;
		if (fruitNinja)
			InGameHudControls.Pin(ZombieNum, transform, Vector2.zero, new Vector2(18, 50));
		else
			InGameHudControls.Pin(ZombieNum, transform, topRight, new Vector2(-14, -74));
		StyleStoneHudButton(SlowTrigger);
		StyleStoneHudButton(BackToMenu);
		StyleStoneHudButton(IngameMenu);
		if (ZombieNum != null && ZombieNum.TryGetComponent<TextMeshProUGUI>(out var zombieNumText))
		{
			zombieNumText.enableWordWrapping = false;
			zombieNumText.alignment = fruitNinja ? TextAlignmentOptions.BottomLeft : TextAlignmentOptions.MidlineRight;
			zombieNumText.color = new Color32(248, 224, 148, 255);
		}
		float heightScale = (rect.rect.height - 180f) / 513f;
		float widthScale = (rect.rect.width - 24f) / 1020f;
		float libraryScale = Mathf.Clamp(Mathf.Min(heightScale, widthScale), 0.55f, 1.35f);
		InGameHudControls.Pin(Bottom, transform, Vector2.zero, new Vector2(12, 10), libraryScale);
		if (authoredHud.Inputs != null)
		{
			InGameHudControls.Pin(authoredHud.Inputs, transform, new Vector2(1f, 0f), new Vector2(-78f, 78f), 2.1f);
		}
	}

	private static void StyleStoneHudButton(GameObject control)
	{
		if (control == null) return;
		foreach (var label in control.GetComponentsInChildren<TextMeshProUGUI>(true))
		{
			label.color = new Color32(252, 238, 178, 255);
			label.fontStyle = FontStyles.Bold;
			label.enableWordWrapping = false;
			label.enableAutoSizing = true;
			label.fontSizeMax = Mathf.Max(18f, label.fontSize);
			label.fontSizeMin = 12f;
		}
	}

	public void SetIntroLevelName(string name)
	{
		var names = new List<TextMeshProUGUI>(6);
		foreach (var item in new[] { LevelName1, LevelName2, LevelName3 })
			if (item != null) names.AddRange(item.GetComponentsInChildren<TextMeshProUGUI>(true));
		ChangeString(names.ToArray(), name);
	}

	public void SetSelectionHud(bool selecting)
	{
		if (authoredHud == null) return;
		if (selecting && Bottom != null)
		{
			var lookBuff = Bottom.transform.Find("SeedLibrary/LookTravelBuff")?.gameObject;
			bool hasTravel = Board.Instance != null && (Board.Instance.isTravel || Board.Instance.boardTag.isTravel);
			var travelData = TravelMgr.Instance != null ? TravelMgr.Instance.data : null;
			bool hasBuffs = hasTravel || (travelData != null && (travelData.advBuffs.Count > 0 || travelData.ultiBuffs.Count > 0 || travelData.travelDebuffs.Count > 0));
			SetActive(lookBuff, hasBuffs);
		}
		SetActive(Bottom, selecting);
		SetActive(authoredHud.ConveyorBelt, false);
		SetActive(SeedBank, true);
		SetActive(BackToMenu, selecting);
		SetActive(LevelName1, !selecting && GameAPP.theGameStatus == 2);
		SetActive(LevelName2, false);
		SetActive(IngameMenu, false);
		SetActive(SlowTrigger, false);
		SetActive(ShovelBank, false);
		SetActive(GloveBank, false);
		SetActive(authoredHud.HammerBank, false);
		SetActive(authoredHud.WheelBank, false);
		SetActive(authoredHud.MoneyBank, false);
		SetActive(authoredHud.Inputs, false);
		SetActive(authoredHud.ChangeGlove, false);
		SetActive(authoredHud.CameraCtrl, false);
		SetActive(authoredHud.ShowCardBank, false);
		authoredHud.SetBulletDamageButtonVisible(false);
		SetActive(ZombieNum, false);
		lastToolStateMask = -1;
		FitAuthoredHud();
	}

	public void ShowBattleHud()
	{
		var board = Board.Instance;
		if (!battleHudShown && board != null && InitBoard.Instance != null && InitBoard.Instance.theInGameUI == gameObject)
			board.SuppressOpeningTutorial();
		battleHudShown = true;
		bool conveyor = board != null && board.boardTag.isConvey;
		SetActive(SeedBank, !conveyor && (board == null
			|| (!board.boardTag.isFruitNinjia && (board.cardBank || !board.boardTag.billiardBall))));
		if (authoredHud != null)
		{
			SetActive(authoredHud.ConveyorBelt, conveyor);
			SetActive(authoredHud.CameraCtrl, false);
			SetActive(authoredHud.ShowCardBank, !BoardViewportController.UsesStandardBattleFrame(board)
				&& !conveyor && InitBoard.Instance != null && InitBoard.Instance.CanOpenCardBank(board));
			authoredHud.SetBulletDamageButtonVisible(GameAPP.config?.showBulletDamage == true);
			bool needsDirectionalInputs = Board.Instance != null &&
				(Board.Instance.boardTag.playerShooting || Board.Instance.boardTag.zombieBattle
				 || Board.Instance.boardTag.rogueShooting || Board.Instance.boardTag.is2048
				 || Board.Instance.boardTag.isSnake);
			SetActive(authoredHud.Inputs, needsDirectionalInputs);
		}
		SetActive(Bottom, false);
		SetActive(BackToMenu, false);
		SetActive(LevelName1, false);
		SetActive(SlowTrigger, true);
		SetActive(LevelName2, true);
		SetActive(IngameMenu, true);
		SetActive(ZombieNum, true);
		RefreshToolBarVisibility();
	}

	public void RefreshToolBarVisibility()
	{
		var board = Board.Instance;
		bool fruitNinja = board != null && board.boardTag.isFruitNinjia;
		bool hideTools = fruitNinja || (board != null && board.isIZ);
		if (fruitNinja) SetActive(SeedBank, false);
		bool isHammerMode = (board != null && board.boardTag.isHammerZombie) ||
			(GameAPP.theBoardType == (int)LevelType.Challenge &&
			 (GameAPP.theBoardLevel == (int)ChallengeLevel.HammerZombie ||
			  GameAPP.theBoardLevel == (int)ChallengeLevel.HammerZombie2));
		bool isWheelMode = GameAPP.theBoardType == (int)LevelType.Challenge &&
			GameAPP.theBoardLevel == (int)ChallengeLevel.WheelChallenge;
		bool showShovel = !hideTools && !isHammerMode && (board == null || !board.boardTag.isBejeweled);
		bool showGlove = !hideTools && (board != null && board.boardTag.isScaryPot
			? ScaryPotLevel.IsGloveUnlocked(board)
			: GameAPP.developerMode
				|| (GameAPP.advLevelCompleted != null && GameAPP.advLevelCompleted.Length > 3 && GameAPP.advLevelCompleted[3]));
		bool showHammer = !hideTools && (isHammerMode || GameAPP.developerMode ||
			(GameAPP.advLevelCompleted != null && GameAPP.advLevelCompleted.Length > 30 && GameAPP.advLevelCompleted[30]));
		bool showWheel = !hideTools && (board == null || !board.boardTag.isTravel) &&
			(isWheelMode || GameAPP.developerMode ||
			(GameAPP.clgLevelCompleted != null &&
			 GameAPP.clgLevelCompleted.Length > (int)ChallengeLevel.WheelChallenge &&
			 GameAPP.clgLevelCompleted[(int)ChallengeLevel.WheelChallenge]));

		SetActive(ShovelBank, showShovel);
		SetActive(GloveBank, showGlove);
		if (authoredHud != null)
		{
			SetActive(authoredHud.HammerBank, showHammer);
			SetActive(authoredHud.WheelBank, showWheel);
			RefreshChangeGlove(board, showGlove);
			bool hasMoney = GameAPP.theGameStatus == 0 && (EvolutionEconomy.GetMoney() > 0 || (board != null && board.theMoney > 0));
			SetActive(authoredHud.MoneyBank, hasMoney);
		}
		lastToolStateMask = -1;
		FitAuthoredHud();
	}

	private static void SetActive(GameObject node, bool active)
	{
		if (node != null && node.activeSelf != active) node.SetActive(active);
	}

	private void RefreshChangeGlove(Board board, bool showGlove)
	{
		bool allowZombieGlove = board != null && !board.isIZ && !board.boardTag.isBejeweled && !board.boardTag.isGarden;
		SetActive(authoredHud.ChangeGlove, allowZombieGlove && showGlove && GameAPP.theGameStatus == 0);
	}

	// The last two entries of the legacy 16-slot array have no seed holder.
	private int FindFreeSlot()
	{
		for (int i = 0; i < cardOnBank.Length && i < seed.Length; i++)
		{
			if (seed[i] != null && cardOnBank[i] == null)
			{
				return i;
			}
		}
		return -1;
	}

	public void AddCardToBank(GameObject card)
	{
		int slot = FindFreeSlot();
		if (slot >= 0 && card != null && card.TryGetComponent<CardUI>(out var packet) && packet.CanSelectFromLibrary
			&& System.Array.IndexOf(cardOnBank, card) < 0)
		{
			PlaceCard(packet, slot, true);
		}
	}

	private CardUI ResolvePacketTemplate()
	{
		if (packetTemplate != null) return packetTemplate;
		foreach (var packet in GetComponentsInChildren<CardUI>(true))
		{
			if (!(packet is SpecialCard) && packet.theSeedType == 0 && !packet.isExtra)
			{
				packetTemplate = packet;
				return packetTemplate;
			}
		}
		packetTemplate = Resources.Load<GameObject>("ui/cards/prefab/LibraryCard")?.GetComponentInChildren<CardUI>(true)
			?? Resources.Load<GameObject>("items/NormalCard")?.GetComponent<CardUI>();
		return packetTemplate;
	}

	private static Sprite ResolvePlantPortrait(int id)
	{
		GameObject preview = GameAPP.prePlantPrefab[id] ?? GameAPP.plantPrefab[id];
		if (preview == null) return null;
		if (preview.TryGetComponent<SpriteRenderer>(out var sr) && sr.sprite != null)
			return sr.sprite;
		foreach (var childSr in preview.GetComponentsInChildren<SpriteRenderer>(true))
		{
			if (childSr != null && childSr.sprite != null &&
				!childSr.name.Contains("Shadow", System.StringComparison.OrdinalIgnoreCase))
				return childSr.sprite;
		}
		return null;
	}

	public CardUI CreateAndAddCard(int id, bool shadow = true, bool quick = false, bool reuseExisting = true)
	{
		var existing = reuseExisting ? FindSelectedEvolutionCard(id) : null;
		if (existing != null)
		{
			existing.preSelected = true;
			existing.isSelected = true;
			return existing;
		}
		int slot = FindFreeSlot();
		if (slot < 0) return null;
		var template = ResolvePacketTemplate();
		if (template == null) return null;
		Transform initialParent = seed[slot] != null ? seed[slot].transform : transform;
		var card = Instantiate(template, initialParent, false);
		card.gameObject.name = $"PreSelectCard_{id}";
		card.ConfigureEvolution(id, this, ResolvePlantPortrait(id));
		card.preSelected = true;
		PlaceCard(card, slot, !quick);
		card.gameObject.SetActive(true);
		return card;
	}

	private void PlaceCard(CardUI card, int slot, bool animate)
	{
		Transform originSlot = card.parent != null ? card.parent.transform : card.transform.parent;
		card.LoadLibraryPortrait();
		cardOnBank[slot] = card.gameObject;
		card.isSelected = true;
		card.theNumberInCardSort = slot;
		card.gameObject.SetActive(true);
		card.ApplyExtraCardVisual(card.isExtra);
		foreach (var col in card.GetComponentsInChildren<Collider2D>(true))
			col.enabled = true;
		if (authoredHud != null) authoredHud.cards.Add(card);
		SetCardParent(card.gameObject, seed[slot].transform, animate);
		SeedLibrary.SyncSlotVisuals(originSlot);
		SeedLibrary.Instance?.RefreshCount();
	}

	public void RemoveCardFromBank(GameObject card)
	{
		if (card == null)
			return;
		int slot = System.Array.IndexOf(cardOnBank, card);
		if (slot < 0)
		{
			return;
		}
		CardUI component = card.GetComponent<CardUI>();
		component.isSelected = false;
		if (authoredHud != null) authoredHud.cards.Remove(component);
		if (component.IsEvolutionCard || component.parent == null)
		{
			card.SetActive(false);
			card.transform.SetParent(null, false);
			if (Application.isPlaying)
				Destroy(card);
			else
				DestroyImmediate(card);
		}
		else
		{
			foreach (var col in card.GetComponentsInChildren<Collider2D>(true))
				col.enabled = false;
			SetCardParent(card, component.parent.transform, true);
			SeedLibrary.SyncSlotVisuals(component.parent.transform);
		}
		for (int i = slot; i < cardOnBank.Length - 1; i++)
		{
			cardOnBank[i] = cardOnBank[i + 1];
			if (cardOnBank[i] != null)
			{
				cardOnBank[i].GetComponent<CardUI>().theNumberInCardSort = i;
				SetCardParent(cardOnBank[i], seed[i].transform, true);
			}
		}
		cardOnBank[cardOnBank.Length - 1] = null;
		SeedLibrary.Instance?.RefreshCount();
	}

	private void SetCardParent(GameObject card, Transform holder, bool animate)
	{
		if (authoredHud != null)
		{
			if (holder != null) CenterAuthoredCard(card, holder);
			return;
		}
		var rect = (RectTransform)card.transform;
		rect.SetParent(holder);
		if (animate && Application.isPlaying && isActiveAndEnabled)
			StartCoroutine(MoveCard(rect));
		else
			rect.anchoredPosition = Vector2.zero;
	}

	internal static void CenterAuthoredCard(GameObject card, Transform holder)
	{
		InGameHudControls.Pin(card, holder, new Vector2(0.5f, 0.5f), Vector2.zero, .45f);
		((RectTransform)card.transform).anchoredPosition3D = Vector3.zero;
		InGameHudControls.UseRootGraphic(card);
	}

	private IEnumerator MoveCard(RectTransform card)
	{
		Vector2 start = card.anchoredPosition;
		const float duration = 0.1f;
		for (float elapsed = 0; card != null && elapsed < duration; elapsed += Time.deltaTime)
		{
			card.anchoredPosition = Vector2.Lerp(start, Vector2.zero, elapsed / duration);
			yield return null;
		}
		if (card != null)
			card.anchoredPosition = Vector2.zero;
	}

	private static bool AllowsEvolutionSelection()
	{
		// These challenge levels only allow the scripted present card.
		return GameAPP.theGameStatus == 3 && !(GameAPP.theBoardType == 1 &&
			(GameAPP.theBoardLevel == 15 || GameAPP.theBoardLevel == 17 || GameAPP.theBoardLevel == 39));
	}

	private static bool CanChooseEvolutionCard(int id)
	{
		return (GameAPP.developerMode || EvolutionCardIndex.IsUnlocked(id))
			&& CardUI.TryGetEvolutionStats(id, out _, out _);
	}

	private CardUI FindSelectedEvolutionCard(int id)
	{
		foreach (GameObject packet in cardOnBank)
		{
			if (packet != null && packet.TryGetComponent<CardUI>(out var card)
				&& !(card is SpecialCard) && card.theSeedType == id)
				return card;
		}
		return null;
	}

	public bool TrySelectEvolutionCard(int id)
	{
		if (!AllowsEvolutionSelection() || !EvolutionCardIndex.IsRegistered(id) || !CanChooseEvolutionCard(id) || FindSelectedEvolutionCard(id) != null)
			return false;
		int slot = FindFreeSlot();
		if (slot < 0)
			return false;

		var template = ResolvePacketTemplate();
		Sprite portrait = ResolvePlantPortrait(id);
		if (template == null || portrait == null)
			return false;

		Transform initialParent = seed[slot] != null ? seed[slot].transform : transform;
		var card = Instantiate(template, initialParent, false);
		card.gameObject.name = $"EvolutionCard_{id}";
		card.ConfigureEvolution(id, this, portrait);
		PlaceCard(card, slot, false);
		card.gameObject.SetActive(true);
		return true;
	}

	private void OnEnable()
	{
		EvolutionEconomy.OnMoneyChanged += ShowMoney;
		IOSDisplayAdapter.SafeAreaChanged += FitMoneyToSafeArea;
		ShowMoney(EvolutionEconomy.GetMoney());
	}

	private void OnTransformParentChanged()
	{
		if (!isActiveAndEnabled)
			return;
		ShowMoney(EvolutionEconomy.GetMoney());
	}

	private void ShowMoney(int balance)
	{
		if (authoredHud != null && authoredHud.MoneyBank != null)
		{
			if (moneyText != null) moneyText.gameObject.SetActive(false);
			bool visible = GameAPP.theGameStatus == 0 && (balance > 0 || (Board.Instance != null && Board.Instance.theMoney > 0));
			SetActive(authoredHud.MoneyBank, visible);
			if (visible)
			{
				var moneyScript = authoredHud.MoneyBank.GetComponent<Money>();
				int displayAmount = Board.Instance != null ? Mathf.Max(Board.Instance.theMoney, balance) : balance;
				if (moneyScript != null && moneyScript.textMesh != null)
					moneyScript.textMesh.text = displayAmount.ToString();
			}
			return;
		}
		var canvas = GetComponentInParent<Canvas>();
		if (balance <= 0 || canvas == null)
		{
			if (moneyText != null)
				moneyText.gameObject.SetActive(false);
			return;
		}

		if (moneyText == null)
		{
			var label = new GameObject("EvolutionMoney", typeof(RectTransform));
			label.SetActive(false);
			label.transform.SetParent(canvas.transform, false);
			moneyText = label.AddComponent<TextMeshProUGUI>();
			var font = sun != null ? sun.font : null;
			// The legacy sun counter's atlas has digits but can be read-only and lack Chinese glyphs.
			if (font == null || font.material == null || !font.HasCharacters("金币 "))
				font = TMP_Settings.defaultFontAsset;
			if ((font == null || font.material == null) && TMP_Settings.fallbackFontAssets != null)
				font = TMP_Settings.fallbackFontAssets.Find(candidate => candidate != null && candidate.material != null);
			if (font != null)
				moneyText.font = font;
			// TMP applies defaults (including raycasts) on first Awake if fontSize is still its -99 sentinel.
			moneyText.fontSize = 26;
			moneyText.color = new Color32(255, 222, 104, 255);
			moneyText.alignment = TextAlignmentOptions.TopRight;
			moneyText.enableWordWrapping = false;
			moneyText.enableAutoSizing = true;
			moneyText.fontSizeMin = 16;
			moneyText.fontSizeMax = 26;
			moneyText.raycastTarget = false;
		}
		else if (moneyText.transform.parent != canvas.transform)
		{
			moneyText.transform.SetParent(canvas.transform, false);
		}

		moneyText.text = "金币 " + balance;
		moneyText.gameObject.SetActive(true);
		FitMoneyToSafeArea();
	}

	private void FitMoneyToSafeArea()
	{
		if (moneyText == null || !moneyText.gameObject.activeSelf)
			return;
		var rect = moneyText.rectTransform;
		IOSDisplayAdapter.GetSafeAnchors(rect, out var min, out var max);
		rect.anchorMin = rect.anchorMax = max;
		rect.pivot = Vector2.one;
		float safeWidth = ((RectTransform)rect.parent).rect.width * (max.x - min.x);
		rect.sizeDelta = new Vector2(Mathf.Clamp(safeWidth - 24, 0, 180), 34);
		// Leave the toolbar above and the evolution selection button below this label.
		rect.anchoredPosition = new Vector2(-12, -104);
	}

	private void OnDisable()
	{
		EvolutionEconomy.OnMoneyChanged -= ShowMoney;
		IOSDisplayAdapter.SafeAreaChanged -= FitMoneyToSafeArea;
		if (moneyText != null)
			moneyText.gameObject.SetActive(false);
	}

	private void OnDestroy()
	{
		if (Instance == this) Instance = null;
		if (moneyText != null)
		{
			if (Application.isPlaying) Destroy(moneyText.gameObject);
			else DestroyImmediate(moneyText.gameObject);
		}
	}

	private void Update()
	{
		if (authoredHud != null)
			RefreshChangeGlove(Board.Instance, GloveBank != null && GloveBank.activeSelf);
		FitAuthoredHud();
		if (authoredHud == null || !authoredHud.isActiveAndEnabled || sun != authoredHud.sun)
			InGameUI.UpdateSunLabel(sun, Board.Instance);
		if ((!Input.GetKeyDown(KeyCode.Escape) && !Input.GetKeyDown(KeyCode.Space))
			|| TravelRogueDebugConsole.BlocksGameInput || TowerUpgradeMenu.Instance != null)
			return;

		if (EvolutionModePanel.IsOpen)
		{
			EvolutionModePanel.CloseCurrent();
			return;
		}
		if (GameAPP.theGameStatus == 0 || authoredHud != null && GameAPP.theGameStatus == 3)
		{
			PauseGame();
		}
		else if (GameAPP.theGameStatus == 1 && PauseMenu.Instance is PauseMenu pause && pause.isActiveAndEnabled)
		{
			pause.PopMenu();
		}
	}

	public void PauseGame()
	{
		if (GameAPP.theGameStatus != 0 && GameAPP.theGameStatus != 3) return;
		authoredHud?.CloseOpenBag();
		UIMgr.EnterPauseMenu(0);
		if (GameAPP.gameAPP != null && GameAPP.gameAPP.TryGetComponent<AudioSource>(out var music)) music.Pause();
		if (Camera.main != null && Camera.main.TryGetComponent<AudioSource>(out var drums)) drums.Pause();
	}

	private static string ResolveChallengeTitle(int level)
	{
		switch (level)
		{
		case 1: return "旅行体验：第1关";
		case 2: return "旅行体验：第2关";
		case 3: return "旅行体验：第3关";
		case 4: return "旅行体验：第4关";
		case 5: return "旅行体验：第5关";
		case 6: return "旅行体验：第6关";
		case 7: return "超级樱桃射手：挑战1";
		case 8: return "超级樱桃射手：挑战2";
		case 9: return "超级樱桃射手：挑战3";
		case 10: return "超级大嘴花：挑战1";
		case 11: return "超级大嘴花：挑战2";
		case 12: return "超级大嘴花：挑战3";
		case 13: return "十旗挑战：白天";
		case 14: return "十旗挑战：植物僵尸";
		case 15: return "十旗挑战：随机植物";
		case 16: return "十旗挑战：随机僵尸";
		case 17: return "十旗挑战：随机植物VS随机僵尸";
		case 18: return "十旗挑战：黑夜";
		case 19: return "超级魅惑菇：挑战1";
		case 20: return "超级魅惑菇：挑战2";
		case 21: return "超级魅惑菇：挑战3";
		case 22: return "超级大喷菇：挑战1";
		case 23: return "超级大喷菇：挑战2";
		case 24: return "超级大喷菇：挑战3";
		case 25: return "胆小菇之梦";
		case 26: return "十旗挑战：胆小菇之梦";
		case 27: return "十旗挑战：黑夜舞会";
		case 28: return "撑杆舞会";
		case 29: return "合理密植";
		case 30: return "二爷战争";
		case 31: return "超级火炬挑战";
		case 32: return "超级窝草挑战";
		case 33: return "十旗挑战：泳池";
		case 34: return "泳池激斗";
		case 35: return "经典塔防";
		case 36: return "经典塔防2";
		case 37: return "全是套娃";
		case 38: return "排山倒海";
		case 39: return "超级随机模式";
		case 40: return "诸神";
		case 41: return "十旗挑战：诸神";
		case 42: return "种子雨";
		case 43: return "谁能笑到最后";
		case 44: return "空袭";
		case 45: return "旅行体验：第7关";
		case 46: return "旅行体验：第8关";
		case 47: return "10.0版本前瞻：超级预览版";
		case 48: return "十旗挑战：究极随机";
		case 49: return "10.1版本前瞻：超级预览版";
		case 50: return "塔防：第3关";
		case 51: return "旅行体验：第9关";
		case 54: return "超级杨桃：挑战关卡";
		case 55: return "超级南瓜：挑战关卡";
		case 56: return "随机塔防";
		case 57: return "十旗挑战：浓雾";
		case 58: return "艺术就是爆炸";
		case 59: return "跳跳舞会";
		case 60: return "旅行体验：第10关";
		case 61: return "花园保卫战1";
		case 62: return "巨人之怒";
		case 63: return "祖玛保龄球";
		case 64: return "大麦之战";
		case 65: return "严肃窝瓜";
		case 66: return "镜像";
		case 67: return "魅惑坚果";
		case 68: return "十旗挑战：等价交换";
		case 69: return "十旗挑战：等价交换2";
		case 70: return "旅行体验：第11关";
		case 71: return "旅行体验：第12关";
		case 72: return "诸神2";
		case 73: return "十旗挑战：诸神2";
		case 74: return "超级投手：挑战关卡";
		case 75: return "超级伞：挑战关卡";
		case 76: return "阳光保龄球";
		case 77: return "僵王博士的复仇";
		case 78: return "保卫吸金磁";
		case 79: return "旅行体验：第13关";
		case 80: return "十旗挑战：超级传送带";
		case 81: return "塔防：第4关";
		case 82: return "合理密植2";
		case 83: return "塔防：第5关";
		case 84: return "诸神3";
		case 85: return "十旗挑战：诸神3";
		case 86: return "黑曜石巨人的复仇";
		case 87: return "十旗挑战：屋顶";
		case 88: return "诸神：全军出击";
		case 89: return "花园保卫战2";
		case 90: return "花园保卫战3";
		case 91: return "花园保卫战4";
		case 92: return "花园保卫战5";
		case 93: return "超级随机：模仿";
		case 94: return "旅行体验：第14关";
		case 95: return "真正的超级随机";
		case 96: return "大麦之战2：拆拆乐";
		case 97: return "塔防：第6关";
		case 98: return "单枪匹马";
		case 99: return "蹦极闪电战";
		case 100: return "宝石迷阵";
		case 101: return "旅行体验：第15关";
		case 102: return "砸罐子";
		case 103: return "砸罐子2";
		case 104: return "花园保卫战：诸神";
		case 105: return "炼狱";
		case 106: return "群贤毕至";
		case 107: return "看星星";
		case 108: return "旅行体验：第16关";
		case 109: return "随机融合模式";
		case 110: return "随机融合模式2";
		case 111: return "僵尸对战";
		case 112: return "炼狱随机模式";
		case 113: return "诸神4";
		case 114: return "随机：升级";
		case 115: return "连锁反应";
		case 116: return "坚果台球";
		case 117: return "坚果台球2";
		case 118: return "坚果台球3";
		case 119: return "随机：福祸相依";
		case 120: return "炼狱随机2";
		case 121: return "诸神5";
		case 122: return "PVP砸罐子";
		case 123: return "锤僵尸";
		case 124: return "锤僵尸2";
		case 125: return "僵尸快跑";
		case 126: return "超乎寻常的重力";
		case 127: return "贪吃蛇";
		case 128: return "超级云杉射手：挑战关卡";
		case 130: return "诸神：致命一击";
		case 131: return "中国象棋";
		case 132: return "严肃窝瓜2";
		case 133: return "僵尸对战2";
		case 134: return "僵尸对战3";
		case 135: return "2048";
		case 136: return "超级随机：抽卡";
		case 137: return "大河奔流";
		case 139: return "水果忍者";
		case 140: return "诸神进化：全新升级plus";
		case 141: return "光影交错";
		case 142: return "坚果保龄球";
		case 143: return "水果忍者2：进化";
		case 144: return "雪原女皇的复仇";
		case 145: return "诸神进化：射击";
		case 146: return "小僵尸大麻烦";
		case 147: return "艺术就是爆炸2";
		case 148: return "旗帜争夺战";
		case 149: return "射击：无尽";
		case 150: return "巨人之怒2";
		case 151: return "超级随机：寻宝";
		case 156: return "打“砖块”";
		case 157: return "打“砖块”无尽版";
		case 158: return "打“砖块”2";
		case 159: return "诸神：卷土重来";
		case 160: return "熔岩之地";
		case 161: return "坚果艺术家";
		case 162: return "融合洋芋：挑战关卡";
		case 163: return "我是僵尸";
		case 164: return "黑橄榄尸骑士的复仇";
		case 165: return "宝石迷阵2";
		case 166: return "泡泡龙";
		case 167: return "超级随机：钻石模仿";
		case 168: return "新超级传送带";
		case 169: return "小小大作战";
		case 170: return "诸神8";
		case 171: return "火山";
		case 172: return "盲盒对战";
		case 175: return "不走寻常路";
		case 176: return "绝对火力";
		case 177: return "有内鬼";
		case 178: return "扫雷";
		case 179: return "随机融合：命运";
		case 180: return "超级随机：命运";
		case 181: return "炼狱随机：命运";
		case 183: return "数值大战机制";
		case 184: return "数值大战机制2";
		case 185: return "我是僵？王";
		case 186: return "僵尸分拣大挑战";
		case 187: return "节奏大师";
		case 190: return "手推车挑战";
		case 191: return "超级随机：随机箱子";
		case 192: return "进化战争";
		case 193: return "时间陷阱";
		case 194: return "诸神进化：炼狱";
		case 195: return "超级随机：刮刮乐";
		case 196: return "塔防模式";
		case 197: return "神笔马良";
		case 198: return "神笔马良2";
		case 199: return "塔防模式2";
		case 200: return "超级随机：问号大战";
		case 201: return "总有一天";
		default:
			if (GameLevel.LevelManager.TryGetLevelData(LevelType.Challenge, level, out var ld) && ld != null && !string.IsNullOrWhiteSpace(ld.Name))
				return ld.Name;
			return $"挑战模式：{level}";
		}
	}

	private static string ResolveSurvivalTitle(int level)
	{
		string text;
		switch (level)
		{
		case 1: text = "生存模式：白天"; break;
		case 2: text = "生存模式：黑夜"; break;
		case 3: text = "生存模式：泳池"; break;
		case 4: text = "生存模式：白天（困难）"; break;
		case 5: text = "生存模式：黑夜（困难）"; break;
		case 6: text = "生存模式：泳池（困难）"; break;
		case 7: text = "生存模式：泳池（无尽）"; break;
		case 8: text = "生存模式：旅行"; break;
		case 9: text = "生存模式：浓雾"; break;
		case 10: text = "生存模式：浓雾（困难）"; break;
		case 11: text = "生存模式：塔防无尽"; break;
		case 12: text = "生存模式：旅行（守护）"; break;
		case 13: text = "生存模式：屋顶"; break;
		case 14: text = "生存模式：屋顶（困难）"; break;
		case 15: text = "生存模式：超级随机（无尽）"; break;
		case 16: text = "生存模式：旅行（炼狱）"; break;
		case 17: text = "生存模式：白天（无尽）"; break;
		case 18: text = "生存模式：黑夜（无尽）"; break;
		case 19: text = "生存模式：浓雾（无尽）"; break;
		case 20: text = "生存模式：屋顶（无尽）"; break;
		case 21: text = "生存模式：旅行（轮回）"; break;
		case 22: text = "生存模式：无尽（超限）"; break;
		case 23: text = "生存模式：雪原（无尽）"; break;
		case 24: text = "生存模式：旅行（极速版）"; break;
		case 25: text = "生存模式：旅行（随机）"; break;
		case 26: text = "生存模式：旅行（无尽随机）"; break;
		case 27: text = "生存模式：反转泳池（无尽）"; break;
		case 28: text = "生存模式：大型泳池（无尽）"; break;
		case 29: text = "生存模式：屋顶泳池（无尽）"; break;
		case 30: text = "生存模式：旅行（进化）"; break;
		case 31: text = "生存模式：塔防无尽（白天）"; break;
		case 32: text = "生存模式：塔防无尽（黑夜）"; break;
		case 33: text = "生存模式：泳池无尽（危机）"; break;
		case 34: text = "生存模式：旅行（炼狱诅咒）"; break;
		case 35: text = "生存模式：旅行（炼狱2）"; break;
		case 36: text = "生存模式：旅行（炼狱诅咒2）"; break;
		case 37: text = "生存模式：旅行（投资）"; break;
		case 38: text = "生存模式：旅行（投资2）"; break;
		case 39: text = "生存模式：泳池无尽（安逸）"; break;
		case 40: text = "生存模式：自定义旅行"; break;
		case 41: text = "生存模式：超级叠叠乐"; break;
		default:
			text = GameLevel.LevelManager.TryGetLevelData(LevelType.Survival, level, out var ld) && ld != null && !string.IsNullOrWhiteSpace(ld.Name)
				? $"生存模式：{ld.Name}"
				: $"生存模式：{level}";
			break;
		}
		if (Board.Instance != null && Board.Instance.theCurrentSurvivalRound > 1)
			text += $" {Board.Instance.theCurrentSurvivalRound - 1}轮已经完成";
		return text;
	}

	private static string CleanExploreName(string rawName, int level)
	{
		string name = rawName ?? string.Empty;
		if (name.StartsWith("level", System.StringComparison.OrdinalIgnoreCase))
		{
			int dash = name.IndexOf('-');
			if (dash > 0 && dash + 1 < name.Length)
				name = name.Substring(dash + 1);
		}
		int vIdx = name.IndexOf("4.", System.StringComparison.Ordinal);
		if (vIdx > 0) name = name.Substring(0, vIdx).Trim();
		if (string.IsNullOrWhiteSpace(name))
			name = Lawnf.GetName(level);
		return $"探索模式：{name}";
	}

	private static string ResolveLevelTitle()
	{
		int bt = GameAPP.theBoardType;
		int lvl = GameAPP.theBoardLevel;
		if (bt == GameLevel.RogueShooting.ShootingManager.TouchBoardType)
			return $"关卡：{Mathf.Max(1, lvl)}";
		if (bt == 0) return $"冒险模式：第{lvl}关";
		if (bt == 1)
		{
			if (lvl > 39 && GameLevel.LevelManager.TryGetLevelData(LevelType.Challenge, lvl, out var chLd) && chLd != null && !string.IsNullOrWhiteSpace(chLd.Name))
				return chLd.Name;
			return ResolveChallengeTitle(lvl);
		}
		if (bt == 3) return ResolveSurvivalTitle(lvl);
		if (bt == (int)LevelType.Explore)
		{
			string raw = GameLevel.LevelManager.TryGetLevelData(LevelType.Explore, lvl, out var exLd) && exLd != null ? exLd.Name : Lawnf.GetName(lvl);
			return CleanExploreName(raw, lvl);
		}
		if (bt == (int)LevelType.TowerLevel) return $"塔防模式：第{lvl}关";
		if (GameLevel.LevelManager.TryGetLevelData((LevelType)bt, lvl, out var ld) && ld != null && !string.IsNullOrWhiteSpace(ld.Name))
			return ld.Name;
		if (bt == (int)LevelType.IZ) return $"我是僵尸：第{lvl}关";
		if (bt == (int)LevelType.TravelAdvanture) return $"旅行冒险：第{lvl}关";
		if (bt == (int)LevelType.SkinLevel) return $"皮肤挑战：第{lvl}关";
		if (bt == (int)LevelType.AbyssRealm) return $"深渊：第{lvl}关";
		if (bt == (int)LevelType.NewAdvanture) return lvl <= 9 ? $"雪原：第{lvl}关" : $"夜雪：第{lvl - 9}关";
		if (bt == (int)LevelType.CustomLevel) return $"自定义关卡：{lvl}";
		return $"关卡：{lvl}";
	}

	private void SetUniqueText(TextMeshProUGUI[] T)
	{
		if (T == null || T.Length == 0) return;
		ChangeString(T, ResolveLevelTitle());
	}

	private void ChangeString(TextMeshProUGUI[] T, string name)
	{
		for (int i = 0; i < T.Length; i++)
		{
			T[i].text = name;
		}
	}
}
