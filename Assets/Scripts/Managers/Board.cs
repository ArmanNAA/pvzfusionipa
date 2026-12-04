using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public partial class Board : MonoBehaviour
{
	public static Board Instance;

	public GameObject[] plantArray = new GameObject[256];

	public List<Bullet> bulletArray = new List<Bullet>();

	public List<GameObject> zombieArray = new List<GameObject>();

	public GameObject[] coinArray = new GameObject[1024];

	public GameObject[] griditemArray = new GameObject[256];

	public GameObject[] mowerArray = new GameObject[6];

	public GameObject[] fireLineArray = new GameObject[6];

	public float[] iceRoadX = new float[6] { 15f, 15f, 15f, 15f, 15f, 15f };

	public float[] iceRoadFadeTime = new float[6];

	public int[] roadType = new int[6];

	public int[,] boxType = new int[10, 6];

	public int theSun = 500;

	public int theCurrentNumOfZombieUncontroled;

	public int theTotalNumOfZombie;

	public int theTotalNumOfCoin;

	public float time;

	public float theFallingSunCountDown = 7.5f;

	public float newZombieWaveCountDown = 15f;
	public bool eventWaveCountdownPaused;

	public float nextZombieWaveCountDown = 30f;

	private float hugeWaveCountDown;

	private bool isHugeWave;

	public int theWave;

	public int theMaxWave;

	[SerializeField, UnityEngine.Serialization.FormerlySerializedAs("theSurvivalMaxRound")]
	private int survivalMaxRound;

	public int theSurvivalMaxRound
	{
		get => GameAPP.config?.realEndless == true && (isEndless || boardTag.isEndless) ? int.MaxValue : survivalMaxRound;
		set => survivalMaxRound = value;
	}

	public int lockedDifficulty = -1;

	public UnityEngine.Events.UnityEvent DieEvent = new UnityEngine.Events.UnityEvent();

	public int showPlantHealth;
	public bool showBulletDamage;
	private InGameText openingTutorialToast;
	private string previousToastText;

	public bool fallSun = true;

	private bool randomMixReady;

	public void UpdateRandomData(bool showText = false)
	{
		MixData.UpdateRandomMix();
		randomMixReady = true;
		if (showText)
			InGameText.Instance?.ShowText("配方已更新", 5f, -400f);
	}

	public int theCurrentSurvivalRound;

	public bool isEndless;

	public bool isTravel;

	public int currentBulletNum;

	public float zombieTotalHealth;

	public float zombieCurrentHealth;

	public float zombieHealthUpdater;

	public int musicType;

	public float holdOnTime;

	public float lastRandomBuffTime;
	private int nextMaLiangWaveReady = -1;
	internal bool AutoMaLiangWave { get; set; }
	internal bool IsMaLiangBoard => GameAPP.theBoardType == (int)LevelType.Challenge
		&& GameAPP.theBoardLevel == (int)ChallengeLevel.MaLiang;
	internal bool CanStartMaLiangWave => nextMaLiangWaveReady == theWave && theWave > 0 && theWave < theMaxWave
		&& GameAPP.theGameStatus == 0 && !over && Time.timeScale > 0f && newZombieWaveCountDown > 0f
		&& !isHugeWave && !eventWaveCountdownPaused && !boardTag.disableSummonZombie && iceDoomFreezeTime <= 0f;

	public float iceDoomFreezeTime;

	public bool isIZ;

	public bool isNight;

	public int roadNum = 5;

	public GameObject theInGameUI;

	public CreateZombie createZombie;

	public CreatePlant createPlant;

	public bool droppedAwardOrOver;

	public bool freeCD;

	public bool isEveStart;

	public bool isEveStarted;

	private float eveCountDown;

	private float eveCurrentTime;

	public bool[] disAllowSetZombie = new bool[5];

	public bool isAutoEve;

	public bool isScaredyDream;

	public bool isTowerDefense;

	public GridSystem gridSystem;

	public GameLevel.Scene.BoardSceneLayout SceneLayout { get; private set; }

	public bool IsPool => SceneLayout?.IsPool ?? System.Array.IndexOf(roadType, 1) >= 0;

	internal void ApplySceneLayout(GameLevel.Scene.BoardSceneLayout layout)
	{
		SceneLayout = layout;
		roadNum = layout.Rows;
		boxType = new int[layout.Columns, layout.Rows];
		roadType = new int[layout.Rows];
		mowerArray = new GameObject[layout.Rows];
		fireLineArray = new GameObject[layout.Rows];
		iceRoadX = new float[layout.Rows];
		iceRoadFadeTime = new float[layout.Rows];
		disAllowSetZombie = new bool[layout.Rows];
		for (int row = 0; row < layout.Rows; row++)
		{
			iceRoadX[row] = ClearedIceRoadX;
			roadType[row] = layout.LaneType(row);
			for (int column = 0; column < layout.Columns; column++)
				boxType[column, row] = layout.LegacyTileAt(column, row);
		}

		isNight = boardTag.isNight = layout.IsNight;
		boardTag.isRoof = layout.IsRoof;
		boardTag.isBigMap = layout.Columns > 10 || layout.Rows > 6 || layout.Type == SceneType.BigPool;
		boardTag.freeCamera = layout.HorizontalPan;
		boardTag.isTowerDefence = layout.Type == SceneType.ClassicTowerLawn || layout.Type == SceneType.ClassicTowerLawn2;
		if (layout.IsPool)
			theSun = 250;
		else if (layout.IsNight)
			theSun = 150;
	}

	internal SaveMgr.RoundCheckpoint entryTravelCheckpoint;
	internal SceneType? nextTravelScene;

	internal int VisualRow(int row)
	{
		int rows = SceneLayout != null ? SceneLayout.Rows : roadNum;
		return rows <= 6
			? Mathf.Clamp(row, 0, 5)
			: Mathf.Clamp(Mathf.RoundToInt(row * 5f / (rows - 1)), 0, 5);
	}

	internal float ClearedIceRoadX => SceneLayout == null ? 15f : Mathf.Max(15f, SceneLayout.Bounds.xMax + 2f);


	public int globalLightLevel;

	public GridSystem EnsureGridSystem()
	{
		gridSystem = GridSystem.GetOrCreate(this);
		return gridSystem;
	}

	public void AddLightLevel(int delta)
	{
		globalLightLevel += delta;
	}

	public void AddLightLevel(int column, int row, int delta)
	{
		GridSystem gs = EnsureGridSystem();
		BoardGrid g = gs != null ? gs.GetGrid(column, row) : null;
		if (g != null)
		{
			g.lightLevel += delta;
		}
	}

	public void TempAddLightLevel(float duration, int delta = 1)
	{
		if (duration <= 0f || delta == 0) return;
		AddLightLevel(delta);
		if (gameObject.activeInHierarchy)
			StartCoroutine(TempLightLevelRoutine(duration, delta));
	}

	private System.Collections.IEnumerator TempLightLevelRoutine(float duration, int delta)
	{
		yield return new WaitForSeconds(duration);
		AddLightLevel(-delta);
	}

	internal static void TrackInstance(ref GameObject[] instances, GameObject instance)
	{
		for (int i = 0; i < instances.Length; i++)
		{
			if (instances[i] == null)
			{
				instances[i] = instance;
				return;
			}
		}

		int index = instances.Length;
		System.Array.Resize(ref instances, Mathf.Max(1, checked(index * 2)));
		instances[index] = instance;
	}

	private void Awake()
	{
		ModeLifecycle.Attach(this);
		Instance = this;
		showBulletDamage = GameAPP.config?.showBulletDamage == true;
		if (GameAPP.developerMode)
		{
			freeCD = true;
		}
		createZombie = this.AddComponent<CreateZombie>();
		createPlant = this.AddComponent<CreatePlant>();
		this.AddComponent<CreateCoin>();
		this.AddComponent<CreateBullet>();
		this.AddComponent<Mouse>();
		this.AddComponent<CreateMower>();
		this.AddComponent<PoolMgr>();
		EnsureDamageReporter();
		if (GameLevel.LevelManager.TryGetLevelData(out var levelDataAwake) && levelDataAwake != null)
		{
			this.sceneType = levelDataAwake.SceneType;
			MapData_cs.SceneSettings(this, this.sceneType);
			levelDataAwake.OnBoardAwake(this);
		}
		if (GameAPP.theBoardType == (int)LevelType.Survival && TravelMgr.IsLegacyPreset(GameAPP.theBoardLevel))
		{
			isTravel = boardTag.isTravel = boardTag.enableTravelBuff = boardTag.enableTravelPlant = true;
			entryTravelCheckpoint = SaveMgr.ReadRound(GameAPP.theBoardLevel);
			TravelMgr.EnsureInstance(this).PrepareLegacyPreset(this, GameAPP.theBoardLevel, entryTravelCheckpoint);
			if (SceneLayout != null) this.sceneType = SceneLayout.Type;
		}
		InGameText.EnsureToastHost();
		if (SceneLayout != null)
		{
			EnsureGridSystem();
			return;
		}
		int sceneType = UIMgr.GetSceneType(GameAPP.theBoardType, GameAPP.theBoardLevel);
		if (!UIMgr.LevelTutorialsDisabled)
			Object.Instantiate(Resources.Load<GameObject>("ui/ingamemenu/Tutor"), GameAPP.canvasUp.transform).name = "Tutor";
		switch (sceneType)
		{
		case 6:
			roadNum = 6;
			break;
		case 7:
			theSun = 150;
			isNight = true;
			roadNum = 6;
			break;
		case 1:
			theSun = 150;
			isNight = true;
			break;
		case 2:
		{
			theSun = 250;
			roadNum = 6;
			roadType[2] = 1;
			roadType[3] = 1;
			for (int i = 0; i < boxType.GetLength(0); i++)
			{
				boxType[i, 2] = 1;
				boxType[i, 3] = 1;
			}
			break;
		}
		}
		if (GameAPP.theBoardType == 1)
		{
			switch (GameAPP.theBoardLevel)
			{
			case 25:
			case 26:
				isScaredyDream = true;
				break;
			case 35:
			case 36:
				TowerMgr.SetBox(GameAPP.theBoardLevel);
				isTowerDefense = true;
				roadNum = 6;
				break;
			}
		}
		if (GameAPP.theBoardType == 2)
		{
			isNight = true;
		}
		EnsureGridSystem();
	}

	private void Start()
	{
		entryTravelCheckpoint = null;
		ModeLifecycle.Ready(this);
		if (UIMgr.LevelTutorialsDisabled) boardTag.isTutor = false;
		if (boardTag.isRandomMix2 && !randomMixReady)
			UpdateRandomData();
		if (SceneLayout != null)
		{
			SetPrePlants();
			if (GameLevel.LevelManager.TryGetLevelData(out var ldScene) && ldScene != null)
			{
				ldScene.OnBoardStart(this);
				return;
			}
		}
		if (isScaredyDream)
		{
			TrySetPrePlant(0, 3, 9);
		}
		if (isIZ)
		{
			theSun = 1000;
			if (GameAPP.theBoardLevel == 1)
			{
				if (!isAutoEve)
				{
					for (int i = 0; i < 5; i++)
					{
						for (int j = 0; j < 5; j++)
						{
							SetEvePlants(i, j);
						}
					}
				}
			}
			else
			{
				MixData.SetPlants(GameAPP.theBoardLevel);
			}
		}
		SetPrePlants();
		if (GameLevel.LevelManager.TryGetLevelData(out var ldStart) && ldStart != null)
		{
			ldStart.OnBoardStart(this);
		}
	}

	private void OnDestroy()
	{
		DieEvent?.Invoke();
		ModeLifecycle.OnBoardDestroyed(this);
		if (Instance == this) Instance = null;
		if (GameAPP.board == gameObject) GameAPP.board = null;
		ReleaseBoardService(ref CreatePlant.Instance);
		ReleaseBoardService(ref CreateZombie.Instance);
		ReleaseBoardService(ref CreateBullet.Instance);
		ReleaseBoardService(ref CreateCoin.Instance);
		ReleaseBoardService(ref Mouse.Instance);
		ReleaseBoardService(ref InitBoard.Instance);
	}

	private void ReleaseBoardService<T>(ref T service) where T : Component
	{
		if (service == null || service.gameObject == gameObject) service = null;
	}

	private void Update()
	{
		time += Time.deltaTime;
		if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.InInterlude && GameAPP.config?.autoEnterGame == true)
			InitBoard.Instance?.TryAutoEnterEndless(this);
		if (GameAPP.theBoardLevel != -1 && GameAPP.theGameStatus == 0)
		{
			if (isTravel && Lawnf.TravelAdvanced(1006) && InGameUI.Instance?.ShowCardBank is GameObject pack
				&& !pack.activeSelf && !boardTag.isConvey && !isIZ)
				pack.SetActive(true);
			boardEntity.board = this;
			boardEntity.Tick(Time.deltaTime);
			lastRandomBuffTime = Mathf.Max(0f, lastRandomBuffTime - Time.deltaTime);
			IceRoadUpdate();
			if (isIZ && isEveStart && !EveManager.ControlsRounds(this))
			{
				EveUpdate();
			}
			else if (!isIZ && !over)
			{
				LevelUpdate();
			}
			if (controlPlants.Count > 0)
			{
				ControledPlantUpdate();
			}
			TravelMgr.Instance?.OnUpdate();
			if (!over)
			{
				boardVicotry?.OnUpdate(this);
			}
		}
		if (GameAPP.developerMode)
		{
			theSun = 10000;
		}
	}

	private void LateUpdate()
	{
		RegisterLeftButtonsLayout();
		if (openingTutorialToast != null)
		{
			if (openingTutorialToast.TryGetComponent<TextMeshProUGUI>(out var text) && text.enabled
				&& text.text != previousToastText)
				openingTutorialToast.TimeOver();
			openingTutorialToast = null;
			previousToastText = null;
		}
		if (!droppedAwardOrOver || this != Instance || !UIMgr.UsesEasyTravel(this)) return;

		foreach (Transform child in transform)
		{
			if (!child.gameObject.activeSelf || !child.TryGetComponent<PrizeMgr>(out var prize) || !prize.isTrophy)
				continue;
			child.gameObject.SetActive(false);
			UIMgr.CompleteEasyTravel(this);
			return;
		}
	}

	// Run after layout groups and camera framing, including synchronous safe-area refits.
	private static bool leftButtonsLayoutRegistered;
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void RegisterLeftButtonsLayout()
	{
		if (leftButtonsLayoutRegistered) return;
		// The registry subscribes its layout pass when first accessed.
		_ = UnityEngine.UI.CanvasUpdateRegistry.instance;
		Canvas.willRenderCanvases += FitLeftButtonsAboveBottomRows;
		leftButtonsLayoutRegistered = true;
	}

	private static void FitLeftButtonsAboveBottomRows()
	{
		var board = Instance;
		var hud = InGameUI.Instance;
		if (board == null || hud == null || hud.gameObject != board.theInGameUI || !hud.isActiveAndEnabled
			|| hud.buttonContainer == null) return;
		var dock = hud.buttonContainer;
		if (!(dock.parent is RectTransform parent) || !dock.gameObject.activeInHierarchy || dock.childCount == 0) return;
		var camera = Camera.main;
		var canvas = hud.GetComponentInParent<Canvas>()?.rootCanvas;
		if (camera == null || canvas == null) return;

		var layout = board.SceneLayout;
		int rows = layout?.Rows ?? board.roadNum;
		int row = Mathf.Min(4, rows - 1);
		if (row < 1) return;
		float cellX, top;
		if (layout == null)
		{
			var pointer = board.GetComponent<Mouse>();
			if (pointer == null) return;
			cellX = pointer.GetBoxXFromColumn(0);
			float rowHeight = GameLevel.Scene.BoardSceneLayout.StandardRowHeight(rows);
			float grassTop = GameLevel.Scene.BoardSceneLayout.StandardGrassTop;
			top = Mathf.Max(grassTop - rowHeight * row,
				(pointer.GetBoxYFromRow(row) + pointer.GetBoxYFromRow(row - 1)) * 0.5f);
		}
		else
		{
			var cell = layout.VisualCellCenter(0, row);
			cellX = cell.x;
			top = Mathf.Max((cell.y + layout.VisualCellCenter(0, row - 1).y) * 0.5f,
				(layout.CellToWorld(0, row).y + layout.CellToWorld(0, row - 1).y) * 0.5f);
			if (layout.IsRoof) top += layout.ColumnWidth * 0.5f * 0.22f;
		}
		var screenTop = camera.WorldToScreenPoint(new Vector3(cellX, top, 0f));
		var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenTop, uiCamera, out var lawnTop))
			return;

		float lowestEdge = parent.InverseTransformPoint(dock.TransformPoint(dock.rect.min)).y;
		for (int i = 0; i < dock.childCount; i++)
		{
			var child = dock.GetChild(i);
			if (!child.gameObject.activeInHierarchy || !child.TryGetComponent<UnityEngine.UI.Graphic>(out var hit)
				|| !hit.enabled || !hit.raycastTarget) continue;
			var rect = hit.rectTransform;
			float bottom = rect.rect.yMin + Mathf.Min(0f, hit.raycastPadding.y);
			float edge = parent.InverseTransformPoint(rect.TransformPoint(new Vector2(rect.rect.center.x, bottom))).y;
			lowestEdge = Mathf.Min(lowestEdge, edge);
		}
		float offset = lawnTop.y + 2f - lowestEdge;
		if (offset > 0f) dock.anchoredPosition += Vector2.up * offset;
	}

	internal void SuppressOpeningTutorial()
	{
		if (!UIMgr.LevelTutorialsDisabled || InGameText.Instance == null) return;
		// The authored intro posts its tutorial after showing the battle HUD.
		openingTutorialToast = InGameText.Instance;
		if (openingTutorialToast.TryGetComponent<TextMeshProUGUI>(out var text) && text.enabled)
			previousToastText = text.text;
	}

	internal void ToggleBulletDamage()
	{
		if (this == Instance && GameAPP.config?.showBulletDamage == true
			&& GameAPP.theGameStatus == 0 && !TouchSkillRouter.ModalOpen)
			showBulletDamage = !showBulletDamage;
	}

	internal void ShowBulletHitDamage(Vector2 position, long damage)
	{
		if (showBulletDamage && this == Instance && damage > 0)
			NumberPopManager.Instance.SetPopUp(this, position, damage.ToString(), Color.white);
	}

	private void EveUpdate()
	{
		eveCountDown -= Time.deltaTime;
		eveCurrentTime += Time.deltaTime;
		if (eveCountDown < 0f)
		{
			SetRandomZombies();
			if (eveCurrentTime < 120f)
			{
				eveCountDown = 8f;
			}
			else if (eveCurrentTime < 240f)
			{
				eveCountDown = 7f;
			}
			else if (eveCurrentTime < 360f)
			{
				eveCountDown = 6f;
			}
			else if (eveCurrentTime < 480f)
			{
				eveCountDown = 5f;
			}
			else if (eveCurrentTime < 600f)
			{
				eveCountDown = 4f;
			}
			else if (eveCurrentTime < 720f)
			{
				eveCountDown = 3f;
			}
			else
			{
				eveCountDown = 2f;
			}
		}
	}

	private void SetRandomZombies()
	{
		for (int i = 0; i < 5; i++)
		{
			if (!disAllowSetZombie[i])
			{
				createZombie.SetZombie(0, i, 105);
			}
		}
	}

	public GameObject SetEvePlants(int i, int j, bool fromWheat = false)
	{
		while (true)
		{
			int num = Random.Range(998, 1076);
			switch (num)
			{
			case 1:
			case 1002:
			case 1009:
			case 1022:
			case 1030:
			case 1031:
			case 1033:
			case 1036:
			case 1040:
			case 1041:
			case 1043:
			case 1044:
			case 1045:
			case 1048:
			case 1054:
			case 1057:
			case 1058:
			case 1059:
				continue;
			}
			if (i == 0)
			{
				while (true)
				{
					num = Random.Range(998, 1076);
					switch (num)
					{
					case 1:
					case 18:
					case 1002:
					case 1003:
					case 1006:
					case 1009:
					case 1010:
					case 1011:
					case 1012:
					case 1013:
					case 1014:
					case 1015:
					case 1016:
					case 1021:
					case 1022:
					case 1027:
					case 1028:
					case 1029:
					case 1030:
					case 1031:
					case 1033:
					case 1036:
					case 1039:
					case 1040:
					case 1041:
					case 1043:
					case 1044:
					case 1045:
					case 1048:
					case 1052:
					case 1053:
					case 1054:
					case 1055:
					case 1057:
					case 1058:
					case 1059:
					case 1060:
					case 1073:
						continue;
					}
					break;
				}
			}
			if (num == 999)
			{
				num = 253;
			}
			if (num == 998)
			{
				num = 900;
			}
			if (!CreatePlant.Instance.IsWaterPlant(num) && (!fromWheat || !createPlant.IsPuff(num)))
			{
				if (createPlant.IsPuff(num))
				{
					createPlant.SetPlant(i, j, num);
					createPlant.SetPlant(i, j, num);
				}
				GameObject gameObject = createPlant.SetPlant(i, j, num, null, default(Vector2), isFreeSet: true);
				if (gameObject != null && gameObject.TryGetComponent<PotatoMine>(out var component))
				{
					component.attributeCountdown = 0f;
				}
				return gameObject;
			}
		}
	}

	private void LevelUpdate()
	{
		zombieHealthUpdater += Time.deltaTime;
		if (zombieHealthUpdater > 1f)
		{
			zombieHealthUpdater = 0f;
			UpdateZombieHealth();
		}
		if (boardTag.isSeedRain)
		{
			SeedRainUpdate();
		}
		if (!isNight && !boardTag.isNight && !isTowerDefense
			&& !boardTag.isIndestructible && !boardTag.isConvey && !boardTag.isSeedRain
			&& !boardTag.disableNormalSun && !boardTag.is2048 && !boardTag.isSingle && fallSun)
		{
			SunUpdate();
		}
		MeteoriteUpdate();
		if (boardTag.isHappyRandom || boardTag.ultimateEndless)
		{
			LevelUpUpdate();
		}
		if (boardTag.isSingle)
		{
			SinglePresentUpdate();
		}
		if (boardTag.isRandomMix2)
		{
			UpdateRandomMix2Timer();
		}
		if (iceDoomFreezeTime == 0f)
		{
			if (!boardTag.disableSummonZombie)
			{
				NewZombieUpdate();
			}
			return;
		}
		iceDoomFreezeTime -= Time.deltaTime;
		if (iceDoomFreezeTime <= 0f)
		{
			iceDoomFreezeTime = 0f;
		}
	}

	private void IceRoadUpdate()
	{
		for (int i = 0; i < iceRoadFadeTime.Length; i++)
		{
			if (iceRoadFadeTime[i] > 0f)
			{
				iceRoadFadeTime[i] -= Time.deltaTime;
				continue;
			}
			iceRoadFadeTime[i] = 0f;
			iceRoadX[i] = ClearedIceRoadX;
		}
	}

	private void UpdateZombieHealth()
	{
		float remaining = 0f;
		if (GameAPP.theBoardType != (int)LevelType.Survival && boardEntity != null)
		{
			if (boardEntity.waveZombies.TryGetValue(theWave, out var currentWave))
			{
				foreach (var zombie in currentWave) remaining += RemainingWaveHealth(zombie);
			}
		}
		else
		{
			foreach (var unit in zombieArray)
				if (unit != null && unit.TryGetComponent<Zombie>(out var zombie))
					remaining += RemainingWaveHealth(zombie);
		}
		zombieCurrentWaveHealth = remaining;
		zombieCurrentHealth = remaining;
	}

	private static float RemainingWaveHealth(Zombie zombie) =>
		zombie != null && zombie.Alive && !zombie.isMindControlled
			? zombie.CurrentFirstHealth + zombie.theSecondArmorHealth * 0.2f : 0f;

	private void SunUpdate()
	{
		theFallingSunCountDown -= (Solar.Instance != null ? 10f : 1f) * Time.deltaTime;
		if (!(theFallingSunCountDown < 0f))
		{
			return;
		}
		int theColumn = Random.Range(3, 9);
		int drops = 1;
		if (GameAPP.theBoardType == (int)LevelType.Challenge)
		{
			switch (GameAPP.theBoardLevel)
			{
			case 48: drops = 8; break;
			case 68: case 69: drops = 3; break;
			case 15: case 17: case 39: case 56: case 112: case 119: case 120: case 136: case 169:
				drops = 4;
				break;
			}
		}
		for (int i = 0; i < drops; i++) CreateCoin.Instance.SetCoin(theColumn, -1, 0, 1);
		theFallingSunCountDown = 7.5f;
	}

	private void NewZombieUpdate()
	{
		if (eventWaveCountdownPaused || boardTag.disableSummonZombie) return;
		if (theWave >= theMaxWave)
		{
			if (GameAPP.theBoardType == (int)LevelType.Survival && theCurrentNumOfZombieUncontroled > 0)
				SurvivalPunish();
			return;
		}
		if ((boardTag.isLookStar || boardTag.isBejeweled) && theMaxWave > 12 && theWave == theMaxWave - 1)
			theWave = theMaxWave - 12;
		survivalPunishTime = 180f;
		newZombieWaveCountDown -= Time.deltaTime;
		holdOnTime += Time.deltaTime;
		bool superRandom = boardTag.isSuperRandom || IsMaLiangBoard;
		if (theWave > 0 && zombieCurrentWaveHealth <= zombieSpawnHealth && holdOnTime > (config?.holdTimer ?? 4.2f))
		{
			if (superRandom && nextMaLiangWaveReady != theWave)
			{
				nextMaLiangWaveReady = theWave;
				if (boardTag.isHammerZombie && theWave % 5 == 0) SupplyGrave();
			}
			else if (!superRandom)
			{
				newZombieWaveCountDown = Mathf.Min(newZombieWaveCountDown, config?.holdTimer2 ?? 1.8f);
				holdOnTime = 0f;
				if (boardTag.isHammerZombie && theWave % 5 == 0) SupplyGrave();
			}
		}
		if (superRandom && (AutoMaLiangWave || theWave > theMaxWave * 0.5f) && CanStartMaLiangWave)
			newZombieWaveCountDown = -1f;
		if (!(newZombieWaveCountDown < 0f))
		{
			return;
		}
		if (theWave == 0)
		{
			InGameUIMgr.Instance?.LevProgress?.SetActive(true);
			InGameUIMgr.Instance?.LevelName2?.SetActive(false);
			InGameUIMgr.Instance?.LevelName3?.SetActive(true);
		}
		if ((theWave + 1) % 10 == 0)
		{
			if (!isHugeWave)
			{
				isHugeWave = true;
				if (SceneLayout?.HasSnow == true && SnowMap.Instance != null) SnowMap.BigSnow();
				GameAPP.PlaySound(32);
				GameObject gameObject = Resources.Load<GameObject>("board/rsp/HugeWavePrefab");
				if (gameObject == null)
				{
					Debug.LogError("hugeWavePrefab预制体加载错误");
				}
				GameObject obj = Object.Instantiate(gameObject);
				obj.name = gameObject.name;
				obj.transform.SetParent(base.transform);
			}
			hugeWaveCountDown += Time.deltaTime;
			if (hugeWaveCountDown > (config?.holdTimer3 ?? 5f))
			{
				hugeWaveCountDown = 0f;
			}
		}
		if (hugeWaveCountDown != 0f)
		{
			return;
		}
		theWave++;
		if (theWave % 10 == 0) goldFlagSerial++;
		if (superRandom) holdOnTime = 0f;
		nextMaLiangWaveReady = -1;
		EventManager.TriggerEvent(GameEvent.BoardWaveAdd);
		isHugeWave = false;
		if (theWave == 1)
		{
			GameAPP.PlaySound(34);
		}
		if (theWave == theMaxWave)
		{
			GameAPP.PlaySound(33);
			GameObject gameObject2 = Resources.Load<GameObject>("board/rsp/FinalWavePrefab");
			if (gameObject2 == null)
			{
				Debug.LogError("finalWavePrefab预制体加载错误");
			}
			GameObject obj2 = Object.Instantiate(gameObject2);
			obj2.name = gameObject2.name;
			obj2.transform.SetParent(base.transform);
		}
		if (theWave % 10 == 0)
		{
			GameAPP.PlaySound(35);
		}
		zombieTotalHealth = 0f;
		bool usesTowerData = GameAPP.theBoardType == 9
			|| (GameAPP.theBoardType == 3 && (GameAPP.theBoardLevel == 31 || GameAPP.theBoardLevel == 32));
		var tower = TowerManager.Instance;
		bool useTowerManager = (usesTowerData || boardTag.isTowerDefence) && tower != null && tower.board == this;
		bool customSpawn = false;
		bool awaitingGrave = false;
		if (boardTag.isHammerZombie)
			awaitingGrave = !HammerSummonZombie();
		else if (useTowerManager)
			tower.SummonZombies(theWave);
		else if (GameLevel.LevelManager.TryGetLevelData(out var ldWave) && ldWave != null && ldWave.CustomSpawn(this))
			customSpawn = true;
		else if (usesTowerData || isTowerDefense)
		{
			int count = 0;
			for (int i = 0; i < InitZombieList.zombieList.GetLength(0); i++)
			{
				if (InitZombieList.zombieList[i, theWave] != -1) count++;
			}
			int[] rows = PickUniqueRandomNumbers(0, roadNum - 1, count);
			int nextRow = 0;
			for (int j = 0; j < InitZombieList.zombieList.GetLength(0); j++)
			{
				if (InitZombieList.zombieList[j, theWave] == -1) continue;
				int num2 = InitZombieList.zombieList[j, theWave];
				int row = rows[nextRow++];
				if (usesTowerData)
				{
					row = Mathf.Clamp(TowerData.GetRow(GameAPP.theBoardLevel, theWave, (ZombieType)num2), 0, Mathf.Max(0, Mathf.Min(roadNum, roadType.Length) - 1));
					num2 = (int)TowerData.GetZombieTypeInRow(GameAPP.theBoardLevel, row, (ZombieType)num2);
					if (roadType[row] == 1 && !CreateZombie.CanSpawnOnWater(num2))
					{
						int safeLand = -1;
						int limit = Mathf.Min(roadNum, roadType.Length);
						for (int r = 0; r < limit; r++)
							if (roadType[r] != 1) { safeLand = r; break; }
						if (safeLand >= 0) row = safeLand;
					}
				}
				else
				{
					row = Mathf.Clamp(TowerMgr.GetZombieRow(GameAPP.theBoardLevel, theWave), 0, Mathf.Max(0, Mathf.Min(roadNum, roadType.Length) - 1));
				}
				SpawnAndCountWaveZombie(num2, row);
			}
		}
		else
		{
			boardSpawner.SummonZombies(theWave);
		}
		if (!customSpawn && EvolutionModeDirector.ExtendedWavesEnabled) SpawnExtendedWaveZombies();
		if (!useTowerManager && boardEntity != null && boardEntity.waveZombies.TryGetValue(theWave, out var spawned))
		{
			zombieTotalHealth = 0f;
			foreach (var zombie in spawned) zombieTotalHealth += RemainingWaveHealth(zombie);
		}
		zombieSpawnHealth = 0f;
		if (!useTowerManager && !boardTag.bungiBattle && zombieTotalHealth > 0f)
		{
			if (boardTag.isEndless || isEndless) zombieSpawnHealth = zombieTotalHealth * 0.35f;
			else if ((theWave + 1) % 10 != 0) zombieSpawnHealth = zombieTotalHealth * Random.Range(0.4f, 0.65f);
		}
		UpdateZombieHealth();
		EventManager.TriggerEvent(GameEvent.SpawnOver);
		if (TravelRogueManager.IsLevel) TravelRogueManager.Instance?.OnWaveStarted();
		newZombieWaveCountDown = awaitingGrave ? 3f : nextZombieWaveCountDown;
	}

	private void SpawnExtendedWaveZombies()
	{
		foreach (int id in InitZombieList.GetExtendedWaveCandidates(theWave, theMaxWave))
		{
			if (!Port41ContentBootstrap.TryGetZombieEntry(id, out _) || GameAPP.zombiePrefab[id] == null)
				continue;

			bool extendedWater = (id == 14 || id == 17 || id == 19 || id == 200 || id == 51
				|| TypeMgr.WaterZombie((ZombieType)id)) && !TypeConfiguration.ToLand.ContainsKey(id);
			int row = FindExtendedWaveRow(id, extendedWater);
			if (row >= 0)
				SpawnAndCountWaveZombie(id, row, ignoreTerrain: id == 51);
		}
	}

	private int FindExtendedWaveRow(int id, bool needsWater)
	{
		int rowCount = Mathf.Min(roadNum, roadType.Length);
		bool canEnterWater = CreateZombie.CanSpawnOnWater(id) || (id == 51 && EvolutionModeDirector.ExtendedWavesEnabled);
		if (GameAPP.theBoardType == 9
			|| (GameAPP.theBoardType == 3 && (GameAPP.theBoardLevel == 31 || GameAPP.theBoardLevel == 32)))
		{
			int row = TowerData.GetRow(GameAPP.theBoardLevel, theWave, (ZombieType)id);
			int converted = (int)TowerData.GetZombieTypeInRow(GameAPP.theBoardLevel, row, (ZombieType)id);
			return row >= 0 && row < rowCount && IsExtendedWaveRowAllowed(row, needsWater, CreateZombie.CanSpawnOnWater(converted)) ? row : -1;
		}
		if (isTowerDefense)
		{
			int row = TowerMgr.GetZombieRow(GameAPP.theBoardLevel, theWave);
			return row >= 0 && row < rowCount && IsExtendedWaveRowAllowed(row, needsWater, canEnterWater) ? row : -1;
		}

		int selectedRow = -1;
		int eligibleCount = 0;
		for (int row = 0; row < rowCount; row++)
		{
			if (IsExtendedWaveRowAllowed(row, needsWater, canEnterWater) && Random.Range(0, ++eligibleCount) == 0)
				selectedRow = row;
		}
		return selectedRow;
	}

	private bool IsExtendedWaveRowAllowed(int row, bool needsWater, bool canEnterWater)
	{
		return roadType[row] == 1 ? canEnterWater : !needsWater;
	}

	internal void SpawnAndCountWaveZombie(int id, int row, bool ignoreTerrain = false)
	{
		GameObject unit = SpawnWaveZombieCore(id, row, ignoreTerrain);
		if (unit == null) return;
		Zombie component = unit.GetComponent<Zombie>();
		if (isTowerDefense || boardTag.isTowerDefence)
		{
			int round = GameAPP.theBoardType == (int)LevelType.Survival ? Mathf.Max(1, theCurrentSurvivalRound) : 1;
			Lawnf.SetZombieHealth(component, Mathf.Min(3f, round + theWave / 20f));
		}
		boardEntity ??= new BoardEntity();
		boardEntity.AddWaveZombie(theWave, component);
		zombieTotalHealth += RemainingWaveHealth(component);
		if (theWave > 0 && theWave % 10 == 0) OnNaturalGoldLeader(component);
	}

	internal GameObject SpawnWaveZombie(int id, int row) => SpawnWaveZombieCore(id, row, ignoreTerrain: false);

	private GameObject SpawnWaveZombieCore(int id, int row, bool ignoreTerrain)
	{
		if (id == 45)
		{
			foreach (var item in plantArray)
			{
				if (item == null || !item.activeSelf || !item.TryGetComponent<Plant>(out var target)
					|| target.thePlantRow != row || target.thePlantHealth <= 0)
					continue;

				var unit = createZombie.SetZombie(0, row, id);
				if (unit != null)
				{
					// The drop checks proximity from the body. Keep its separate Shadow at lawn height.
					var shadow = unit.GetComponent<Zombie>().shadow.transform;
					var landing = target.transform.position;
					var groundPosition = shadow.position + Vector3.right * (landing.x - unit.transform.position.x);
					unit.transform.position = new Vector3(landing.x, landing.y, unit.transform.position.z);
					shadow.position = groundPosition;
				}
				return unit;
			}
		}
		return ignoreTerrain
			? createZombie.SetZombie(0, row, id, 0f, false, true)
			: createZombie.SetZombie(0, row, id);
	}

	private int GetRandomLandRow() => boardSpawner.GetRandomLandRow();

	private int[] PickUniqueRandomNumbers(int min, int max, int count)
	{
		List<int> list = new List<int>();
		List<int> list2 = new List<int>();
		for (int i = 0; i < count; i++)
		{
			if (i % (max + 1) == 0 && i != 0)
			{
				list2.Clear();
			}
			int item;
			do
			{
				item = Random.Range(min, max + 1);
			}
			while (list2.Contains(item));
			list2.Add(item);
			list.Add(item);
		}
		return list.ToArray();
	}

	public bool IsPlantingBlocked(int column, int row) => IsPlantingBlocked(column, row, -1);

	public bool IsPlantingBlocked(int column, int row, int seedType)
	{
		foreach (var entry in griditemArray)
			if (entry != null && entry.TryGetComponent<GridItem>(out var item)
				&& item.theItemColumn == column && item.theItemRow == row && !item.CanPlant(seedType))
			{
				if (item is Crater && seedType is (int)MixData.PlantType.DoomCaltrop or (int)MixData.PlantType.LongDoomCaltrop)
					continue;
				return true;
			}
		return false;
	}

	public bool HasClimbingLadder(Plant plant)
	{
		if (plant == null || (!plant.isPumpkin && !TypeMgr.IsNut(plant.thePlantType)))
			return false;
		foreach (var entry in griditemArray)
			if (entry != null && entry.TryGetComponent<GridLadder>(out var ladder)
				&& ladder.theItemColumn == plant.thePlantColumn && ladder.theItemRow == plant.thePlantRow)
				return true;
		return false;
	}

	public void ApplyGridHeat(int row, int heat = 500, bool recoverCrater = true)
	{
		if (row < 0 || row >= roadNum || row >= iceRoadX.Length || heat < 0)
			return;
		iceRoadX[row] = ClearedIceRoadX;
		iceRoadFadeTime[row] = 0f;
		foreach (var entry in griditemArray)
		{
			if (entry == null || !entry.TryGetComponent<GridItem>(out var item) || item.theItemRow != row)
				continue;
			if (item is FreezedPlant ice)
				ice.ApplyHeat(heat);
			else if (!recoverCrater && item.theItemType == GridItemType.Ladder)
				item.Die();
			else if (recoverCrater && item is Crater crater)
				crater.RecoverFromAsh(heat >= 2000 ? 180f : 45f);
		}
	}

	public void SetDoom(int theColumn, int theRow, bool setPit, Vector2 position)
		=> SetDoom(theColumn, theRow, setPit, position, 1f);

	internal void SetDoom(int theColumn, int theRow, bool setPit, Vector2 position, float damageMultiplier)
	{
		boardAction.SetDoom(theColumn, theRow, setPit, position: position, damage: Mathf.RoundToInt(1800f * damageMultiplier));
	}

	public void CreateExplode(Vector2 v, int theRow)
	{
		GameObject gameObject = GameAPP.particlePrefab[2];
		GameObject obj = Object.Instantiate(gameObject, v, Quaternion.identity, base.transform);
		obj.name = gameObject.name;
		obj.GetComponent<BombCherry>().bombRow = theRow;
		ScreenShake.TriggerShake();
		GameAPP.PlaySound(40);
	}

	public void CreateFreeze(Vector2 pos) => CreateFreeze(pos, 1f);

	internal void CreateFreeze(Vector2 pos, float damageMultiplier)
	{
		boardAction.CreateFreeze(pos, damage: Mathf.RoundToInt(20f * damageMultiplier));
	}

	public void CreateFireLine(int row) => CreateFireLine(row, 1f);

	internal void CreateFireLine(int row, float damageMultiplier)
	{
		boardAction.CreateFireLine(row, Mathf.RoundToInt(1800f * damageMultiplier));
	}

	public bool YellowFirePea(Bullet bullet, Plant torch, bool fromThreeTorch = false)
	{
		if (bullet.fireLevel < 1)
		{
			GameAPP.PlaySound(61);
			bullet.fireLevel = 1;
			bullet.isHot = true;
			if (fromThreeTorch)
			{
				bullet.theBulletDamage = 30;
				bullet.isFromThreeTorch = true;
			}
			else
			{
				bullet.theBulletDamage = 40;
			}
			bullet.torchWood = torch.gameObject;
			KillSprite(bullet.gameObject);
			if (bullet.fireParticle != null)
			{
				Object.Destroy(bullet.fireParticle);
			}
			bullet.fireParticle = Object.Instantiate(GameAPP.bulletPrefab[25], bullet.transform.position, Quaternion.identity);
			bullet.fireParticle.transform.SetParent(bullet.transform);
			if (fromThreeTorch)
			{
				Vector2 vector = bullet.fireParticle.transform.localScale;
				bullet.fireParticle.transform.localScale = new Vector3(vector.x * 0.75f, vector.y * 0.75f);
			}
			CreateBullet.Instance.SetLayer(bullet.theBulletRow, bullet.fireParticle);
			return true;
		}
		return false;
	}

	public void OrangeFirePea(Bullet bullet, Plant torch)
	{
		if (bullet.fireLevel < 2)
		{
			GameAPP.PlaySound(61);
			bullet.fireLevel = 2;
			bullet.isHot = true;
			if (bullet.isFromThreeTorch)
			{
				bullet.theBulletDamage = 45;
			}
			else
			{
				bullet.theBulletDamage = 60;
			}
			bullet.torchWood = torch.gameObject;
			KillSprite(bullet.gameObject);
			if (bullet.fireParticle != null)
			{
				Object.Destroy(bullet.fireParticle);
			}
			bullet.fireParticle = Object.Instantiate(GameAPP.bulletPrefab[26], bullet.transform.position, Quaternion.identity);
			bullet.fireParticle.transform.SetParent(bullet.transform);
			if (bullet.isFromThreeTorch)
			{
				Vector2 vector = bullet.fireParticle.transform.localScale;
				bullet.fireParticle.transform.localScale = new Vector3(vector.x * 0.75f, vector.y * 0.75f);
			}
			CreateBullet.Instance.SetLayer(bullet.theBulletRow, bullet.fireParticle);
		}
	}

	public bool RedFirePea(Bullet bullet, Plant torch)
	{
		if (bullet.fireLevel < 3)
		{
			GameAPP.PlaySound(61);
			bullet.fireLevel = 3;
			bullet.isHot = true;
			if (bullet.isFromThreeTorch)
			{
				bullet.theBulletDamage = 60;
			}
			else
			{
				bullet.theBulletDamage = 80;
			}
			bullet.torchWood = torch.gameObject;
			KillSprite(bullet.gameObject);
			if (bullet.fireParticle != null)
			{
				Object.Destroy(bullet.fireParticle);
			}
			bullet.fireParticle = Object.Instantiate(GameAPP.bulletPrefab[27], bullet.transform.position, Quaternion.identity);
			bullet.fireParticle.transform.SetParent(bullet.transform);
			if (bullet.isFromThreeTorch)
			{
				Vector2 vector = bullet.fireParticle.transform.localScale;
				bullet.fireParticle.transform.localScale = new Vector3(vector.x * 0.75f, vector.y * 0.75f);
			}
			CreateBullet.Instance.SetLayer(bullet.theBulletRow, bullet.fireParticle);
			return true;
		}
		return false;
	}

	public void FirePuffPea(Bullet bullet, Plant torch)
	{
		if (bullet.fireLevel < 1)
		{
			GameAPP.PlaySound(61);
			bullet.fireLevel = 1;
			bullet.isHot = true;
			bullet.theBulletDamage = 40;
			bullet.torchWood = torch.gameObject;
			KillSprite(bullet.gameObject);
			if (bullet.fireParticle != null)
			{
				Object.Destroy(bullet.fireParticle);
			}
			bullet.fireParticle = Object.Instantiate(GameAPP.bulletPrefab[19], bullet.transform.position, Quaternion.identity);
			bullet.fireParticle.transform.SetParent(bullet.transform);
			CreateBullet.Instance.SetLayer(bullet.theBulletRow, bullet.fireParticle);
		}
	}

	public bool FireCherry(Bullet bullet, Plant torch)
	{
		if (bullet.fireLevel < 1)
		{
			GameAPP.PlaySound(61);
			bullet.fireLevel = 1;
			bullet.isHot = true;
			bullet.theBulletDamage = 120;
			bullet.torchWood = torch.gameObject;
			KillSprite(bullet.gameObject);
			if (bullet.fireParticle != null)
			{
				Object.Destroy(bullet.fireParticle);
			}
			bullet.fireParticle = Object.Instantiate(GameAPP.bulletPrefab[31], bullet.transform.position, Quaternion.identity);
			bullet.fireParticle.transform.SetParent(bullet.transform);
			CreateBullet.Instance.SetLayer(bullet.theBulletRow, bullet.fireParticle);
			return true;
		}
		return false;
	}

	private void KillSprite(GameObject obj)
	{
		if (obj.name == "Shadow")
		{
			return;
		}
		if (obj.TryGetComponent<SpriteRenderer>(out var component))
		{
			component.enabled = false;
		}
		if (obj.transform.childCount <= 0)
		{
			return;
		}
		foreach (Transform item in obj.transform)
		{
			KillSprite(item.gameObject);
		}
	}

	public void EnterNextRound()
	{
		if (TravelRogueManager.IsLevel && TravelRogueManager.Instance != null)
		{
			TravelRogueManager.Instance.CompleteRound();
			return;
		}
		GameAPP.PlaySound(32);
		GameAPP.music.Stop();
		GameAPP.musicDrum.Stop();
		InGameText.Instance.EnableText("更多的僵尸要来了！", 3f);
		foreach (GameObject item in zombieArray.ToArray())
		{
			if (item != null)
			{
				item.GetComponent<Zombie>().Die(2);
			}
		}
		if ((isTravel || boardTag.isTravel) && TravelMgr.Instance?.data != null)
		{
			float roundPts = 1000f;
			if (TravelMgr.Instance.data.Invest)
			{
				int r = Mathf.Max(15, theCurrentSurvivalRound);
				roundPts += (r + 19) * 100f;
				if (TravelMgr.Instance.data.invest_challenge) roundPts *= 0.7f;
			}
			GetPoint(roundPts, false, false, null, true);
		}
		if ((isTravel || boardTag.isTravel) && TryOpenTravelRoundRewards()) return;
		if (!isTravel)
		{
			Invoke("StartNextRound", 3f);
		}
		else
		{
			Invoke("Travel", 3f);
		}
	}

	private bool TryOpenTravelRoundRewards()
	{
		var data = TravelMgr.Instance?.data;
		if (data == null) return false;

		bool fast = data.travelProcess == TravelProcess.Fast;
		int round = theCurrentSurvivalRound;
		if (data.Invest || (!fast && round >= 5 && round % 3 == 2))
		{
			if (UIResourcesLoader.Push<TravelStore>(UIType.TravelStore, out var shop) == null) return false;
			GameAPP.theGameStatus = (int)GameAPP.GameStatus.OpenOptions;
			Time.timeScale = 0f;
			shop.AdvanceRound = TravelNextRound;
			return true;
		}

		if (!TravelBuffMenu.ShowRoundRewards(this)) return false;
		if (!fast || Lawnf.TravelHell())
		{
			var canvas = GameAPP.canvas != null ? GameAPP.canvas : GameAPP.canvasUp;
			// ShowRoundRewards pushes a new root menu as the canvas's last child.
			if (canvas != null && canvas.transform.childCount > 0
				&& canvas.transform.GetChild(canvas.transform.childCount - 1).TryGetComponent<TravelBuffMenu>(out var draft))
				draft.AdvanceRoundOnCompletion(TravelNextRound);
		}
		return true;
	}

	private void Travel()
	{
		if (this != Instance || !isActiveAndEnabled) return;
		if (TravelLevelData.IsActive)
		{
			AdvanceCustomTravelRound();
			return;
		}
		if (theCurrentSurvivalRound == 3 || theCurrentSurvivalRound == 6)
		{
			theCurrentSurvivalRound++;
			ShowChoice(theCurrentSurvivalRound);
		}
		else
		{
			StartNextRound();
		}
	}

	private void ShowChoice(int round)
	{
		Object.Instantiate(Resources.Load<GameObject>("ui/ingamemenu/travel/TravelMenu"), GameAPP.canvasUp.transform);
		if (round == 7)
		{
			TravelMenuMgr.Instance.ChangeText(1);
		}
		Time.timeScale = 0f;
		GameAPP.theGameStatus = 2;
	}

	public void ChoiceOver()
	{
		Invoke("DarkQuit", 4f);
	}

	public void DarkQuit()
	{
		if (this != Instance || !isActiveAndEnabled) return;
		Object.Instantiate(Resources.Load<GameObject>("ui/DarkQuit"));
		Invoke("DelayNextRound", 1f);
		SaveMgr.SaveBoard(GameAPP.theBoardLevel);
	}

	public void DelayNextRound()
	{
		if (this != Instance || !isActiveAndEnabled) return;
		Object.Instantiate(Resources.Load<GameObject>("ui/DarkEnter"));
		GameAPP.ClearItemInCanvas();
		UIMgr.EnterTravelGame(GameAPP.theBoardType, GameAPP.theBoardLevel, theCurrentSurvivalRound);
		Object.Destroy(base.gameObject);
	}

	private void StartNextRound()
	{
		if (this != Instance || !isActiveAndEnabled) return;
		droppedAwardOrOver = false;
		GameAPP.theGameStatus = 2;
		theWave = 0;
		newZombieWaveCountDown = 6f;
		theCurrentSurvivalRound++;
		TryGetComponent<EndlessShooting>(out var endlessShooting);
		if (endlessShooting == null && ((GameAPP.theBoardType == 3 && GameAPP.theBoardLevel == 22) || (GameAPP.theBoardType == 1 && GameAPP.theBoardLevel == 149)))
			endlessShooting = gameObject.AddComponent<EndlessShooting>();
		if (endlessShooting != null) endlessShooting.GetCards();
		if (PoolEndlessStrategy.IsActive) PoolEndlessStrategy.PrepareNextRound(this);
		GameAPP.ChangeMusic(1);
		InitZombieList.InitZombie(GameAPP.theBoardType, GameAPP.theBoardLevel, theCurrentSurvivalRound);
		if (GameAPP.config?.realEndless == true && (isEndless || boardTag.isEndless)
			&& GameAPP.theBoardType == (int)LevelType.Survival && GameAPP.theBoardLevel != (int)SurvivalLevel.UltimateEndless)
		{
			theMaxWave = InitZombieList.theMaxWave;
			holdOnTime = 0f;
			newZombieWaveCountDown = 3f;
			GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
			Time.timeScale = GameAPP.gameSpeed;
			if (PoolEndlessStrategy.IsActive) PoolEndlessStrategy.SaveCheckpoint(this);
			else if (UsesLegacyPoolEndlessCheckpoint) SaveTheEndless();
			else SaveMgr.SaveBoard(GameAPP.theBoardLevel);
			var bank = InGameUI.Instance?.ShowCardBank;
			if (bank != null && !bank.activeSelf)
			{
				bank.SetActive(true);
				InGameText.Instance?.EnableText("左下角背包已开启，7.5秒后关闭", 3f);
				StartCoroutine(CloseRoundCardBank(bank));
			}
			return;
		}
		foreach (Transform item in GameAPP.canvasUp.transform)
		{
			if (item.name != "Tutor")
			{
				Object.Destroy(item.gameObject);
			}
		}
		foreach (Transform item2 in GameAPP.canvas.transform)
		{
			Object.Destroy(item2.gameObject);
		}
		foreach (GameObject item3 in zombieArray.ToArray())
		{
			if (item3 != null)
			{
				Zombie component = item3.GetComponent<Zombie>();
				if (component.isMindControlled)
				{
					component.Die(2);
				}
			}
		}
		Time.timeScale = GameAPP.gameSpeed;
		Mouse.Instance.ClearItemOnMouse(clearItem: true);
		Object.Destroy(Mouse.Instance.plantShadow);
		InitBoard.Instance.InitSelectUI();
		theMaxWave = InitZombieList.theMaxWave;
		InitBoard.Instance.StartInit();
		InGameUIMgr.Instance.SetIntroLevelName($"第{theCurrentSurvivalRound - 1}已完成");
		if (endlessShooting != null && SaveInfo.Instance != null)
		{
			var esData = new SurvivalData
			{
				cardOnBank = new List<MixData.PlantType>(endlessShooting.cardOnBank),
				boardData = new SaveBoardData
				{
					theCurrentSurvivalRound = theCurrentSurvivalRound,
					theBoardSun = theSun,
					theWave = theWave,
					theBoardMoney = theMoney,
					theBoardPoints = thePoints
				}
			};
			SaveInfo.Instance.SaveSurvivalData(esData, GameAPP.theBoardLevel);
		}
		if (PoolEndlessStrategy.IsActive)
		{
			PoolEndlessStrategy.SaveCheckpoint(this);
		}
		else if (UsesLegacyPoolEndlessCheckpoint)
		{
			SaveTheEndless();
		}
		else
		{
			SaveMgr.SaveBoard(GameAPP.theBoardLevel);
		}
	}

	private System.Collections.IEnumerator CloseRoundCardBank(GameObject bank)
	{
		yield return new WaitForSeconds(7.5f);
		if (bank != null && this == Instance) bank.SetActive(false);
	}

	private bool customTravelTransitionInProgress;

	internal bool SaveCustomTravelCheckpoint(bool preservePrevious = true)
	{
		var saves = SaveInfo.Instance;
		if (saves == null || !TravelLevelData.IsActive || this != Instance) return false;
		var checkpoint = CaptureCustomTravelCheckpoint(theCurrentSurvivalRound);
		return saves.TrySaveCustomTravelCheckpoint(checkpoint, preservePrevious);
	}

	private SurvivalData CaptureCustomTravelCheckpoint(int round)
	{
		var travel = TravelMgr.Instance;
		var field = SaveBoardData.Capture(this);
		field.theCurrentSurvivalRound = Mathf.Max(1, round);
		field.theWave = 0;
		return new SurvivalData
		{
			boardData = field,
			travelData = travel?.data,
			version = TravelMgr.RoundSaveVersion,
			savedTime = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()
		};
	}

	private void AdvanceCustomTravelRound()
	{
		if (this != Instance || !isActiveAndEnabled || customTravelTransitionInProgress) return;
		customTravelTransitionInProgress = true;
		int round = theCurrentSurvivalRound + 1;
		if (round > 21 && TravelMgr.Instance?.data?.travelProcess == TravelProcess.Round)
		{
			round = 2;
			theSun = 5000;
		}
		ModeLifecycle.Exit();
		var checkpoint = CaptureCustomTravelCheckpoint(round);
		var saves = SaveInfo.Instance;
		if (saves != null) saves.TrySaveCustomTravelCheckpoint(checkpoint);
		UIResourcesLoader.PopAll();
		UIMgr.EnterCustomTravelRound(checkpoint);
	}

	private static bool UsesLegacyPoolEndlessCheckpoint =>
		GameAPP.theBoardType == (int)LevelType.Survival
		&& GameAPP.theBoardLevel == (int)SurvivalLevel.PoolEndless;

	public void SaveTheEndless()
	{
		var saves = SaveInfo.Instance;
		if (!UsesLegacyPoolEndlessCheckpoint || this != Instance || saves == null) return;
		PlantsInLevel.SaveBoard();
		saves.SaveEndlessData();
	}

	public void ClearTheBoard()
	{
		if (this != Instance) return;
		var saves = SaveInfo.Instance;
		if (TravelLevelData.IsActive)
		{
			if (saves != null) saves.ClearCustomTravelCheckpoint();
			return;
		}
		if (PoolEndlessStrategy.IsActive)
		{
			if (saves != null) saves.ClearTypedSurvivalCheckpoint(GameAPP.theBoardLevel);
			return;
		}
		if (GameAPP.theBoardType != (int)LevelType.Survival) return;
		if (UsesLegacyPoolEndlessCheckpoint)
		{
			PlantsInLevel.ClearBoard();
			if (saves != null) saves.ClearEndlessCheckpoint();
			return;
		}
		SaveMgr.ClearBoard(GameAPP.theBoardLevel);
		if (GameAPP.theBoardLevel == (int)SurvivalLevel.UltimateEndless && saves != null)
			saves.ClearTypedSurvivalCheckpoint(GameAPP.theBoardLevel);
	}

	public void EnterEndlessGame()
	{
		isEndless = true;
		SaveInfo.Instance?.LoadEndLessData();
		if (PlantsInLevel.LoadBoard())
		{
			InitZombieList.InitZombie(GameAPP.theBoardType, GameAPP.theBoardLevel, theCurrentSurvivalRound);
			return;
		}
		Instance.theCurrentSurvivalRound = 1;
		InitZombieList.InitZombie(GameAPP.theBoardType, GameAPP.theBoardLevel, 1);
	}

	private GameObject TrySetPrePlant(int col, int row, int plantId)
	{
		var creator = createPlant != null ? createPlant : CreatePlant.Instance;
		if (creator == null) return null;
		EnsureGridSystem();
		int maxCols = boxType != null ? boxType.GetLength(0) : 10;
		int maxRows = boxType != null ? Mathf.Min(Mathf.Max(1, roadNum), boxType.GetLength(1)) : Mathf.Max(1, roadNum);
		if (col < 0 || col >= maxCols || row < 0 || row >= maxRows) return null;
		if (GameAPP.plantPrefab[plantId] == null) return null;
		if (plantId == 27 || plantId == 12)
		{
			var existing = Lawnf.Get1x1Plants(col, row);
			if (existing != null)
			{
				for (int i = 0; i < existing.Count; i++)
				{
					if (existing[i] != null && existing[i].thePlantType == plantId)
						return existing[i].gameObject;
				}
			}
		}
		return creator.SetPlant(col, row, plantId);
	}

	private void SetPrePlants()
	{
		if (boardTag.isLookStar && !isScaredyDream)
		{
			TrySetPrePlant(0, 3, 9);
		}
		if (boardTag.isRoof && !isIZ)
		{
			for (int c = 0; c < 3; c++)
			{
				for (int r = 0; r < roadNum; r++)
				{
					TrySetPrePlant(c, r, 27);
				}
			}
		}

		if (GameAPP.theBoardType == 0)
		{
			if (GameAPP.theBoardLevel == 37)
			{
				for (int c = 3; c < 5; c++)
				{
					for (int r = 0; r < Mathf.Min(5, roadNum); r++)
					{
						TrySetPrePlant(c, r, 27);
					}
				}
			}
			return;
		}

		if (GameAPP.theBoardType == 3)
		{
			if (GameAPP.theBoardLevel == 11)
			{
				TrySetPrePlant(0, 0, 1109);
			}
			return;
		}

		if (GameAPP.theBoardType == 1)
		{
			switch (GameAPP.theBoardLevel)
			{
			case 1:
				TrySetPrePlant(0, 1, 901);
				TrySetPrePlant(0, 3, 901);
				break;
			case 2:
				TrySetPrePlant(0, 1, 901);
				TrySetPrePlant(0, 3, 901);
				TrySetPrePlant(1, 1, 902);
				TrySetPrePlant(1, 3, 902);
				break;
			case 3:
				TrySetPrePlant(0, 1, 900);
				TrySetPrePlant(0, 3, 900);
				break;
			case 4:
				TrySetPrePlant(0, 1, 904);
				TrySetPrePlant(0, 3, 904);
				break;
			case 5:
				TrySetPrePlant(3, 1, 903);
				TrySetPrePlant(3, 4, 903);
				break;
			case 6:
				TrySetPrePlant(3, 2, 12);
				TrySetPrePlant(3, 3, 12);
				TrySetPrePlant(3, 2, 903);
				TrySetPrePlant(3, 3, 903);
				TrySetPrePlant(0, 1, 904);
				TrySetPrePlant(0, 4, 904);
				TrySetPrePlant(1, 1, 900);
				TrySetPrePlant(1, 4, 900);
				TrySetPrePlant(0, 0, 901);
				TrySetPrePlant(0, 5, 901);
				TrySetPrePlant(1, 0, 902);
				TrySetPrePlant(1, 5, 902);
				break;
			case 31:
				SetSuperTorch();
				break;
			case 32:
				SetSuperKelp();
				break;
			case 40:
			case 41:
				TrySetPrePlant(0, 1, 0);
				TrySetPrePlant(1, 1, 18);
				TrySetPrePlant(0, 3, 9);
				TrySetPrePlant(1, 3, 5);
				TrySetPrePlant(0, 2, 23);
				break;
			case 45:
				TrySetPrePlant(1, 1, 909);
				TrySetPrePlant(1, 4, 909);
				TrySetPrePlant(7, 1, 20);
				TrySetPrePlant(7, 4, 20);
				break;
			case 46:
				TrySetPrePlant(6, 1, 910);
				TrySetPrePlant(6, 4, 910);
				break;
			case 50:
				TrySetPrePlant(0, 0, 1109);
				break;
			case 51:
				TrySetPrePlant(7, 1, 911);
				TrySetPrePlant(7, 4, 911);
				break;
			case 54:
				TrySetPrePlant(1, 1, 1104);
				TrySetPrePlant(1, 1, 1087);
				TrySetPrePlant(1, 4, 1104);
				TrySetPrePlant(1, 4, 1087);
				TrySetPrePlant(2, 0, 20);
				TrySetPrePlant(2, 1, 20);
				TrySetPrePlant(2, 2, 12);
				TrySetPrePlant(2, 2, 20);
				TrySetPrePlant(2, 3, 12);
				TrySetPrePlant(2, 3, 20);
				TrySetPrePlant(2, 4, 20);
				TrySetPrePlant(2, 5, 20);
				break;
			case 55:
				TrySetPrePlant(5, 1, 21);
				TrySetPrePlant(5, 1, 1110);
				TrySetPrePlant(5, 4, 21);
				TrySetPrePlant(5, 4, 1110);
				break;
			case 56:
				TrySetPrePlant(0, 0, 1109);
				TrySetPrePlant(0, 11, 1109);
				break;
			case 60:
				TrySetPrePlant(0, 1, 914);
				TrySetPrePlant(0, 3, 914);
				TrySetPrePlant(0, 1, 26);
				TrySetPrePlant(0, 3, 26);
				break;
			case 64:
				for (int r = 0; r <= 4; r++)
					TrySetPrePlant(0, r, 253);
				break;
			case 68:
			case 69:
				TrySetPrePlant(1, 2, 1013);
				TrySetPrePlant(2, 2, 1012);
				TrySetPrePlant(0, 2, 1028);
				break;
			case 70:
				TrySetPrePlant(0, 1, 915);
				TrySetPrePlant(0, 3, 915);
				break;
			case 71:
				for (int r = 0; r < roadNum; r++)
				{
					TrySetPrePlant(0, r, 27);
					TrySetPrePlant(1, r, 27);
					TrySetPrePlant(2, r, 27);
					TrySetPrePlant(1, r, 916);
					TrySetPrePlant(2, r, 916);
				}
				TrySetPrePlant(0, 1, 914);
				TrySetPrePlant(0, 4, 914);
				break;
			case 72:
			case 73:
				TrySetPrePlant(0, 1, 28);
				TrySetPrePlant(0, 3, 26);
				TrySetPrePlant(1, 1, 3);
				TrySetPrePlant(1, 3, 30);
				TrySetPrePlant(0, 2, 6);
				break;
			case 74:
				TrySetPrePlant(1, 1, 1126);
				TrySetPrePlant(1, 3, 1126);
				break;
			case 75:
				TrySetPrePlant(1, 1, 1148);
				TrySetPrePlant(1, 3, 1148);
				break;
			case 76:
				TrySetPrePlant(0, 1, 905);
				TrySetPrePlant(0, 3, 905);
				break;
			case 78:
				TrySetPrePlant(4, 1, 1150);
				TrySetPrePlant(4, 3, 1150);
				break;
			case 79:
				TrySetPrePlant(1, 1, 919);
				TrySetPrePlant(1, 4, 919);
				break;
			case 81:
				TrySetPrePlant(0, 0, 1109);
				TrySetPrePlant(2, 2, 1038);
				break;
			case 83:
				TrySetPrePlant(0, 0, 1109);
				TrySetPrePlant(11, 5, 1151);
				TrySetPrePlant(11, 6, 1151);
				break;
			case 84:
			case 85:
				TrySetPrePlant(0, 1, 1);
				TrySetPrePlant(0, 3, 8);
				TrySetPrePlant(1, 1, 24);
				TrySetPrePlant(1, 3, 14);
				TrySetPrePlant(0, 2, 17);
				break;
			case 86:
				for (int r = 0; r < roadNum; r++)
					TrySetPrePlant(8, r, 906);
				break;
			case 94:
				TrySetPrePlant(1, 1, 924);
				TrySetPrePlant(1, 3, 924);
				break;
			case 96:
				for (int r = 1; r <= 4; r++)
					TrySetPrePlant(0, r, 253);
				break;
			case 97:
				TrySetPrePlant(0, 0, 1109);
				TrySetPrePlant(3, 5, 1151);
				TrySetPrePlant(3, 6, 1151);
				break;
			case 98:
			{
				GameObject singleGo = TrySetPrePlant(0, 2, 0);
				theSun = 0;
				boardTag.isSingle = true;
				if (singleGo != null && singleGo.TryGetComponent<Plant>(out var singlePlant))
				{
					singlePlant.thePlantAttackInterval = 0.3f;
					controlPlants.Add(singlePlant);
				}
				break;
			}
			case 101:
				TrySetPrePlant(0, 1, 926);
				TrySetPrePlant(0, 3, 926);
				break;
			case 108:
				TrySetPrePlant(0, 2, 927);
				break;
			case 113:
				TrySetPrePlant(0, 1, 0);
				TrySetPrePlant(1, 1, 25);
				TrySetPrePlant(0, 3, 9);
				TrySetPrePlant(1, 3, 8);
				TrySetPrePlant(0, 2, 1151);
				break;
			case 121:
				TrySetPrePlant(0, 1, 30);
				TrySetPrePlant(1, 1, 26);
				TrySetPrePlant(0, 4, 7);
				TrySetPrePlant(1, 4, 3);
				TrySetPrePlant(0, 2, 12);
				TrySetPrePlant(0, 2, 34);
				break;
			case 128:
				TrySetPrePlant(1, 1, 1220);
				TrySetPrePlant(1, 3, 1220);
				break;
			case 130:
				TrySetPrePlant(0, 1, 0);
				TrySetPrePlant(1, 1, 3);
				TrySetPrePlant(0, 4, 25);
				TrySetPrePlant(1, 4, 32);
				TrySetPrePlant(0, 3, 12);
				TrySetPrePlant(1, 3, 12);
				TrySetPrePlant(0, 2, 15);
				break;
			case 138:
				TrySetPrePlant(2, 2, 1038);
				break;
			case 159:
				TrySetPrePlant(0, 1, 0);
				TrySetPrePlant(1, 1, 28);
				TrySetPrePlant(0, 4, 5);
				TrySetPrePlant(1, 4, 1);
				TrySetPrePlant(0, 2, 12);
				TrySetPrePlant(0, 3, 12);
				TrySetPrePlant(0, 2, 1279);
				break;
			case 162:
				TrySetPrePlant(0, 0, 1030);
				TrySetPrePlant(1, 0, 14);
				TrySetPrePlant(2, 0, 1030);
				break;
			case 170:
				TrySetPrePlant(0, 0, 26);
				TrySetPrePlant(0, 1, 28);
				TrySetPrePlant(0, 2, 17);
				TrySetPrePlant(0, 3, 3);
				TrySetPrePlant(0, 4, 32);
				break;
			}
		}
	}

	private void SetSuperTorch()
	{
		TrySetPrePlant(4, 0, 0);
		TrySetPrePlant(5, 0, 18);
		TrySetPrePlant(4, 1, 1000);
		TrySetPrePlant(5, 1, 1053);
		TrySetPrePlant(4, 2, 1001);
		TrySetPrePlant(5, 2, 1052);
		TrySetPrePlant(4, 3, 1000);
		TrySetPrePlant(5, 3, 1053);
		TrySetPrePlant(4, 4, 0);
		TrySetPrePlant(5, 4, 18);
	}

	private void SetSuperKelp()
	{
		TrySetPrePlant(0, 2, 1066);
		TrySetPrePlant(0, 3, 1066);
		TrySetPrePlant(1, 2, 1051);
		TrySetPrePlant(1, 3, 1051);
		TrySetPrePlant(2, 2, 1050);
		TrySetPrePlant(2, 3, 1050);
	}
}
