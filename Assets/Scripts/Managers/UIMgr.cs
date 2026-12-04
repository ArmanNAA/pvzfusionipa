using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using SceneFactory = GameLevel.Scene.SceneManager;

public class UIMgr : MonoBehaviour
{
	public enum SceneType
	{
		Day = 0,
		Night = 1,
		Pool = 2,
		NightPool = 3,
		Roof = 4,
		NightRoof = 5,
		Day_6 = 6,
		Night_6 = 7
	}

	public const string MainMenuResource = "ui/prefabs/MainMenu";
	public const string AdventureMenuResource = "ui/prefabs/AdvantureMenu";
	public const string PauseMenuResource = "ui/prefabs/PauseMenu";

	internal static bool LevelTutorialsDisabled => GameAPP.config?.disablelevelTutor == true;

	internal static bool UsesEasyTravel(Board board) => board != null && GameAPP.config?.easyTravel == true
		&& (board.isTravel || board.boardTag.isTravel || GameAPP.theBoardType == (int)LevelType.TravelAdvanture);

	internal static void CompleteEasyTravel(Board board)
	{
		if (board == null || board != Board.Instance) return;
		board.over = true;
		if (board.boardStatistics != null && board.boardStatistics.gameResult != GameResult.Victory)
			board.boardStatistics.GameOver(GameResult.Victory);
		board.ClearTheBoard();
		SaveInfo.Instance?.SavePlayerData();
		EnterAdvantureMenu(board.boardTag);
	}

	public static void EnterMainMenu()
	{
		GameAPP.OnModeChanging();
		TravelMgr.Instance?.Clear();
		ReleaseBoard();
		ClearCanvas();
		if (Camera.main != null) Camera.main.transform.position = new Vector3(0f, 0f, -200f);
		Retire(GameObject.Find("Tutor"));
		Time.timeScale = GameAPP.gameSpeed;
		GameAPP.theBoardLevel = -1;
		GameAPP.theBoardType = -1;
		GameAPP.theGameStatus = (int)GameAPP.GameStatus.OutGame;
		GameAPP.ChangeMusic(0);
		GameAPP.PlaySoundNotPause(38);
		SetBoardAudioPaused(false);
		InGameText.EnsureToastHost();
		string menuPath = (GameAPP.TravelMenu && Resources.Load<GameObject>("ui/prefabs/MainMenu_travel") != null)
			? "ui/prefabs/MainMenu_travel"
			: MainMenuResource;
		ShowMenu(menuPath);
	}

	public static void EnterAdvantureMenu()
	{
		var boardTag = Board.Instance != null ? Board.Instance.boardTag : default(Board.BoardTag);
		EnterAdvantureMenu(boardTag);
	}

	public static void EnterAdvantureMenu(Board.BoardTag boardTag)
	{
		int level = GameAPP.theBoardLevel;
		if (GameAPP.theBoardType == (int)LevelType.Survival && level == (int)SurvivalLevel.HoverGarden)
		{
			EnterSurvivalEMenu();
			return;
		}
		if (boardTag.isTreasure)
		{
			EnterLevelMenu("ui/prefabs/TreasureMainMenu");
			return;
		}
		if (boardTag.isGarden)
		{
			EnterLevelMenu("ui/prefabs/GardenProtectionMenu");
			return;
		}
		switch (GameAPP.theBoardType)
		{
			case (int)LevelType.Challenge:
				if (level == (int)ChallengeLevel.FruitNinjia2)
				{
					EnterLevelMenu("ui/prefabs/TravelChallengeMenu");
					return;
				}
				if (level == (int)ChallengeLevel.Garden1
					|| (level >= (int)ChallengeLevel.Garden2 && level <= (int)ChallengeLevel.Garden5)
					|| level == (int)ChallengeLevel.NewGarden)
				{
					EnterLevelMenu("ui/prefabs/GardenProtectionMenu");
					return;
				}
				if (level == (int)ChallengeLevel.TreasureMiner
					|| (level >= (int)ChallengeLevel.TreasureLevel1 && level <= (int)ChallengeLevel.TreasureLevel4)
					|| level == (int)ChallengeLevel.Treasure_fate)
				{
					EnterLevelMenu("ui/prefabs/TreasureMainMenu");
					return;
				}
				EnterChallengeMenu();
				return;
			case (int)LevelType.IZ:
				EnterIZEMenu();
				return;
			case (int)LevelType.Survival:
				if (level == (int)SurvivalLevel.HoverGarden)
				{
					EnterSurvivalEMenu();
					return;
				}
				if (level == (int)SurvivalLevel.EndlessTower
					|| level == (int)SurvivalLevel.TowerDayEndless
					|| level == (int)SurvivalLevel.TowerNightEndless)
				{
					EnterLevelMenu("ui/prefabs/TowerMenu");
					return;
				}
				if (IsTravelSurvival(level)
					|| level == (int)SurvivalLevel.TravelRogue
					|| level == (int)SurvivalLevel.CustomTravel
					|| boardTag.isTravel)
				{
					EnterLevelMenu("ui/prefabs/TravelMenu");
					return;
				}
				EnterSurvivalEMenu();
				return;
			case (int)LevelType.Explore: EnterLevelMenu("ui/prefabs/ExploreMenu"); return;
			case (int)LevelType.TravelAdvanture: EnterLevelMenu("ui/prefabs/TravelAdvantureMenu"); return;
			case (int)LevelType.SkinLevel: EnterLevelMenu("ui/prefabs/TravelChallengeMenu"); return;
			case (int)LevelType.AbyssRealm: EnterLevelMenu("ui/prefabs/AbyssMenu"); return;
			case (int)LevelType.TowerLevel: EnterLevelMenu("ui/prefabs/TowerMenu"); return;
			case (int)LevelType.StarAdvanture: EnterLevelMenu("ui/prefabs/AdvantureMenu2"); return;
			case (int)LevelType.CustomLevel: EnterLevelMenu("ui/prefabs/CustomLevelMenu"); return;
			case (int)LevelType.NewAdvanture:
				if (level >= 10) EnterLevelMenu("ui/prefabs/NightSnowAdvantureMenu");
				else EnterChallengeMenu();
				return;
			case (int)LevelType.Advanture:
				EnterClassicAdvantureMenu(level);
				return;
			default: EnterLevelMenu(AdventureMenuResource); return;
		}
	}

	public static BaseMenu EnterClassicAdvantureMenu(int focusStage = 1)
	{
		var title = GameAPP.canvas != null ? GameAPP.canvas.GetComponentInChildren<MainMenu>() : null;
		if (title != null && GameAPP.board == null && UIModalInput.CanReceive(title))
		{
			GameAPP.ChangeMusic(1);
			var pushed = title.PushPrefab(Resources.Load<GameObject>("ui/prefabs/ChallengeMenu"));
			ConfigureClassicAdvantureMenu(pushed, CheckAdv.LoadStage());
			return pushed;
		}
		ReleaseBoard();
		ClearCanvas();
		MenuNormalSettings();
		var menu = ShowMenu("ui/prefabs/ChallengeMenu");
		if (menu != null)
		{
			menu.RootClosed = EnterMainMenu;
			ConfigureClassicAdvantureMenu(menu, focusStage);
		}
		return menu;
	}

	private static void ConfigureClassicAdvantureMenu(BaseMenu menu, int focusStage)
	{
		if (menu == null) return;
		menu.name = "ClassicAdvantureMenu";
		foreach (string labelName in new[] { "Background/Shadow", "Background/Name" })
		{
			var label = menu.transform.Find(labelName)?.GetComponent<TMP_Text>();
			if (label != null) label.text = "冒险模式";
		}
		var firstBtns = menu.transform.Find("Levels/FirstBtns");
		if (firstBtns != null) firstBtns.gameObject.SetActive(false);
		var advPage = menu.transform.Find("Levels/PageAdvantureLevel");
		if (advPage != null)
		{
			advPage.gameObject.SetActive(true);
			var backToIndex = advPage.Find("BackToIndex");
			if (backToIndex != null) backToIndex.gameObject.SetActive(false);
			var clg = advPage.Find("Pages")?.GetComponent<ClgLevelMgr>();
			if (clg != null && clg.transform.childCount > 0)
			{
				int page = Mathf.Clamp((Mathf.Clamp(focusStage, 1, 45) - 1) / 18, 0, clg.transform.childCount - 1);
				clg.ChangePage(page);
			}
		}
	}

	public static void EnterChallengeMenu() => EnterLevelMenu("ui/prefabs/ChallengeMenu");

	public static void EnterIZEMenu() => EnterLevelMenu("ui/prefabs/IZMenu");

	public static void EnterSurvivalEMenu() => EnterLevelMenu("ui/prefabs/SurvivalMenu");

	private static void EnterLevelMenu(string path)
	{
		var title = GameAPP.canvas != null ? GameAPP.canvas.GetComponentInChildren<MainMenu>() : null;
		if (title != null && GameAPP.board == null && UIModalInput.CanReceive(title))
		{
			GameAPP.ChangeMusic(1);
			title.PushMenuUp(path);
			return;
		}
		ReleaseBoard();
		ClearCanvas();
		MenuNormalSettings();
		var menu = ShowMenu(path);
		if (menu != null) menu.RootClosed = EnterMainMenu;
	}

	private static void MenuNormalSettings()
	{
		GameAPP.OnModeChanging();
		GameAPP.gameSpeed = GameSpeedMgr.Normalize(GameAPP.gameSpeed);
		Time.timeScale = GameAPP.gameSpeed;
		GameAPP.theBoardLevel = -1;
		GameAPP.theBoardType = -1;
		GameAPP.theGameStatus = (int)GameAPP.GameStatus.OutGame;
		GameAPP.ChangeMusic(1);
	}

	public static void EnterPauseMenu(int place)
	{
		if (place != 0)
		{
			ShowOverlay("ui/prefabs/PauseMenu_mainMenu");
			return;
		}
		if (PauseMenu.Instance != null || GameAPP.canvas == null || GameAPP.board == null) return;
		var menu = ShowMenu(PauseMenuResource) as PauseMenu;
		if (menu == null) return;
		menu.EnterPause();
	}

	internal static void SetBoardAudioPaused(bool paused)
	{
		SetAudioPaused(GameAPP.gameAPP != null ? GameAPP.gameAPP.GetComponent<AudioSource>() : null, paused);
		SetAudioPaused(Camera.main != null ? Camera.main.GetComponent<AudioSource>() : null, paused);
	}

	private static void SetAudioPaused(AudioSource source, bool paused)
	{
		if (source == null) return;
		if (paused) source.Pause();
		else source.UnPause();
	}

	internal static void RestartCurrentLevel()
	{
		int type = GameAPP.theBoardType, level = GameAPP.theBoardLevel;
		if (GameAPP.board == null || level < 0)
		{
			EnterMainMenu();
			return;
		}
		if (TravelLevelData.IsActive && TravelMgr.Instance?.data is TravelData travel)
		{
			TravelMenu.Config.routeBossType = travel.routeBossType;
			TravelMenu.Config.travelDifficulty = travel.travelDifficulty;
			TravelMenu.Config.travelProcess = travel.travelProcess;
			EnterCustomTravelRound(null);
			return;
		}
		Board.Instance?.ClearTheBoard();
		EnterGame(type, level);
	}

	internal static bool IsLevelComplete(int levelType, int number)
	{
		if (levelType == (int)LevelType.Explore)
			return GameAPP.exploreLevelCompleted.Contains(number)
				|| (GameAPP.gameLevelCompleted != null && number >= 0 && number < GameAPP.gameLevelCompleted.Length && GameAPP.gameLevelCompleted[number]);
		if (levelType == (int)LevelType.SkinLevel)
			return GameAPP.skinLevelCompleted.Contains(number);
		if (levelType == (int)LevelType.NewAdvanture)
			return GameLevel.NightSnowLevelData.ReadCleared(number);
		if (levelType == (int)LevelType.AbyssRealm)
		{
			var ad = GameLevel.Abyss.AbyssManager.Data ?? EvolutionModeSaves.Current.LoadAbyss();
			if (ad != null && number >= 1 && number < ad.arrivedLevel)
				return true;
			return GameAPP.config?.levelComplete != null
				&& GameAPP.config.levelComplete.TryGetClearanceRate(LevelType.AbyssRealm, number, out float abyssRate)
				&& abyssRate > 0f;
		}
		if (levelType == (int)LevelType.TowerLevel)
		{
			var td = TowerManager.Instance?.Data ?? EvolutionModeSaves.Current.LoadTower();
			if (td != null && number >= 1 && number < td.towerLevel)
				return true;
			return GameAPP.config?.levelComplete != null
				&& GameAPP.config.levelComplete.TryGetClearanceRate(LevelType.TowerLevel, number, out float towerRate)
				&& towerRate > 0f;
		}
		if (levelType == (int)LevelType.StarAdvanture)
		{
			var starData = AdvantureConfig.data ?? AdvantureData.Instance ?? EvolutionModeSaves.Current.LoadStarAdventure();
			return starData != null && starData.GetResult((AdvantureLevel)number, MissionResult.First);
		}
		var progress = levelType switch
		{
			0 => GameAPP.advLevelCompleted,
			1 => GameAPP.clgLevelCompleted,
			2 => GameAPP.gameLevelCompleted,
			3 => GameAPP.survivalLevelCompleted,
			_ => null
		};
		return progress != null && number >= 0 && number < progress.Length && progress[number];
	}

	private static BaseMenu ShowMenu(string path)
	{
		if (GameAPP.canvas == null) return null;
		var prefab = Resources.Load<GameObject>(path);
		if (prefab == null) return null;
		var instance = Object.Instantiate(prefab, GameAPP.canvas.transform, false);
		instance.name = prefab.name;
		var menu = instance.GetComponent<BaseMenu>();
		if (menu == null) return null;
		Round17MenuBindings.BindLegacy(menu, prefab.name);
		return menu;
	}

	private static void ShowOverlay(string path)
	{
		if (GameAPP.canvas == null) return;
		var active = GameAPP.canvas.GetComponentsInChildren<BaseMenu>()
			.LastOrDefault(menu => menu.isActiveAndEnabled && !(menu is InGameUI) && UIModalInput.CanReceive(menu));
		if (active != null)
		{
			active.PushMenuUp(path);
			return;
		}
		var popup = ShowMenu(path);
		if (popup != null && GameAPP.theGameStatus == (int)GameAPP.GameStatus.OpenOptions)
			popup.RootClosed = () => GameAPP.theGameStatus = (int)GameAPP.GameStatus.OutGame;
	}

	private static void ReleaseBoard()
	{
		M16ArcadeGestureSession.ReleaseForModeChange();
		var board = GameAPP.board;
		GameAPP.board = null;
		if (board != null)
		{
			if (board.TryGetComponent<M16GridGestureSession>(out var grid))
				grid.ReleaseForModeChange();
			if (board.TryGetComponent<Board>(out var comp) && Board.Instance == comp)
				Board.Instance = null;
		}
		Retire(board);
	}

	private static void Retire(GameObject target)
	{
		if (target == null) return;
		target.SetActive(false);
		if (Application.isPlaying) Object.Destroy(target);
		else Object.DestroyImmediate(target);
	}

	private static bool IsTravelSurvival(int levelNumber) => TravelMgr.IsLegacyPreset(levelNumber);

	private static bool IsEndlessSurvival(int levelNumber)
	{
		switch (levelNumber)
		{
			case 7:
			case 11:
			case 15:
			case 17:
			case 18:
			case 19:
			case 20:
			case 22:
			case 23:
			case 26:
			case 27:
			case 28:
			case 29:
			case 31:
			case 32:
			case 33:
			case 39:
				return true;
			default:
				return false;
		}
	}

	private static Action ResolveMenuReturn(GameObject menu, LevelType levelType, int levelNumber)
	{
		string menuName = menu != null ? menu.name : null;
		if (!string.IsNullOrEmpty(menuName))
		{
			if (menuName.Contains("TravelChallenge")) return () => EnterLevelMenu("ui/prefabs/TravelChallengeMenu");
			if (menuName.Contains("HotLevel")) return () => EnterLevelMenu("ui/prefabs/HotLevelMenu");
			if (menuName.Contains("TravelGame")) return () => EnterLevelMenu("ui/prefabs/TravelGameMenu");
			if (menuName.Contains("TravelMenu")) return () => EnterLevelMenu("ui/prefabs/TravelMenu");
			if (menuName.Contains("GardenProtection")) return () => EnterLevelMenu("ui/prefabs/GardenProtectionMenu");
			if (menuName.Contains("TowerMenu")) return () => EnterLevelMenu("ui/prefabs/TowerMenu");
			if (menuName.Contains("TravelAdvanture")) return () => EnterLevelMenu("ui/prefabs/TravelAdvantureMenu");
			if (menuName.Contains("ExploreMenu")) return () => EnterLevelMenu("ui/prefabs/ExploreMenu");
		}
		switch (levelType)
		{
			case LevelType.Challenge:
				return (levelNumber == (int)ChallengeLevel.FruitNinjia2)
					? (Action)(() => EnterLevelMenu("ui/prefabs/TravelChallengeMenu"))
					: EnterChallengeMenu;
			case LevelType.IZ: return EnterIZEMenu;
			case LevelType.Survival:
				return levelNumber == (int)SurvivalLevel.CustomTravel
					? (Action)(() => EnterLevelMenu("ui/prefabs/TravelMenu"))
					: EnterSurvivalEMenu;
			case LevelType.Explore: return () => EnterLevelMenu("ui/prefabs/ExploreMenu");
			case LevelType.TravelAdvanture: return () => EnterLevelMenu("ui/prefabs/TravelAdvantureMenu");
			case LevelType.SkinLevel: return () => EnterLevelMenu("ui/prefabs/TravelChallengeMenu");
			case LevelType.AbyssRealm: return () => EnterLevelMenu("ui/prefabs/AbyssMenu");
			case LevelType.NewAdvanture:
				return (levelNumber >= 1 && levelNumber <= 9)
					? (Action)EnterChallengeMenu
					: () => EnterLevelMenu("ui/prefabs/NightSnowAdvantureMenu");
			case LevelType.TowerLevel: return () => EnterLevelMenu("ui/prefabs/TowerMenu");
			case LevelType.CustomLevel: return () => EnterLevelMenu("ui/prefabs/CustomLevelMenu");
			default: return EnterMainMenu;
		}
	}

	private static void EnterMenuForLevelType(LevelType type, int level, GameObject menu = null)
	{
		ResolveMenuReturn(menu, type, level)();
	}

	public static void EnterGame(int levelType, int levelNumber, GameObject menu = null)
	{
		if (menu != null && levelType == (int)LevelType.TowerLevel && !TowerWindowCheck.IsUnlocked(levelNumber)) return;
		if (levelType == (int)LevelType.Advanture) CheckAdv.BeginClassicLevel(levelNumber, menu);
		GameAPP.OnModeChanging();
		ReleaseBoard();
		ClearCanvas();
		Time.timeScale = GameAPP.gameSpeed;
		for (int i = 0; i < GameAPP.unlocked.Length; i++)
		{
			GameAPP.unlocked[i] = false;
		}
		if (levelType == 3 && IsTravelSurvival(levelNumber) && SaveMgr.ExistSaves(levelNumber) && SaveMgr.boardData[2] > 0)
		{
			EnterTravelGame(levelType, levelNumber, SaveMgr.boardData[2]);
			return;
		}
		TravelMgr.Instance?.Clear();
		if (levelType == (int)LevelType.Survival && levelNumber == (int)SurvivalLevel.CustomTravel)
		{
			EnterCatalogLevel(LevelType.Survival, levelNumber, menu, SaveInfo.Instance?.GetCustomTravelCheckpoint());
			return;
		}
		if (levelType == (int)LevelType.Survival && levelNumber == (int)SurvivalLevel.TravelRogue)
		{
			TravelRogueManager.PrepareRun(EvolutionModeSaves.Current.LoadTravelRogue()
				?? SaveInfo.Instance?.GetSurvivalData(levelNumber));
			EnterCatalogLevel(LevelType.Survival, levelNumber, menu);
			return;
		}
		if (levelType == (int)LevelType.Survival && levelNumber == (int)SurvivalLevel.HoverGarden)
		{
			TravelMgr.Instance?.Clear();
			var hoverSaved = EvolutionModeSaves.Current.LoadHoverGarden();
			if (hoverSaved != null)
				HoverGardenManager.PrepareRun(hoverSaved);
			else
				HoverGardenManager.PrepareRun(SaveInfo.Instance?.GetSurvivalData(41));
			EnterCatalogLevel(LevelType.Survival, 41, menu);
			return;
		}
		if (levelType == (int)LevelType.StarAdvanture)
		{
			EnterStarAdventure(levelNumber);
			return;
		}
		if (levelType == 2)
		{
			EnterIZGame(levelNumber);
			return;
		}
		if (levelType == (int)LevelType.TowerLevel
			|| (levelType == (int)LevelType.Survival && (levelNumber == 31 || levelNumber == 32)))
		{
			EnterTowerGame(levelType, levelNumber, menu);
			return;
		}
		if (levelType == (int)LevelType.Challenge && TryEnterChallengeMiniGame(levelNumber, menu))
		{
			return;
		}
		if (GameLevel.LevelManager.TryGetLevelData((LevelType)levelType, levelNumber, out _)
			|| levelType == (int)LevelType.Explore
			|| levelType == (int)LevelType.TravelAdvanture
			|| levelType == (int)LevelType.SkinLevel
			|| levelType == (int)LevelType.AbyssRealm
			|| levelType == (int)LevelType.NewAdvanture
			|| levelType == (int)LevelType.CustomLevel)
		{
			EnterCatalogLevel((LevelType)levelType, levelNumber, menu);
			return;
		}
		if (levelType == (int)LevelType.Survival && IsTravelSurvival(levelNumber))
		{
			EnterTravelGame(levelType, levelNumber, 1);
			return;
		}

		var modernScene = (global::SceneType)GetSceneType(levelType, levelNumber);
		bool useSceneFactory = modernScene != global::SceneType.Day
			&& modernScene != global::SceneType.Night
			&& modernScene != global::SceneType.Pool
			&& modernScene != global::SceneType.Day_6
			&& modernScene != global::SceneType.Night_6;

		GameAPP.ChangeMusic(1);
		GameAPP.theBoardType = levelType;
		GameAPP.theBoardLevel = levelNumber;

		Board board;
		GameObject boardObj;
		if (useSceneFactory && SceneFactory.TryCreateBoard(modernScene, out board, out _))
		{
			boardObj = board.gameObject;
		}
		else
		{
			var prefab = Resources.Load<GameObject>(GetMapName(levelType, levelNumber))
				?? Resources.Load<GameObject>("background/background1");
			boardObj = Object.Instantiate(prefab);
			boardObj.name = "Background";
			GameAPP.board = boardObj;
			board = boardObj.GetComponent<Board>();
			if (board == null)
			{
				board = boardObj.AddComponent<Board>();
			}
		}

		ApplyBoardFlags(board, levelType, levelNumber);
		if ((levelType == 1 && levelNumber == (int)ChallengeLevel.EndlessShooting)
			|| (levelType == 3 && levelNumber == (int)SurvivalLevel.UltimateEndless))
		{
			if (board.GetComponent<EndlessShooting>() == null)
				board.gameObject.AddComponent<EndlessShooting>();
			if (board.theCurrentSurvivalRound <= 0)
				board.theCurrentSurvivalRound = 1;
		}

		if (levelType == 3)
		{
			if (levelNumber == 7)
			{
				board.EnterEndlessGame();
			}
			else
			{
				board.theCurrentSurvivalRound = 1;
				if (IsEndlessSurvival(levelNumber))
				{
					board.isEndless = true;
					board.boardTag.isEndless = true;
				}
			}
			if (SaveMgr.ExistSaves(levelNumber) && levelNumber != 7)
			{
				SaveMgr.LoadBoard(levelNumber);
			}
			InitZombieList.InitZombie(levelType, levelNumber, board.theCurrentSurvivalRound);
		}
		else
		{
			InitZombieList.InitZombie(levelType, levelNumber);
		}
		GameAPP.theGameStatus = 2;
		boardObj.AddComponent<InitBoard>();
	}

	private static bool TryEnterChallengeMiniGame(int levelNumber, GameObject menu)
	{
		Action back = ResolveMenuReturn(menu, LevelType.Challenge, levelNumber);
		switch ((ChallengeLevel)levelNumber)
		{
			case ChallengeLevel.ZumaGame:
			{
				GameObject zumaPrefab = Resources.Load<GameObject>("zuma/background/Background");
				if (zumaPrefab == null)
				{
					back();
					return true;
				}
				GameAPP.ChangeMusic(13);
				GameAPP.theBoardType = (int)LevelType.Challenge;
				GameAPP.theBoardLevel = levelNumber;
				GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
				GameObject zumaObj = Object.Instantiate(zumaPrefab);
				zumaObj.name = zumaPrefab.name;
				GameAPP.board = zumaObj;
				if (zumaObj.GetComponentInChildren<Zuma>(true) == null)
					zumaObj.AddComponent<Zuma>();
				var uiPrefab = Resources.Load<GameObject>("ui/prefabs/ZumaUI");
				var hudParent = GameAPP.canvasUp != null ? GameAPP.canvasUp.transform : GameAPP.canvas?.transform;
				if (uiPrefab != null && hudParent != null)
				{
					var uiGo = Object.Instantiate(uiPrefab, hudParent, false);
					uiGo.name = uiPrefab.name;
					if (uiGo.TryGetComponent<UIModalInput>(out var modal)) modal.enabled = false;
					UISafeAreaAdapter.Attach(uiGo);
					foreach (var zb in uiGo.GetComponentsInChildren<ZumaBtn>(true))
					{
						var graphic = zb.GetComponent<Graphic>();
						if (graphic == null) continue;
						foreach (var col in zb.GetComponents<Collider2D>()) col.enabled = false;
						InGameHudControls.UseRootGraphic(zb.gameObject);
						var button = zb.GetComponent<Button>();
						if (button == null)
						{
							button = zb.gameObject.AddComponent<Button>();
						}
						button.transition = Selectable.Transition.None;
						button.targetGraphic = graphic;
						var captured = zb;
						button.onClick.RemoveAllListeners();
						button.onClick.AddListener(() =>
						{
							if (UIModalInput.CanReceive(button)) captured.TriggerTapFromCanvas();
						});
					}
				}
				Time.timeScale = Mathf.Max(1f, GameAPP.gameSpeed);
				return true;
			}
			case ChallengeLevel.BilliardBall:
			case ChallengeLevel.BilliardBall2:
			case ChallengeLevel.BilliardBall3:
			case ChallengeLevel.BrickBall:
			case ChallengeLevel.BrickEndless:
			case ChallengeLevel.BrickBall2:
			{
				GameAPP.theBoardType = (int)LevelType.Challenge;
				GameAPP.theBoardLevel = levelNumber;
				GameAPP.theGameStatus = (int)GameAPP.GameStatus.InInterlude;
				var scene = (global::SceneType)GetSceneType(GameAPP.theBoardType, levelNumber);
				if (!SceneFactory.TryCreateBoard(scene, out var board, out string error))
				{
					Debug.LogWarning(error);
					back();
					return true;
				}
				board.disableSelectCard = true;
				board.newZombieWaveCountDown = 3f;
				if (scene == global::SceneType.BilliardBallMidDay || scene == global::SceneType.MidMap)
				{
					board.boardTag.isMidMap = true;
					board.boardTag.isMidMap2 = true;
				}
				if (levelNumber <= (int)ChallengeLevel.BilliardBall3)
				{
					board.boardTag.billiardBall = true;
					board.boardTag.disableMower = true;
					board.cardBank = levelNumber != (int)ChallengeLevel.BilliardBall;
					if (board.cardBank) board.theSun = 0;
					board.boardVicotry = new GameLevel.DefaultVictory();
				}
				else
				{
					board.boardTag.isBrick = true;
					board.boardTag.disableMower = scene == global::SceneType.MidMap;
					var manager = board.GetComponent<BrickManager>() ?? board.gameObject.AddComponent<BrickManager>();
					manager.board = board;
					if (levelNumber == (int)ChallengeLevel.BrickEndless) manager.max = 1000;
				}
				GameAPP.ChangeMusic(1);
				InitZombieList.InitZombie(GameAPP.theBoardType, levelNumber);
				board.gameObject.AddComponent<InitBoard>();
				return true;
			}
			case ChallengeLevel.BubbleGame:
			{
				GameAPP.theBoardType = (int)LevelType.Challenge;
				GameAPP.theBoardLevel = levelNumber;
				if (!SceneFactory.TryCreateBoard(global::SceneType.Day_bubble, out var bubbleBoard, out _))
				{
					back();
					return true;
				}
				bubbleBoard.boardTag.isBubbleGame = true;
				bubbleBoard.boardTag.disableSummonZombie = true;
				bubbleBoard.enabled = false;
				GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
				var hud = InitBoard.MountLevelHud(bubbleBoard, GameAPP.canvas.transform);
				hud?.GetComponent<InGameUIMgr>()?.ShowBattleHud();
				return true;
			}
			case ChallengeLevel.Chess:
			{
				GameAPP.theBoardType = (int)LevelType.Challenge;
				GameAPP.theBoardLevel = levelNumber;
				if (!SceneFactory.TryCreateBoard(global::SceneType.Chess, out var chessBoard, out _))
				{
					back();
					return true;
				}
				chessBoard.boardTag.isChess = true;
				chessBoard.boardTag.disableSummonZombie = true;
				chessBoard.theMaxWave = 0;
				var cm = chessBoard.GetComponent<ChessManager>();
				if (cm == null)
				{
					cm = chessBoard.gameObject.AddComponent<ChessManager>();
				}
				cm.board = chessBoard;
				GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
				var hud = InitBoard.MountLevelHud(chessBoard, GameAPP.canvas.transform);
				hud?.GetComponent<InGameUIMgr>()?.ShowBattleHud();
				return true;
			}
			case ChallengeLevel.LoonGame:
			{
				GameAPP.theBoardType = (int)LevelType.Challenge;
				GameAPP.theBoardLevel = levelNumber;
				if (!SceneFactory.TryCreateBoard(global::SceneType.Day, out var loonBoard, out _))
				{
					back();
					return true;
				}
				loonBoard.boardTag.isLoonGame = true;
				loonBoard.boardTag.isConvey = true;
				loonBoard.disableSelectCard = true;
				loonBoard.cardBank = false;
				loonBoard.SetRedLine(2);
				loonBoard.newZombieWaveCountDown = 3f;
				loonBoard.config.conveyInterval = 4f;
				for (int i = 0; i < 3; i++)
				{
					loonBoard.seedPool.Add(MixData.PlantType.IceNut);
					loonBoard.seedPool.Add(MixData.PlantType.CaltropNut);
					loonBoard.seedPool.Add(MixData.PlantType.SquashNut);
				}
				for (int i = 0; i < 2; i++)
				{
					loonBoard.seedPool.Add(MixData.PlantType.NutChomper);
					loonBoard.seedPool.Add(MixData.PlantType.FireNut);
					loonBoard.seedPool.Add(MixData.PlantType.HypnoNut);
					loonBoard.seedPool.Add(MixData.PlantType.PortalNut);
				}
				loonBoard.seedPool.Add(MixData.PlantType.DoomNut);
				loonBoard.seedPool.Add(MixData.PlantType.CherryNut);
				loonBoard.seedPool.Add(MixData.PlantType.BigWallNut);
				GameAPP.ChangeMusic(1);
				InitZombieList.InitZombie(GameAPP.theBoardType, levelNumber);
				GameAPP.theGameStatus = 2;
				loonBoard.gameObject.AddComponent<InitBoard>();
				return true;
			}
			default:
				return false;
		}
	}

	private static void EnterTowerGame(int levelType, int levelNumber, GameObject menu = null)
	{
		int mapLevel = (levelType == 3 && levelNumber == 31) ? 9
			: (levelType == 3 && levelNumber == 32) ? 18
			: Mathf.Max(1, levelNumber);
		string mapPath = TowerData.GetTowerMap(mapLevel);
		var prefab = Resources.Load<GameObject>(mapPath) ?? Resources.Load<GameObject>("background/towermaps/Tower1");
		if (prefab == null)
		{
			EnterMenuForLevelType((LevelType)levelType, levelNumber, menu);
			return;
		}
		GameAPP.ChangeMusic(1);
		GameAPP.theBoardType = levelType;
		GameAPP.theBoardLevel = levelNumber;
		GameObject obj = Object.Instantiate(prefab);
		obj.name = "Background";
		GameAPP.board = obj;
		var board = obj.GetComponent<Board>();
		if (board == null)
		{
			board = obj.AddComponent<Board>();
		}
		board.isTowerDefense = true;
		board.boardTag.isTowerDefence = true;
		board.boardTag.disableMower = true;
		bool night = mapLevel >= 10 && mapLevel <= 18;
		board.isNight = night;
		board.boardTag.isNight = night;
		bool endless = levelType == 3;
		board.isEndless = endless;
		board.boardTag.isEndless = endless;
		if (endless && board.theCurrentSurvivalRound <= 0)
			board.theCurrentSurvivalRound = 1;
		var tm = obj.GetComponent<TowerManager>();
		if (tm == null)
		{
			tm = obj.AddComponent<TowerManager>();
		}
		TowerManager.Instance = tm;
		TowerData.SetBoxData(board, levelNumber);
		TowerData.SetCamera();
		if (endless && SaveMgr.ExistSaves(levelNumber))
		{
			SaveMgr.LoadBoard(levelNumber);
		}
		InitZombieList.InitZombie(levelType, levelNumber, endless ? board.theCurrentSurvivalRound : 0);
		GameAPP.theGameStatus = 2;
		obj.AddComponent<InitBoard>();
	}

	public static void EnterTravelGame(int levelType, int levelNumber, int theRound)
	{
		GameAPP.OnModeChanging();
		ReleaseBoard();
		ClearCanvas();
		Time.timeScale = GameAPP.gameSpeed;
		GameAPP.ChangeMusic(1);
		GameAPP.theBoardType = levelType;
		GameAPP.theBoardLevel = levelNumber;
		for (int i = 0; i < GameAPP.unlocked.Length; i++)
		{
			GameAPP.unlocked[i] = false;
		}
		int round = Mathf.Max(1, theRound);
		var checkpoint = SaveMgr.ReadRound(levelNumber);
		bool randomTerrain = levelNumber == (int)SurvivalLevel.RandomTravel || levelNumber == (int)SurvivalLevel.EndlessTravel;
		var scene = TravelMgr.LegacyScene(levelNumber, round, checkpoint);
		if (!SceneFactory.TryCreateBoard(scene, out var board, out string error))
		{
			Debug.LogWarning(error);
			if (!SceneFactory.TryCreateBoard(global::SceneType.Day_6, out board, out _))
			{
				EnterSurvivalEMenu();
				return;
			}
		}
		board.isTravel = true;
		board.boardTag.isTravel = true;
		board.boardTag.enableTravelPlant = true;
		board.boardTag.enableTravelBuff = true;
		board.boardTag.randomTravel = randomTerrain;
		bool endless = levelNumber == 26;
		board.isEndless = endless;
		board.boardTag.isEndless = endless;
		board.theCurrentSurvivalRound = round;
		if (SaveMgr.ExistSaves(levelNumber))
		{
			SaveMgr.LoadBoard(levelNumber);
		}
		if (board.theCurrentSurvivalRound <= 0)
			board.theCurrentSurvivalRound = round;
		InitZombieList.InitZombie(levelType, levelNumber, board.theCurrentSurvivalRound);
		GameAPP.theGameStatus = 2;
		board.gameObject.AddComponent<InitBoard>();
	}

	private static void EnterIZGame(int levelNumber)
	{
		GameAPP.ChangeMusic(15);
		GameAPP.theBoardType = 2;
		GameAPP.theBoardLevel = levelNumber;
		if (levelNumber > 18 && GameLevel.LevelManager.TryGetLevelData(LevelType.IZ, levelNumber, out var entry))
		{
			if (!SceneFactory.TryCreateBoard(entry.SceneType, out var board, out string message))
			{
				Debug.LogWarning(message);
				EnterIZEMenu();
				return;
			}
			board.isIZ = true;
			board.theSun = entry.StartSun;
			foreach (var plant in entry.InitialPlants)
				if (plant != null && plant.thePlantRow >= 0 && plant.thePlantRow < board.roadNum
					&& plant.thePlantColumn >= 0 && plant.thePlantColumn < board.boxType.GetLength(0))
					plant.SetPlant();
		}
		else if (levelNumber > 18)
		{
			var scene = levelNumber >= 25 ? global::SceneType.Roof : global::SceneType.NightPool;
			if (!SceneFactory.TryCreateBoard(scene, out var highBoard, out _))
			{
				GameObject fallback = Object.Instantiate(Resources.Load<GameObject>("background/backgroundIZPool"));
				fallback.transform.position = new Vector3(-10f, 5f, 0f);
				fallback.name = "Background";
				GameAPP.board = fallback;
				highBoard = fallback.AddComponent<Board>();
			}
			highBoard.isIZ = true;
			highBoard.boardTag.isIZ = true;
		}
		else if (levelNumber > 12)
		{
			GameObject obj = Object.Instantiate(Resources.Load<GameObject>("background/backgroundIZPool"));
			obj.transform.position = new Vector3(-10f, 5f, 0f);
			obj.name = "Background";
			GameAPP.board = obj;
			obj.AddComponent<Board>().isIZ = true;
			Board.Instance.roadNum = 6;
			Board.Instance.roadType[2] = 1;
			Board.Instance.roadType[3] = 1;
			for (int i = 0; i < Board.Instance.boxType.GetLength(0); i++)
			{
				Board.Instance.boxType[i, 2] = 1;
				Board.Instance.boxType[i, 3] = 1;
			}
		}
		else
		{
			GameObject obj3 = Object.Instantiate(Resources.Load<GameObject>("background/backgroundIZE"));
			obj3.transform.position = new Vector3(-10f, 5f, 0f);
			obj3.name = "Background";
			GameAPP.board = obj3;
			obj3.AddComponent<Board>().isIZ = true;
		}
		GameAPP.theGameStatus = 0;
		var targetBoard = Board.Instance;
		if (targetBoard != null)
		{
			if (targetBoard.brainManager == null) targetBoard.brainManager = new BrainManager { board = targetBoard };
			if (targetBoard.GetComponentInChildren<IZEBrains>(true) == null
				&& (targetBoard.brainManager.brains == null || targetBoard.brainManager.brains.Count == 0))
			{
				if (targetBoard.SceneLayout != null) BrainMgr.EnsurePuzzleBrains(targetBoard);
				else targetBoard.brainManager.SetBrains();
			}
		}
		InitBoard.MountLevelHud(targetBoard, GameAPP.canvas.transform);
	}

	public static void EVEAuto(int road)
	{
		GameAPP.OnModeChanging();
		GameObject obj = Object.Instantiate(Resources.Load<GameObject>("background/backgroundIZE"));
		obj.transform.position = new Vector3(-10f, 5f, 0f);
		obj.name = "Background";
		GameAPP.board = obj;
		obj.AddComponent<Board>().isIZ = true;
		obj.GetComponent<Board>().isAutoEve = true;
		obj.GetComponent<Board>().isEveStarted = true;
		obj.GetComponent<Board>().isEveStart = true;
		GameAPP.theGameStatus = 0;
		GameObject gameObject = Resources.Load<GameObject>("ui/ingamemenu/ize/InGameUIIZE");
		GameObject obj2 = Object.Instantiate(gameObject, GameAPP.canvas.transform);
		obj2.name = gameObject.name;
		obj2.transform.GetChild(4).GetChild(0).GetComponent<EveBtn>()
			.OpenEveGame();
		EveBtn.LoadPlants();
		GameObject[] plantArray = obj.GetComponent<Board>().plantArray;
		foreach (GameObject gameObject2 in plantArray)
		{
			if (gameObject2 != null)
			{
				Plant component = gameObject2.GetComponent<Plant>();
				if (component.thePlantRow != road)
				{
					component.Die();
				}
			}
		}
		EveBtn.SetPlant();
		EveBtn.AutoGame();
	}

	public static void BackToGame(GameObject menu)
	{
		var pause = menu != null ? menu.GetComponent<PauseMenu>() : PauseMenu.Instance;
		if (pause != null)
		{
			if (pause.isActiveAndEnabled) pause.PopMenu();
			return;
		}
		if (menu != null && menu.TryGetComponent<BaseMenu>(out var baseMenu))
		{
			baseMenu.PopMenu();
			return;
		}

		if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.OpenOptions)
			GameAPP.theGameStatus = (int)GameAPP.GameStatus.OutGame;
		else if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Pause && GameAPP.board != null)
			GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
		Time.timeScale = GameAPP.gameSpeed;
		SetBoardAudioPaused(false);
		Retire(menu);
	}

	public static void EnterLoseMenu() => EnterLoseMenu(null);

	public static void EnterLoseMenu(string reason)
	{
		GameAPP.theGameStatus = (int)GameAPP.GameStatus.Pause;
		if (GameAPP.board == null || GameAPP.canvas == null) return;
		Time.timeScale = 0f;
		SetBoardAudioPaused(true);
		var field = GameAPP.board.GetComponent<Board>();
		Retire(field != null ? field.theInGameUI : null);
		var lose = ShowMenu("ui/prefabs/LoseMenu") as LoseMenu;
		if (lose != null && lose.title != null && !string.IsNullOrEmpty(reason))
			lose.title.text = reason;
		GameAPP.PlaySoundNotPause(52);
		var mouse = GameAPP.board.GetComponent<Mouse>();
		Retire(mouse != null ? mouse.theItemOnMouse : null);
	}

	public static void EnterHelpMenu() => ShowOverlay("ui/prefabs/AdvantureHelpMenu");

	public static void EnterOtherMenu() => ShowOverlay("ui/prefabs/OtherMenu");

	public static void EnterAlmanac(bool changeMusic = false)
	{
		if (changeMusic && GameAPP.board == null) GameAPP.ChangeMusic(1);
		ShowOverlay("ui/prefabs/AlmanacMenu");
	}

	public static void LookPlant()
	{
		ShowOverlay("ui/prefabs/AlmanacPlantMenu");
	}

	private static void ClearCanvas()
	{
		ClearCanvas(GameAPP.canvasUp);
		if (GameAPP.canvas != GameAPP.canvasUp) ClearCanvas(GameAPP.canvas);
	}

	private static void ClearCanvas(GameObject canvas)
	{
		if (canvas == null) return;
		var root = canvas.transform;
		for (int i = root.childCount - 1; i >= 0; i--) Retire(root.GetChild(i).gameObject);
	}

	private static void EnterStarAdventure(int number)
	{
		var level = (AdvantureLevel)number;
		if (!AdvantureConfig._levelStrategies.TryGetValue(level, out var strategy) || strategy == null)
		{
			EnterMainMenu();
			return;
		}
		var data = new StarAdventureSession(level, strategy);
		GameLevel.LevelManager.Active();
		GameLevel.LevelManager.registry.RegisterPredefinedLevel(data);
		GameAPP.theBoardType = (int)LevelType.StarAdvanture;
		GameAPP.theBoardLevel = number;
		GameAPP.theGameStatus = (int)GameAPP.GameStatus.InInterlude;
		if (!SceneFactory.TryCreateBoard(data.SceneType, out var board, out string error))
		{
			Debug.LogWarning(error);
			EnterMainMenu();
			return;
		}
		GameAPP.ChangeMusic(1);
		InitZombieList.InitZombie(GameAPP.theBoardType, number);
		var setup = board.gameObject.AddComponent<InitBoard>();
		if (!GameAPP.config.disablePreSelectInAdv) AdvantureConfig.PreSelectCard(setup);
	}

	internal static void EnterCustomTravelRound(SurvivalData checkpoint, GameObject menu = null)
	{
		GameAPP.OnModeChanging();
		ReleaseBoard();
		UIResourcesLoader.PopAll();
		ClearCanvas();
		Time.timeScale = GameAPP.gameSpeed;
		Array.Clear(GameAPP.unlocked, 0, GameAPP.unlocked.Length);
		EnterCatalogLevel(LevelType.Survival, (int)SurvivalLevel.CustomTravel, menu, checkpoint);
	}

	private static void EnterCatalogLevel(LevelType type, int level, GameObject menu = null,
		SurvivalData customTravelCheckpoint = null)
	{
		if (!GameLevel.LevelManager.TryGetLevelData(type, level, out var entry))
		{
			EnterMenuForLevelType(type, level, menu);
			return;
		}
		bool customTravel = entry is TravelLevelData;
		if (customTravel) TravelMgr.EnsureInstance().PrepareCustomTravel(customTravelCheckpoint);
		var scene = type == LevelType.Challenge ? (global::SceneType)GetSceneType((int)type, level) : entry.SceneType;
		GameAPP.theBoardType = (int)type;
		GameAPP.theBoardLevel = level;
		GameAPP.theGameStatus = (int)GameAPP.GameStatus.InInterlude;
		if (!SceneFactory.TryCreateBoard(scene, out var board, out string message))
		{
			Debug.LogWarning(message);
			EnterMenuForLevelType(type, level, menu);
			return;
		}
		if (type == LevelType.Challenge && (ChallengeLevel)level is ChallengeLevel.DrawCards or ChallengeLevel.LookStar
			or ChallengeLevel.LookNut or ChallengeLevel.ZombieBattle or ChallengeLevel.ZombieBattle2 or ChallengeLevel.IZ_ai
			or ChallengeLevel.GloveZombie or ChallengeLevel.DiamondRandom or ChallengeLevel.ElementRandom
			or ChallengeLevel.PetBattleRandom or ChallengeLevel.PVPRandom)
			ApplyBoardFlags(board, (int)type, level);
		if (type == LevelType.Survival && board.theCurrentSurvivalRound <= 0)
			board.theCurrentSurvivalRound = 1;
		if (type == LevelType.Survival && (level == 39 || level == 26))
		{
			board.isEndless = true;
			board.boardTag.isEndless = true;
		}
		if (type == LevelType.Survival && level == (int)SurvivalLevel.OriginalEndless)
			SaveMgr.LoadBoard(level);
		if (customTravel)
		{
			if (customTravelCheckpoint != null) SaveMgr.RestoreCustomTravelBoard(board, customTravelCheckpoint);
			else board.SaveCustomTravelCheckpoint(preservePrevious: false);
		}
		GameAPP.ChangeMusic(1);
		InitZombieList.InitZombie((int)type, level, type == LevelType.Survival ? board.theCurrentSurvivalRound : 0);
		board.gameObject.AddComponent<InitBoard>();
	}

	private sealed class StarAdventureSession : GameLevel.LevelData
	{
		private readonly AdvantureLevel level;

		public StarAdventureSession(AdvantureLevel level, ILevelStrategy strategy)
		{
			this.level = level;
			LevelNumber = (int)level;
			LevelType = LevelType.StarAdvanture;
			SceneType = strategy.GetSceneType();
			Name = strategy.GetLevelName();
			SpawnZombies = strategy.GetZombieTypes();
			MaxWave = strategy.GetMaxWave();
		}

		public override void OnBoardAwake(Board board)
		{
			base.OnBoardAwake(board);
			AdvantureConfig.Advanture2Setting(board, level);
		}

		public override void OnBoardStart(Board board)
		{
			board.GetComponent<AdvantureManager>()?.OnBoardStart(level);
		}
	}

	private static string GetMapName(int theLevelType, int theLevelNumber)
	{
		int sceneType = GetSceneType(theLevelType, theLevelNumber);
		string towerDefenceMap = theLevelType == (int)LevelType.Challenge ? GetTowerDefenceMap(theLevelNumber) : null;
		if (towerDefenceMap != null)
		{
			return towerDefenceMap;
		}
		switch (sceneType)
		{
		case 0:
			return "Background/background1";
		case 1:
			return "Background/background2";
		case 2:
			return "Background/background3";
		case 6:
			return "Background/SixRow/Day";
		case 7:
			return "Background/SixRow/Night";
		default:
			return "Background/background1";
		}
	}

	private static string GetTowerDefenceMap(int theLevelNumber)
	{
		switch (theLevelNumber)
		{
		case 35:
			return "Background/TowerMaps/Tower1";
		case 36:
			return "Background/TowerMaps/Tower2";
		default:
			return null;
		}
	}

	private static void ApplyBoardFlags(Board board, int levelType, int levelNumber)
	{
		if (board == null) return;
		if (levelType == (int)LevelType.Challenge)
		{
			switch ((ChallengeLevel)levelNumber)
			{
				case ChallengeLevel.Column:
					board.boardTag.isColumn = true;
					break;
				case ChallengeLevel.SeedRain:
					board.boardTag.isSeedRain = true;
					break;
				case ChallengeLevel.Indestructible:
					board.boardTag.isIndestructible = true;
					break;
				case ChallengeLevel.Mirror:
					board.boardTag.isMirror = true;
					break;
				case ChallengeLevel.FlagExchange:
				case ChallengeLevel.FlagExchange2:
					board.boardTag.isExchange = true;
					break;
				case ChallengeLevel.FlagConvey:
					board.boardTag.isConvey = true;
					break;
				case ChallengeLevel.Shooting:
				case ChallengeLevel.FlagShooting:
				case ChallengeLevel.Shooting2:
				case ChallengeLevel.FlagShooting2:
				case ChallengeLevel.Shooting3:
				case ChallengeLevel.FlagShooting3:
				case ChallengeLevel.ShootingAll:
				case ChallengeLevel.Shooting4:
				case ChallengeLevel.Shooting5:
				case ChallengeLevel.Shooting6:
				case ChallengeLevel.PlayerShooting:
				case ChallengeLevel.EndlessShooting:
				case ChallengeLevel.Shooting7:
				case ChallengeLevel.Shooting8:
					board.boardTag.isShooting = true;
					if (levelNumber == (int)ChallengeLevel.PlayerShooting)
					{
						board.boardTag.playerShooting = true;
						var shooting = board.GetComponent<PlayerShootingManager>();
						if (shooting == null) shooting = board.gameObject.AddComponent<PlayerShootingManager>();
						shooting.board = board;
					}
					break;
				case ChallengeLevel.Loon:
					board.boardTag.shooting_loon = true;
					break;
				case ChallengeLevel.LoonGame:
					board.boardTag.isLoonGame = true;
					break;
				case ChallengeLevel.SuperPresent:
				case ChallengeLevel.ImitaterRandom:
				case ChallengeLevel.ImitaterRandom2:
					board.boardTag.isSuperRandom = true;
					break;
				case ChallengeLevel.DiamondRandom:
					board.boardTag.isSuperRandom = true;
					board.boardTag.enableAllTravelPlant = true;
					board.disableSelectCard = true;
					break;
				case ChallengeLevel.PetBattleRandom:
					board.theSun = 1500;
					board.boardTag.isSuperRandom = true;
					board.boardTag.isUltimateSuperRandom = true;
					board.boardTag.disableMower = true;
					break;
				case ChallengeLevel.OppositeRandom:
					board.boardTag.isSuperRandom = true;
					board.boardTag.oppsiteBuff = true;
					break;
				case ChallengeLevel.UltimatePresent:
				case ChallengeLevel.UltimateRandom:
				case ChallengeLevel.UltimateRandom2:
				case ChallengeLevel.UltimateRandom4:
					board.boardTag.isSuperRandom = true;
					board.boardTag.isUltimateSuperRandom = true;
					break;
				case ChallengeLevel.LightShadow:
					board.boardTag.lightShadow = true;
					if (board.GetComponent<LightShadowManager>() == null)
						board.gameObject.AddComponent<LightShadowManager>();
					break;
				case ChallengeLevel.HappyRandom:
					board.boardTag.isHappyRandom = true;
					break;
				case ChallengeLevel.DrawCards:
					board.boardTag.isDrawCards = true;
					if (board.GetComponent<DrawCardManager>() == null) board.gameObject.AddComponent<DrawCardManager>();
					break;
				case ChallengeLevel.ElementRandom:
					board.boardTag.isSuperRandom = true;
					board.boardTag.enableTravelPlant = true;
					board.boardTag.isElementRandom = true;
					board.boardTag.isConvey = true;
					break;
				case ChallengeLevel.Garden1:
				case ChallengeLevel.Garden2:
				case ChallengeLevel.Garden3:
				case ChallengeLevel.Garden4:
				case ChallengeLevel.Garden5:
				case ChallengeLevel.NewGarden:
					board.boardTag.isGarden = true;
					break;
				case ChallengeLevel.Boss:
				case ChallengeLevel.SnowBoss:
				case ChallengeLevel.HorseBoss:
					board.boardTag.isBoss = true;
					if (levelNumber == (int)ChallengeLevel.SnowBoss) board.boardTag.snowBoss = true;
					if (levelNumber == (int)ChallengeLevel.HorseBoss) board.boardTag.HorseBoss = true;
					break;
				case ChallengeLevel.IZ_ai:
					board.boardTag.Iz_ai = true;
					if (board.GetComponent<IZManager>() == null) board.gameObject.AddComponent<IZManager>();
					break;
				case ChallengeLevel.TravelAll:
				{
					board.isTravel = true;
					board.boardTag.isTravel = true;
					board.boardTag.enableTravelPlant = true;
					board.boardTag.enableTravelBuff = true;
					board.boardTag.enableAllTravelPlant = true;
					var tm = TravelMgr.EnsureInstance();
					if (tm != null)
					{
						foreach (AdvBuff b in Enum.GetValues(typeof(AdvBuff)))
							if ((int)b != 11000 && !TravelMgr.IsRandomBuff(b)) tm.GetNormalBuff(b);
						foreach (UltiBuff u in Enum.GetValues(typeof(UltiBuff)).Cast<UltiBuff>().Distinct())
							tm.GetUltiBuff(u);
						foreach (TravelDebuff d in Enum.GetValues(typeof(TravelDebuff)))
							if ((int)d < 1000) tm.GetDebuff(d);
					}
					break;
				}
				case ChallengeLevel.Bejeweled:
				case ChallengeLevel.Bejeweled2:
					board.boardTag.isBejeweled = true;
					board.boardTag.disableSelectCard = true;
					if (board.GetComponent<BejeweledManager>() == null)
						board.gameObject.AddComponent<BejeweledManager>();
					break;
				case ChallengeLevel.Game2048:
					board.boardTag.is2048 = true;
					board.boardTag.disableSelectCard = true;
					board.boardTag.disableNormalSun = true;
					if (board.GetComponent<Game2048Manager>() == null)
						board.gameObject.AddComponent<Game2048Manager>();
					break;
				case ChallengeLevel.Snake:
					board.boardTag.isSnake = true;
					board.boardTag.disableSelectCard = true;
					if (board.GetComponent<SnakeManager>() == null)
						board.gameObject.AddComponent<SnakeManager>();
					break;
				case ChallengeLevel.FruitNinjia:
				case ChallengeLevel.FruitNinjia2:
				{
					board.boardTag.isFruitNinjia = true;
					bool rogue = levelNumber == (int)ChallengeLevel.FruitNinjia2;
					board.boardTag.isFruitNinjia2 = rogue;
					board.boardTag.disableSelectCard = true;
					board.boardTag.disableInInterlude = true;
					board.cardBank = false;
					board.timeUntilNextWave = 3f;
					board.config.zombieCountMultiplier = 5f;
					board.thePoints = 500f;

					var fn = board.GetComponentInChildren<FruitNinjaManager>(true);
					if (fn == null)
					{
						var ninjaPrefab = Resources.Load<GameObject>("fruitninja/NinjaManager");
						fn = ninjaPrefab != null
							? Instantiate(ninjaPrefab, board.transform, false).GetComponent<FruitNinjaManager>()
							: board.gameObject.AddComponent<FruitNinjaManager>();
					}
					fn.rogue = rogue;

					var blade = fn.GetComponentInChildren<FruitBlade>(true);
					if (blade == null)
					{
						var bladePrefab = Resources.Load<GameObject>("fruitninja/Blade");
						if (bladePrefab != null)
						{
							blade = Instantiate(bladePrefab, fn.transform, false).GetComponent<FruitBlade>();
						}
						else
						{
							var bladeGo = new GameObject("FruitBlade", typeof(BoxCollider2D), typeof(TrailRenderer));
							bladeGo.transform.SetParent(fn.transform, false);
							var col = bladeGo.GetComponent<BoxCollider2D>();
							col.isTrigger = true;
							col.size = new Vector2(0.45f, 0.45f);
							blade = bladeGo.AddComponent<FruitBlade>();
						}
					}
					if (blade != null && board.SceneLayout != null)
						blade.SetPlayBounds(board.SceneLayout.Bounds);
					break;
				}
				case ChallengeLevel.PVPRandom:
					board.boardTag.pvpRandom = true;
					board.boardTag.disableSummonZombie = true;
					break;
				case ChallengeLevel.ObsidianImp:
					board.boardTag.isObsidianImp = true;
					break;
				case ChallengeLevel.DisMix:
					board.boardTag.isDixMix = true;
					break;
				case ChallengeLevel.Single:
					board.boardTag.isSingle = true;
					break;
				case ChallengeLevel.BungiBattle:
					board.boardTag.bungiBattle = true;
					break;
				case ChallengeLevel.RandomMix:
				case ChallengeLevel.RandomMix2:
					board.boardTag.isRandomMix = levelNumber == (int)ChallengeLevel.RandomMix;
					board.boardTag.isRandomMix2 = levelNumber == (int)ChallengeLevel.RandomMix2;
					break;
				case ChallengeLevel.GloveZombie:
					board.boardTag.freeGloveZombie = true;
					board.boardTag.isConvey = true;
					board.cardBank = false;
					board.disableSelectCard = true;
					break;
				case ChallengeLevel.HammerZombie:
				case ChallengeLevel.HammerZombie2:
					board.boardTag.isHammerZombie = true;
					break;
				case ChallengeLevel.FastZombie:
					board.boardTag.fastZombie = true;
					break;
				case ChallengeLevel.HugeGravity:
					board.boardTag.isHugeGravity = true;
					break;
				case ChallengeLevel.FlagGame:
					board.boardTag.isFlagGame = true;
					break;
				case ChallengeLevel.LookStar:
				case ChallengeLevel.LookNut:
				case ChallengeLevel.LookFume:
					board.boardTag.isLookStar = true;
					var pattern = board.GetComponent<LookingStar>() ?? board.gameObject.AddComponent<LookingStar>();
					pattern.level = (ChallengeLevel)levelNumber;
					break;
				case ChallengeLevel.SeriousSquash2:
					board.boardTag.isSquash = true;
					break;
				case ChallengeLevel.ZombieBattle:
				case ChallengeLevel.ZombieBattle2:
					board.boardTag.zombieBattle = true;
					if (board.GetComponent<ZombieBattleManager>() == null) board.gameObject.AddComponent<ZombieBattleManager>();
					break;
				case ChallengeLevel.TreasureMiner:
					board.boardTag.isTreasure = true;
					break;
			}
		}
		else if (levelType == (int)LevelType.Survival)
		{
			switch ((SurvivalLevel)levelNumber)
			{
				case SurvivalLevel.EndlessSuperRandom:
					board.boardTag.isSuperRandom = true;
					board.isEndless = true;
					board.boardTag.isEndless = true;
					break;
				case SurvivalLevel.UltimateEndless:
					board.boardTag.ultimateEndless = true;
					board.isEndless = true;
					board.boardTag.isEndless = true;
					break;
			}
		}
	}

	public static int GetSceneType(int theLevelType, int theLevelNumber, int sceneType = -1)
	{
		var board = Board.Instance;
		if (board != null && board.isTravel && theLevelType == GameAPP.theBoardType && theLevelNumber == GameAPP.theBoardLevel)
		{
			if (sceneType != -1) return sceneType;
			if (board.SceneLayout != null) return (int)board.SceneLayout.Type;
		}
		if (theLevelType == (int)LevelType.Challenge && theLevelNumber is 50 or 56 or 81 or 83 or 97 or 138)
			return (int)global::SceneType.SuperDay;
		if (theLevelType == (int)LevelType.Survival && theLevelNumber == (int)SurvivalLevel.EndlessSuperRandom)
			return (int)global::SceneType.Day_6;
		if (GameLevel.LevelManager.TryGetLevelData((LevelType)theLevelType, theLevelNumber, out var ld) && ld != null)
		{
			return (int)ld.SceneType;
		}
		switch (theLevelType)
		{
		case 0:
			switch (theLevelNumber)
			{
			case 10:
			case 11:
			case 12:
			case 13:
			case 14:
			case 15:
			case 16:
			case 17:
			case 18:
				return 1;
			case 19:
			case 20:
			case 21:
			case 22:
			case 23:
			case 24:
			case 25:
			case 26:
			case 27:
				return 2;
			case 28:
			case 29:
			case 30:
			case 31:
			case 32:
			case 33:
			case 34:
			case 35:
			case 36:
				return (int)global::SceneType.NightPool;
			case 37:
			case 38:
			case 39:
			case 40:
			case 41:
			case 42:
			case 43:
			case 44:
			case 45:
				return (int)global::SceneType.Roof;
			default:
				return 0;
			}
		case 1:
			switch (theLevelNumber)
			{
			case 3:
			case 4:
			case 18:
			case 19:
			case 20:
			case 21:
			case 22:
			case 23:
			case 24:
			case 25:
			case 26:
			case 27:
			case 28:
			case 29:
			case 82:
				return 1;
			case 36:
			case (int)ChallengeLevel.BrickBall:
			case (int)ChallengeLevel.BrickEndless:
				return (int)global::SceneType.Night_6;
			case (int)ChallengeLevel.BrickBall2:
				return (int)global::SceneType.MidMap;
			case (int)ChallengeLevel.BilliardBall:
			case (int)ChallengeLevel.BilliardBall2:
				return (int)global::SceneType.BilliardBallDay;
			case (int)ChallengeLevel.BilliardBall3:
				return (int)global::SceneType.BilliardBallMidDay;
			case 5:
			case 6:
			case 32:
			case 33:
			case 34:
			case 149:
				return 2;
			case 38:
			case 39:
				return 6;
			case 57:
			case 74:
			case 75:
				return (int)global::SceneType.NightPool;
			case 87:
			case 99:
				return (int)global::SceneType.Roof;
			case 128:
			case 144:
				return (int)global::SceneType.Snow;
			case 137:
				return (int)global::SceneType.River;
			case 160:
				return (int)global::SceneType.LavaBeach;
			case 171:
				return (int)global::SceneType.LavaPool;
			case 172:
				return (int)global::SceneType.PVPRandom;
			case 47:
			case 88:
			case 105:
				return (int)global::SceneType.SuperDay;
			case 49:
				return (int)global::SceneType.SuperPool;
			case 40:
			case 41:
			case 72:
			case 73:
			case 84:
			case 85:
			case 113:
			case 121:
			case 130:
			case 145:
			case 159:
			case 170:
				return (int)global::SceneType.ShootingDay;
			case 148:
				return (int)global::SceneType.LongMap;
			default:
				return 0;
			}
		case 3:
			switch (theLevelNumber)
			{
			case 2:
			case 5:
			case 18:
				return 1;
			case 3:
			case 6:
			case 7:
			case 22:
			case 33:
				return 2;
			case 9:
			case 10:
			case 19:
				return (int)global::SceneType.NightPool;
			case 13:
			case 14:
			case 20:
				return (int)global::SceneType.Roof;
			case 23:
				return (int)global::SceneType.Snow;
			case 27:
				return (int)global::SceneType.ReversalPool;
			case 28:
				return (int)global::SceneType.BigPool;
			case 29:
				return (int)global::SceneType.Roof_Pool;
			case 8:
			case 12:
			case 16:
			case 21:
			case 24:
			case 25:
			case 26:
			case 34:
			case 35:
			case 36:
			case 37:
			case 38:
				if (Board.Instance != null)
					return (int)MapData_cs.GetTravelSceneType(Mathf.Max(1, Board.Instance.theCurrentSurvivalRound));
				return 6;
			default:
				return 0;
			}
		default:
			return 0;
		}
	}
}

public partial class InitBoard
{
	private GameObject checkedEndlessHud;

	internal bool CanOpenCardBank(Board owner) => owner != null && board == owner && !owner.isIZ && CheckIfOptionalCard();

	internal void TryAutoEnterEndless(Board owner)
	{
		if (owner != Board.Instance || !CanOpenCardBank(owner) || !(owner.isEndless || owner.boardTag.isEndless)
			|| theInGameUI == null || theInGameUI == checkedEndlessHud || !IsInvoking(nameof(StartMoveRight))
			|| !theInGameUI.TryGetComponent<InGameUIMgr>(out var hud)) return;
		checkedEndlessHud = theInGameUI;

		var saved = SaveInfo.Instance?.GetSurvivalData(GameAPP.theBoardLevel)?.cardOnBank;
		if (saved?.Count > 0)
		{
			var deck = new List<GameAPP.LastCards>(saved.Count);
			foreach (var type in saved) deck.Add(new GameAPP.LastCards { theSeedType = (int)type });
			hud.RestoreEndlessDeck(deck);
		}
		else if (owner.theCurrentSurvivalRound > 1)
		{
			hud.RestoreEndlessDeck(GameAPP.lastCards);
		}
		else return;

		hud.RememberSelectedDeck();
		CancelInvoke(nameof(StartMoveRight));
		StartMoveLeft();
	}
}
