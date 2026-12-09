using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public partial class InitBoard : MonoBehaviour
{
	public const string PlantHudPath = "ui/prefabs/InGameUI";
	public const string ZombieHudPath = "ui/prefabs/InGameUI_IZ";

	public GameObject theInGameUI;

	private Board board;

	public static InitBoard Instance;

	private void Awake()
	{
		Instance = this;
		board = Board.Instance;
		InitSelectUI();
		board.theMaxWave = InitZombieList.theMaxWave;
		UniqueBoardSettings(board);
		LoonManager.ShowLaunchLine(board);
		StartInit();
	}

	public void StartInit()
	{
		// Survival rounds reuse this component but each intro must finish once.
		CancelInvoke(nameof(ReadySetPlant));
		_readySetPlantStarted = false;
		Camera camera = Camera.main;
		if (IOSDisplayAdapter.UsesLetterbox && camera.orthographic && BoardViewportController.UsesStandardBattleFrame(board))
			camera.orthographicSize = IOSDisplayAdapter.EffectiveBattleOrthoSize;
		bool hasBattleFrame = BoardViewportController.TryGetBattleCameraPosition(camera, out var frame);
		if (board.isIZ)
		{
			camera.transform.position = hasBattleFrame ? frame
				: new Vector3(0f, camera.transform.position.y, camera.transform.position.z);
			StartCoroutine(CompleteIZIntro());
			return;
		}
		InitZombieFromList();
		if (IsFruitNinjaLevel)
		{
			camera.transform.position = hasBattleFrame ? frame : new Vector3(0f, 0f, -200f);
			StartCoroutine(FastTrackFruitNinjaIntro());
			return;
		}
		if (IsMaLiangLevel)
		{
			camera.transform.position = hasBattleFrame ? frame : new Vector3(0f, 0f, -200f);
			StartCoroutine(FastTrackMaLiangIntro());
			return;
		}
		camera.transform.position = hasBattleFrame
			? new Vector3(frame.x - 1.25f, frame.y, -200f)
			: new Vector3(-1f, 0f, -200f);
		Invoke("StartMoveRight", 1f);
	}

	private IEnumerator CompleteIZIntro()
	{
		// The level binds its I-Zombie card callbacks in Board.Start.
		yield return null;
		if (_readySetPlantStarted || board == null || board != Board.Instance || theInGameUI == null
			|| board.theInGameUI != theInGameUI || GameAPP.canvas == null)
			yield break;
		_readySetPlantStarted = true;

		theInGameUI.transform.SetParent(GameAPP.canvas.transform, false);
		InGameHudControls.Stretch((RectTransform)theInGameUI.transform);
		GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
		board.droppedAwardOrOver = false;
		int scene = UIMgr.GetSceneType(GameAPP.theBoardType, GameAPP.theBoardLevel);
		GameAPP.ChangeLawnMusic(scene, System.Array.IndexOf(board.roadType, 1) >= 0);
		if (board.boardTag.enableTravelBuff)
			TravelMgr.Instance?.OnGameStart(board);
		if (GameLevel.LevelManager.TryGetLevelData(out var level) && level != null)
			level.OnAnimUIOver(board);
	}

	private IEnumerator FastTrackMaLiangIntro()
	{
		yield return null;
		if (this == null || board == null) yield break;
		StartCoroutine(DecreaseVolume());
		PrepareFastTrackHud();
		StartMowerIntro();
		ReadySetPlant();
	}

	private IEnumerator FastTrackFruitNinjaIntro()
	{
		yield return null;
		if (this == null || board == null || board != Board.Instance || _readySetPlantStarted) yield break;
		_readySetPlantStarted = true;
		var fade = StartCoroutine(DecreaseVolume());
		PrepareFastTrackHud();
		StartMowerIntro();
		// The battle track reuses the intro AudioSource.
		if (fade != null) StopCoroutine(fade);
		AnimUIOver.CompleteIntro(board);
		GameAPP.ChangeMusic(13);
	}

	private void PrepareFastTrackHud()
	{
		if (theInGameUI != null && GameAPP.canvas != null)
		{
			theInGameUI.transform.SetParent(GameAPP.canvas.transform, false);
			if (InGameUIMgr.Instance != null && InGameUIMgr.Instance.UsesAuthoredHud)
				InGameHudControls.Stretch((RectTransform)theInGameUI.transform);
			if (InGameUIMgr.Instance != null && InGameUIMgr.Instance.LevelName1 != null)
			{
				if (InGameUIMgr.Instance.LevelName1.TryGetComponent<TextMeshProUGUI>(out var label))
				{
					var c = label.color;
					c.a = 0f;
					label.color = c;
				}
				if (InGameUIMgr.Instance.LevelName1.transform.childCount > 0 &&
					InGameUIMgr.Instance.LevelName1.transform.GetChild(0).TryGetComponent<TextMeshProUGUI>(out var shadow))
				{
					var c = shadow.color;
					c.a = 0f;
					shadow.color = c;
				}
			}
		}
	}

	private void StartMoveRight()
	{
		var hud = InGameUIMgr.Instance;
		if (!hud.UsesAuthoredHud && hud.Bottom != null)
		{
			var selection = (RectTransform)hud.Bottom.transform;
			selection.anchoredPosition = new Vector2(selection.anchoredPosition.x, -525f);
			hud.Bottom.SetActive(true);
		}
		Camera camera = Camera.main;
		// Pan right to x=4.6 so the preview zombies spawned at x=9.2..11.4 stay cleanly inside the viewport.
		Vector3 endPos = BoardViewportController.TryGetBattleCameraPosition(camera, out var frame)
			? new Vector3(Mathf.Max(4.6f, frame.x + 3.6f), frame.y, camera.transform.position.z)
			: new Vector3(4.6f, camera.transform.position.y, camera.transform.position.z);
		float speed = 5f;
		StartCoroutine(MoveObject(endPos, speed, "right", Camera.main.gameObject));
	}

	private void StartMoveLeft()
	{
		var hud = InGameUIMgr.Instance;
		if (hud.Bottom != null) hud.Bottom.SetActive(false);
		Camera camera = Camera.main;
		Vector3 endPos = BoardViewportController.TryGetBattleCameraPosition(camera, out var frame)
			? frame : new Vector3(0f, camera.transform.position.y, camera.transform.position.z);
		float speed = 5f;
		StartCoroutine(MoveObject(endPos, speed, "left", Camera.main.gameObject));
	}

	private IEnumerator MoveObject(Vector3 endPos, float speed, string direction, GameObject obj)
	{
		Vector3 startPos = obj.transform.position;
		float moveTime = Vector3.Distance(startPos, endPos) / speed;
		float elapsedTime = 0f;
		GameObject levelText = InGameUIMgr.Instance.LevelName1;
		Color col1 = Color.black;
		Color col2 = Color.white;
		while (elapsedTime < moveTime)
		{
			obj.transform.position = Vector3.Lerp(startPos, endPos, EaseInOut(elapsedTime / moveTime));
			if (direction == "right")
			{
				if (col1.a > 0f)
				{
					col1.a -= Time.deltaTime;
					col2.a -= Time.deltaTime;
				}
				else
				{
					col1.a = 0f;
					col2.a = 0f;
				}
				if (levelText.TryGetComponent<TextMeshProUGUI>(out var label)) label.color = col1;
				if (levelText.transform.childCount > 0 &&
					levelText.transform.GetChild(0).TryGetComponent<TextMeshProUGUI>(out var shadow)) shadow.color = col2;
			}
			elapsedTime += Time.deltaTime;
			yield return null;
		}
		Camera.main.transform.position = endPos;
		MoveOverEvent(direction);
	}

	private void MoveOverEvent(string direction)
	{
		if (direction == "right")
		{
			if (CheckIfOptionalCard())
			{
				GameAPP.theGameStatus = 3;
				ShowUI();
			}
			else
			{
				Invoke("StartMoveLeft", 1f);
			}
		}
		else
		{
			if (!(direction == "left"))
			{
				return;
			}
			StartCoroutine(DecreaseVolume());
			theInGameUI.transform.SetParent(GameAPP.canvas.transform, false);
			if (InGameUIMgr.Instance.UsesAuthoredHud)
				InGameHudControls.Stretch((RectTransform)theInGameUI.transform);
			StartMowerIntro();
			Invoke("ReadySetPlant", 0.5f);
		}
	}

	private IEnumerator DecreaseVolume()
	{
		if (GameAPP.gameAPP == null || !GameAPP.gameAPP.TryGetComponent<AudioSource>(out var audio)) yield break;
		while (audio.volume > 0f)
		{
			audio.volume = Mathf.Max(0f, audio.volume - Time.deltaTime);
			yield return null;
		}
	}

	private bool _readySetPlantStarted;

	private void ReadySetPlant()
	{
		if (_readySetPlantStarted) return;
		_readySetPlantStarted = true;
		AddCard();
		if (IsTravelRogueLevel || IsMaLiangLevel || IsEndlessShootingLevel || IsFruitNinjaLevel)
		{
			// These modes supply their own starting cards and opening interaction.
			AnimUIOver.CompleteIntro(board);
			return;
		}
		GameAPP.PlaySound(31);
		Object.Instantiate(Resources.Load<GameObject>("board/rsp/StartPlantPrefab")).transform.SetParent(base.transform);
	}

	private void StartMowerIntro()
	{
		if (board == null || board.isEndless || board.isTowerDefense || board.boardTag.disableMower
			|| board.theCurrentSurvivalRound > 1 || !board.TryGetComponent<CreateMower>(out var mowerSpawner))
			return;

		mowerSpawner.SetMower(board.roadType);
		// Layouts already place mowers at their lane entrance. The legacy spawn uses a staging position.
		if (board.SceneLayout != null) return;

		foreach (var mower in board.mowerArray)
			if (mower != null) StartCoroutine(MoveMowers(mower));
	}

	private IEnumerator MoveMowers(GameObject mower)
	{
		while (mower != null && mower.transform.localPosition.x < 4f)
		{
			Vector3 position = mower.transform.localPosition;
			position.x = Mathf.MoveTowards(position.x, 4f, Time.deltaTime * 3f);
			mower.transform.localPosition = position;
			yield return null;
		}
	}

	private float EaseInOut(float t)
	{
		if (!(t < 0.5f))
		{
			return 1f - 2f * (1f - t) * (1f - t);
		}
		return 2f * t * t;
	}

	private static bool IsTravelRogueLevel => GameAPP.theBoardType == (int)LevelType.Survival
		&& GameAPP.theBoardLevel == (int)SurvivalLevel.TravelRogue;

	private static bool IsMaLiangLevel => GameAPP.theBoardType == (int)LevelType.Challenge
		&& GameAPP.theBoardLevel == (int)ChallengeLevel.MaLiang;

	private static bool IsEndlessShootingLevel => (GameAPP.theBoardType == (int)LevelType.Survival
		&& GameAPP.theBoardLevel == (int)SurvivalLevel.UltimateEndless)
		|| (GameAPP.theBoardType == (int)LevelType.Challenge
		&& GameAPP.theBoardLevel == (int)ChallengeLevel.EndlessShooting)
		|| (Board.Instance != null && Board.Instance.GetComponent<EndlessShooting>() != null);

	private bool IsFruitNinjaLevel => board != null && board.boardTag.isFruitNinjia;

	private bool CheckIfOptionalCard() => !IsTravelRogueLevel && !IsMaLiangLevel && !IsEndlessShootingLevel
		&& !IsFruitNinjaLevel
		&& !board.boardTag.isTreasure && !board.boardTag.isLoonGame && !board.boardTag.isConvey
		&& !board.boardTag.billiardBall && !board.boardTag.isBrick
		&& !board.disableSelectCard && !board.boardTag.isDrawCards && !board.boardTag.Iz_ai && !board.boardTag.pvpRandom;

	public void InitSelectUI()
	{
		var mountedHud = board != null ? board.theInGameUI : null;
		if (board != null && board.isIZ && mountedHud != null && mountedHud.TryGetComponent<InGameUI_IZ>(out _))
			theInGameUI = mountedHud;
		else
			theInGameUI = MountLevelHud(board, GameAPP.canvasUp.transform);
		// Preselection and fixed battle decks belong to the newly mounted bank.
		_preSelectApplied = false;
		_battleCardsAdded = false;
		// BindBoard populates the dedicated I-Zombie slots from the level deck.
		if (board != null && board.isIZ) return;
		if (GameAPP.theBoardType == (int)LevelType.Challenge && GameAPP.theBoardLevel == (int)ChallengeLevel.IamZombieBoss)
		{
			GameLevel.IamZombieBoss.BuildHand(this);
			_preSelectApplied = true;
		}
		else PreSelectCard();
		if (board.boardTag.pvpRandom)
			board.GetComponentInChildren<PVPRandomManager>()?.BuildHand(this);
		if (board != null && (!CheckIfOptionalCard() || GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame))
			AddCard();
		if (board.boardTag.isDrawCards && board.TryGetComponent<DrawCardManager>(out var draws)) draws.BindHand(this);
	}

	public static GameObject MountLevelHud(Board target, Transform canvas)
	{
		if (target == null || canvas == null) return null;
		var asset = Resources.Load<GameObject>(target.isIZ ? ZombieHudPath : PlantHudPath);
		if (asset == null) return null;
		if (target.theInGameUI != null)
		{
			target.theInGameUI.SetActive(false);
			if (Application.isPlaying) Destroy(target.theInGameUI);
			else DestroyImmediate(target.theInGameUI);
		}
		var view = Instantiate(asset, canvas, false);
		view.name = asset.name;
		InGameHudControls.Stretch((RectTransform)view.transform);
		target.theInGameUI = view;
		if (target.isIZ)
			view.GetComponent<InGameUI_IZ>().BindBoard();
		else
			view.AddComponent<InGameUIMgr>();
		return view;
	}

	private void OnDestroy()
	{
		if (Instance == this) Instance = null;
		if (theInGameUI != null && Application.isPlaying) Destroy(theInGameUI);
	}

	private IEnumerator MoveDirection(GameObject obj, float distance, int direction)
	{
		float duration = 0.2f;
		Vector3 endPosition = new Vector3(0f, 0f, 0f);
		Vector3 startPosition = obj.GetComponent<RectTransform>().anchoredPosition;
		switch (direction)
		{
		case 0:
			endPosition = obj.GetComponent<RectTransform>().anchoredPosition - Vector2.up * distance;
			break;
		case 1:
			endPosition = obj.GetComponent<RectTransform>().anchoredPosition + Vector2.up * distance;
			break;
		}
		float elapsedTime = 0f;
		while (elapsedTime < duration)
		{
			obj.GetComponent<RectTransform>().anchoredPosition = Vector2.Lerp(startPosition, endPosition, elapsedTime / duration);
			elapsedTime += Time.deltaTime;
			yield return null;
		}
		obj.GetComponent<RectTransform>().anchoredPosition = endPosition;
	}

	private void ShowUI()
	{
		if (InGameUIMgr.Instance.UsesAuthoredHud)
		{
			InGameUIMgr.Instance.SetSelectionHud(true);
			return;
		}
		InGameUIMgr.Instance.LevelName1.SetActive(value: false);
		InGameUIMgr.Instance.BackToMenu.SetActive(value: true);
		StartCoroutine(MoveDirection(InGameUIMgr.Instance.SeedBank, 79f, 0));
		StartCoroutine(MoveDirection(InGameUIMgr.Instance.Bottom, 525f, 1));
	}

	public void RemoveUI()
	{
		GameAPP.theGameStatus = 2;
		if (InGameUIMgr.Instance.UsesAuthoredHud)
		{
			InGameUIMgr.Instance.SetSelectionHud(false);
			Invoke("StartMoveLeft", 0.5f);
			return;
		}
		StartCoroutine(MoveDirection(InGameUIMgr.Instance.Bottom, 525f, 0));
		Invoke("StartMoveLeft", 0.5f);
		for (int i = 0; i < theInGameUI.GetComponent<InGameUIMgr>().seed.Length; i++)
		{
			if (theInGameUI.GetComponent<InGameUIMgr>().seed[i] != null && theInGameUI.GetComponent<InGameUIMgr>().seed[i].transform.childCount != 0)
			{
				theInGameUI.GetComponent<InGameUIMgr>().seed[i].transform.GetChild(0).transform.GetChild(3).gameObject.SetActive(value: true);
			}
		}
		theInGameUI.transform.GetChild(8).gameObject.SetActive(value: false);
	}

	private void InitZombieFromList()
	{
		var ids = InitZombieList.zombieTypeList.Where(id => id >= 0).ToArray();
		// Keep preview zombies inside the visible right-hand staging area at closer battle ortho sizes.
		var positions = RandomVectorGenerator.GenerateRandomVectors(ids.Length, 9.2f, 11.4f, -3.4f, 1.0f);
		var lineup = new List<GameObject>(ids.Length);
		for (int i = 0; i < ids.Length; i++)
		{
			var preview = ZombiePreview.CreateLineup(ids[i], board.transform);
			if (preview == null) continue;
			preview.transform.position = ids[i] == 14 ? new Vector2(10f, -1.5f) : positions[i];
			lineup.Add(preview);
		}
		int baseLayer = 0;
		foreach (var preview in lineup.OrderByDescending(unit => (unit.transform.Find("Shadow") ?? unit.transform).position.y))
		{
			baseLayer += 40;
			ResetLayer(preview, baseLayer);
		}
	}

	private void ResetLayer(GameObject obj, int baseLayer)
	{
		if (obj.name == "Shadow")
		{
			return;
		}
		if (obj.TryGetComponent<SpriteRenderer>(out var component))
		{
			component.sortingOrder += baseLayer;
		}
		if (obj.transform.childCount == 0)
		{
			return;
		}
		foreach (Transform item in obj.transform)
		{
			ResetLayer(item.gameObject, baseLayer);
		}
	}

	private void UniqueBoardSettings(Board board)
	{
		if (GameAPP.theBoardType == 1)
		{
			int theBoardLevel = GameAPP.theBoardLevel;
			if (theBoardLevel == 15 || theBoardLevel == 17 || theBoardLevel == 39)
			{
				board.theSun = 1000;
			}
		}
	}

	public CardUI CreateCard(MixData.PlantType theSeedType, bool shadow = true, bool quick = false)
		=> CreateCard((int)theSeedType, shadow, quick);

	public CardUI CreateCard(FunctionCardType functionCardType, bool quick = false)
	{
		var card = SpecialCard.GetCard(functionCardType);
		if (card == null)
		{
			var go = new GameObject($"SpecialCard_{functionCardType}");
			if (InGameUI.Instance != null)
				go.transform.SetParent(InGameUI.Instance.transform, false);
			for (int i = 0; i < 4; i++)
				new GameObject($"Child_{i}").transform.SetParent(go.transform, false);
			card = go.AddComponent<SpecialCard>();
			card.theCardType = functionCardType;
		}
		else if (InGameUI.Instance != null)
		{
			Transform targetParent = InGameUI.Instance.transform;
			if (InGameUI.Instance.seed != null)
			{
				foreach (var slot in InGameUI.Instance.seed)
				{
					if (slot != null && slot.GetComponentInChildren<CardUI>(true) == null)
					{
						targetParent = slot.transform;
						var hud = InGameUIMgr.Instance;
						int index = hud != null ? System.Array.IndexOf(hud.seed, slot) : -1;
						if (index >= 0 && index < hud.cardOnBank.Length)
						{
							hud.cardOnBank[index] = card.gameObject;
							card.theNumberInCardSort = index;
						}
						break;
					}
				}
			}
			if (targetParent != InGameUI.Instance.transform
				&& InGameUI.Instance.TryGetComponent<InGameUIMgr>(out var hudMgr) && hudMgr.UsesAuthoredHud)
				InGameUIMgr.CenterAuthoredCard(card.gameObject, targetParent);
			else
				card.transform.SetParent(targetParent, false);
		}
		card.preSelected = true;
		card.isSelected = true;
		card.isAvailable = true;
		if (InGameUI.Instance != null)
		{
			InGameUI.Instance.cards ??= new System.Collections.Generic.HashSet<CardUI>();
			InGameUI.Instance.cards.Add(card);
		}
		return card;
	}

	public IZECard CreateCard(ZombieType theSeedType, bool shadow = true) => CreateZombieCard(theSeedType);

	internal IZECard CreateZombieCard(ZombieType theSeedType, int? cost = null)
	{
		IZECard card = null;
		var prefab = Resources.Load<GameObject>("items/ZombieCard");
		GameObject go = prefab != null ? UnityEngine.Object.Instantiate(prefab) : new GameObject($"ZombieCard_{(int)theSeedType}");
		if (InGameUI_IZ.Instance != null)
			go.transform.SetParent(InGameUI_IZ.Instance.transform, false);
		else if (InGameUIMgr.Instance != null && InGameUIMgr.Instance.seed != null)
		{
			// Plant packets fill the bank from the left. Reserve zombie slots from the right.
			var slot = InGameUIMgr.Instance.seed.LastOrDefault(holder => holder != null
				&& holder.GetComponentInChildren<CardUI>(true) == null
				&& holder.GetComponentInChildren<IZECard>(true) == null);
			if (slot != null) InGameUIMgr.CenterAuthoredCard(go, slot.transform);
		}
		else if (Board.Instance != null)
			go.transform.SetParent(Board.Instance.transform, false);
		card = go.GetComponent<IZECard>();
		if (card == null)
		{
			card = go.AddComponent<IZECard>();
		}
		card.SetZombieType(theSeedType);
		if (board != null && board.boardTag.zombieBattle) ZombieBattleManager.BindCard(card);
		if (cost.HasValue) card.theZombieCost = cost.Value;
		if (InGameUI_IZ.Instance != null)
		{
			InGameUI_IZ.Instance.zombieCards ??= new System.Collections.Generic.List<IZECard>();
			InGameUI_IZ.Instance.zombieCards.Add(card);
		}
		return card;
	}

	public CardUI CreateCard(int theSeedType, bool shadow = true, bool quick = false)
		=> CreateCard(theSeedType, shadow, quick, reuseExisting: true);

	internal CardUI CreateCard(int theSeedType, bool shadow, bool quick, bool reuseExisting)
	{
		var mgr = InGameUIMgr.Instance;
		if (mgr == null && theInGameUI != null)
		{
			mgr = theInGameUI.GetComponent<InGameUIMgr>();
		}
		if (mgr != null)
		{
			var card = mgr.CreateAndAddCard(theSeedType, shadow, quick, reuseExisting);
			if (card != null) return card;
		}
		return null;
	}

	public CardUI PreSelect(MixData.PlantType theSeedType)
		=> PreSelectCardInternal((int)theSeedType, allowDuplicates: false);

	internal CardUI PreSelectCardInternal(int seedType, bool allowDuplicates, int? overrideCost = null)
	{
		if (GameAPP.plantPrefab != null && seedType > 32 && GameAPP.plantPrefab[seedType] == null)
			return null;
		CardUI card = CreateCard(seedType, shadow: true, quick: true, reuseExisting: !allowDuplicates);
		if (card != null)
		{
			card.preSelected = true;
			card.isSelected = true;
			if (overrideCost.HasValue)
				card.theSeedCost = overrideCost.Value;
		}
		if (InGameUIMgr.Instance != null)
		{
			foreach (var libCard in InGameUIMgr.Instance.GetComponentsInChildren<CardUI>(true))
			{
				if (libCard != null && !libCard.isSelected && libCard.theSeedType == seedType
					&& libCard.transform.parent != null && libCard.transform.parent.name != "Cards")
				{
					libCard.preSelected = true;
					libCard.isSelected = true;
					break;
				}
			}
		}
		return card;
	}
}
