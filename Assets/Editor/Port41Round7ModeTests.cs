using System;
using System.Collections;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round7ModeTests
{
	public static void Run()
	{
		EvolutionModeDirector.ResetForTests();
		try
		{
			Require(!EvolutionModeDirector.ExtendedWavesEnabled && !EvolutionFogSystem.IsFogEnabled
				&& !EvolutionSnowSystem.IsSnowEnvironmentActive && !EvolutionModeDirector.UltimateFusionUnlocked
				&& EvolutionModeDirector.OdysseyAttackMultiplier == 1f
				&& EvolutionModeDirector.ApplyRewardBoost(25) == 25, "E11 default modes must leave the standard lawn alone.");
			EvolutionModeDirector.SetOdysseyRewardBoost(true);
			Require(EvolutionModeDirector.ApplyRewardBoost(25) == 37
				&& EvolutionModeDirector.ApplyRewardBoost(int.MaxValue) == int.MaxValue
				&& EvolutionModeDirector.ApplyRewardBoost(-20) == -20, "E11 reward boost must round and saturate safely.");
			EvolutionModeDirector.SetUltimateFusionUnlocked(true);
			Require(!EvolutionModeDirector.GrantsUltimateFusion(899) && EvolutionModeDirector.GrantsUltimateFusion(900)
				&& EvolutionModeDirector.GrantsUltimateFusion(999) && !EvolutionModeDirector.GrantsUltimateFusion(1000),
				"E11 temporary unlock is limited to ultimate recipes.");
		}
		finally
		{
			EvolutionModeDirector.ResetForTests();
		}
		Debug.Log("[E11 MODE EDIT PASS] Default modes, rounded and saturated rewards, and scoped ultimate unlock verified.");
	}

	public static IEnumerator RunLive()
	{
		const int ultimateId = 901;
		using (var fixture = new Fixture(ultimateId))
		{
			yield return null;
			Canvas.ForceUpdateCanvases();
			var controls = fixture.Canvas.transform.Find("EvolutionModeControls");
			Require(controls != null && controls.gameObject.activeInHierarchy, "E11 authored selection HUD has no mode entry.");
			var entry = controls.Find("演进模式").GetComponent<Button>();
			var drawer = (RectTransform)controls.Find("EvolutionModeDrawer");
			int mask = Camera.main.eventMask;
			Require(!drawer.gameObject.activeSelf && !EvolutionModePanel.IsOpen, "E11 mode drawer must start collapsed.");
			entry.onClick.Invoke();
			Canvas.ForceUpdateCanvases();
			Require(drawer.gameObject.activeInHierarchy && EvolutionModePanel.IsOpen
				&& EvolutionCardPanel.BlocksLegacyPointer && Camera.main.eventMask == 0,
				"E11 mode entry must open a drawer and block clicks through to the lawn.");
			var safeArea = new GameObject("E11 reference SafeArea", typeof(RectTransform));
			safeArea.transform.SetParent(controls, false);
			var safeRect = (RectTransform)safeArea.transform;
			safeRect.anchorMin = Vector2.zero;
			safeRect.anchorMax = Vector2.one;
			IOSDisplayAdapter.ApplySafeArea(safeRect);
			Require(drawer.rect.width > 0f && drawer.rect.height > 0f
				&& drawer.anchorMin == safeRect.anchorMax && drawer.anchorMax == safeRect.anchorMax
				&& drawer.anchoredPosition.x < 0f && drawer.anchoredPosition.y < 0f,
				"E11 mode drawer must be inside the safe corner with usable dimensions.");

			Click(drawer, "SpeedBoost");
			Click(drawer, "RewardBoost");
			Click(drawer, "UltimateFusion");
			Click(drawer, "Fog");
			var shooter = fixture.AddShooter();
			shooter.thePlantSpeed = .93f;
			Click(drawer, "Snow");
			Click(drawer, "ExtendedWaves");
			Require(EvolutionModeDirector.OdysseySpeedBoostEnabled && EvolutionModeDirector.OdysseyRewardBoostEnabled
				&& EvolutionFogSystem.IsFogEnabled && EvolutionSnowSystem.IsSnowEnvironmentActive
				&& EvolutionModeDirector.ExtendedWavesEnabled, "E11 tapping mode controls did not change live settings.");
			Require(EvolutionCardIndex.IsUnlocked(ultimateId) && !GameAPP.unlockMixPlant[ultimateId],
				"E11 ultimate unlock must grant access without modifying saved progression.");
			var limitMethod = typeof(CreatePlant).GetMethod("LimTravel", BindingFlags.Instance | BindingFlags.NonPublic);
			Require(!(bool)limitMethod.Invoke(fixture.Board.GetComponent<CreatePlant>(), new object[] { ultimateId }),
				"E11 temporary unlock did not remove the actual fusion gate.");
			string weather = drawer.Find("EnvironmentStatus").GetComponent<TextMeshProUGUI>().text;
			Require(weather.Contains("浓雾生效") && weather.Contains("极寒"), "E11 the drawer must expose live fog and snow status.");

			GameAPP.theGameStatus = 0;
			shooter.thePlantAttackCountDown = 10f;
			yield return null;
			float elapsed = 10f - shooter.thePlantAttackCountDown;
			Require(elapsed > 0f && Mathf.Abs(elapsed - 1.25f * Time.deltaTime) < .002f,
				$"E11 the real shooter must advance its attack clock faster while enabled. Observed {elapsed:F4}s.");

			EvolutionFogSystem.ClearFogTemporarily(30f);
			EvolutionSnowSystem.Tick(32f);
			float end = Time.realtimeSinceStartup + 2f;
			do
			{
				yield return null;
				weather = drawer.Find("EnvironmentStatus").GetComponent<TextMeshProUGUI>().text;
			}
			while (Time.realtimeSinceStartup < end && (!weather.Contains("清雾 30s") || !weather.Contains("积霜 1")));
			Require(weather.Contains("清雾 30s") && weather.Contains("积霜 1"),
				$"E11 the drawer must refresh temporary clearing and frost counts. Observed {weather}.");
			Require(shooter.thePlantSpeed == .5f, "E11 the non-snow shooter should have accumulated frost.");
			Click(drawer, "Snow");
			Require(!EvolutionSnowSystem.IsSnowEnvironmentActive && EvolutionSnowSystem.GetFrostLevel(shooter) == 0f
				&& shooter.thePlantSpeed == .93f, "E11 switching snow off must restore the plant's original speed.");

			EvolutionEconomy.AddMoney(100);
			Require(EvolutionEconomy.GetMoney() == 150, "E11 actual wallet deposits must apply the enabled reward boost.");
			var sun = fixture.AddSun();
			yield return null;
			yield return null;
			Require(sun == null && fixture.Board.theSun == 137, "E11 actual sun pickup must receive the enabled bonus.");

			Click(drawer, "UltimateFusion");
			Require(!EvolutionCardIndex.IsUnlocked(ultimateId), "E11 disabling the temporary unlock must restore progression.");
			entry.onClick.Invoke();
			Require(!EvolutionModePanel.IsOpen && !drawer.gameObject.activeSelf && Camera.main.eventMask == mask,
				"E11 collapsing the drawer must restore event handling.");
			Require(EvolutionModeDirector.ExtendedWavesEnabled, "E11 collapsing the drawer must keep the mode active.");
			typeof(GameAPP).GetMethod("OnModeChanging", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
			Require(!EvolutionModeDirector.OdysseySpeedBoostEnabled && !EvolutionModeDirector.OdysseyRewardBoostEnabled
				&& !EvolutionModeDirector.ExtendedWavesEnabled && !EvolutionFogSystem.IsFogEnabled,
				"E11 leaving the lawn must restore defaults.");
		}
		Debug.Log("[E11 MODE LIVE PASS] Authored HUD, SafeArea, input routing, all switches, shooter speed, wallet and sun rewards, ultimate fusion, weather status and lifecycle verified.");
	}

	private static void Click(Transform drawer, string option)
	{
		var button = drawer.Find(option).GetComponent<Button>();
		Require(button != null && button.IsInteractable(), $"E11 missing mode control {option}.");
		button.onClick.Invoke();
	}

	private sealed class Fixture : IDisposable
	{
		private readonly GameObject root = new GameObject("E11 mode tests");
		private readonly Board oldBoard = global::Board.Instance;
		private readonly GameObject oldBoardObject = GameAPP.board;
		private readonly InGameUIMgr oldHud = InGameUIMgr.Instance;
		private readonly Mouse oldMouse = Mouse.Instance;
		private readonly int oldGameStatus = GameAPP.theGameStatus;
		private readonly int oldBoardType = GameAPP.theBoardType;
		private readonly int oldBoardLevel = GameAPP.theBoardLevel;
		private readonly bool oldDeveloperMode = GameAPP.developerMode;
		private readonly int ultimateId;
		private readonly bool oldUnlocked;

		public readonly Board Board;
		public readonly Canvas Canvas;

		public Fixture(int ultimateId)
		{
			this.ultimateId = ultimateId;
			oldUnlocked = GameAPP.unlockMixPlant[ultimateId];
			EvolutionModeDirector.ResetForTests();
			EvolutionEconomy.ResetForTests();
			GameAPP.unlockMixPlant[ultimateId] = false;
			GameAPP.developerMode = false;
			GameAPP.theBoardType = 0;
			GameAPP.theBoardLevel = 1;
			GameAPP.theGameStatus = 3;
			var map = MakeObject("Dormant board");
			map.SetActive(false);
			Board = global::Board.Instance = map.AddComponent<Board>();
			Board.theSun = 100;
			GameAPP.board = map;
			Mouse.Instance = map.AddComponent<Mouse>();
			map.AddComponent<CreatePlant>();
			var ui = new GameObject("E11 HUD Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
				typeof(GraphicRaycaster));
			ui.transform.SetParent(root.transform, false);
			ui.SetActive(false);
			Canvas = ui.GetComponent<Canvas>();
			Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			var scaler = ui.GetComponent<CanvasScaler>();
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(1920, 1080);
			var hud = Object.Instantiate(Resources.Load<GameObject>("UI/InGameMenu/InGameUIFHD"), ui.transform, false);
			foreach (Transform child in hud.transform)
				child.gameObject.SetActive(false);
			ui.SetActive(true);
			EvolutionModePanel.Attach(Canvas);
		}

		public Shooter AddShooter()
		{
			var unit = Object.Instantiate(GameAPP.plantPrefab[0], root.transform);
			var shooter = unit.GetComponent<Shooter>();
			Require(shooter != null, "E11 real pea shooter prefab is unavailable.");
			shooter.board = Board;
			shooter.thePlantType = 0;
			Board.plantArray[0] = unit;
			return shooter;
		}

		public Coin AddSun()
		{
			MakeObject("SunPosition");
			var sun = MakeObject("E11 sun pickup");
			sun.transform.localScale = Vector3.one * .1f;
			var coin = sun.AddComponent<Coin>();
			coin.sunPrice = 25;
			coin.theMoveType = 1;
			Board.coinArray[0] = sun;
			return coin;
		}

		private GameObject MakeObject(string name)
		{
			var child = new GameObject(name);
			child.transform.SetParent(root.transform, false);
			return child;
		}

		public void Dispose()
		{
			root.SetActive(false);
			Object.DestroyImmediate(root);
			EvolutionEconomy.EndTests();
			EvolutionModeDirector.ResetForTests();
			global::Board.Instance = oldBoard;
			GameAPP.board = oldBoardObject;
			InGameUIMgr.Instance = oldHud;
			Mouse.Instance = oldMouse;
			GameAPP.theGameStatus = oldGameStatus;
			GameAPP.theBoardType = oldBoardType;
			GameAPP.theBoardLevel = oldBoardLevel;
			GameAPP.developerMode = oldDeveloperMode;
			GameAPP.unlockMixPlant[ultimateId] = oldUnlocked;
		}
	}
}
