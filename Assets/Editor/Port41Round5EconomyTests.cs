using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

internal static class Port41Round5EconomyTests
{
	private const string WalletKey = "PvZFusion.Evolution.Wallet.Coins.v1";
	private const string TestKey = WalletKey + ".Test";

	internal static void Run()
	{
		bool liveWalletExisted = PlayerPrefs.HasKey(WalletKey);
		int liveMoney = PlayerPrefs.GetInt(WalletKey);
		var changes = new List<int>();
		EvolutionEconomy.ResetForTests();
		EvolutionEconomy.OnMoneyChanged += changes.Add;
		try
		{
			Require(EvolutionEconomy.GetMoney() == 0, "E9 wallet reset failed.");
			EvolutionEconomy.AddMoney(100);
			Require(EvolutionEconomy.TrySpendMoney(30) && EvolutionEconomy.GetMoney() == 70, "E9 spend failed.");
			Require(!EvolutionEconomy.TrySpendMoney(100) && EvolutionEconomy.GetMoney() == 70, "E9 overdraft.");
			EvolutionEconomy.AddMoney(0);
			EvolutionEconomy.AddMoney(-1);
			Require(!EvolutionEconomy.TrySpendMoney(0) && !EvolutionEconomy.TrySpendMoney(-1), "E9 invalid debit.");
			Require(PlayerPrefs.GetInt(TestKey) == 70, "E9 successful transactions did not persist.");
			EvolutionEconomy.AddMoney(int.MaxValue);
			EvolutionEconomy.AddMoney(1);
			Require(EvolutionEconomy.GetMoney() == int.MaxValue, "E9 credit overflow.");
			Require(changes.SequenceEqual(new[] { 100, 70, int.MaxValue }), "E9 incorrect balance change notifications.");

			PlayerPrefs.SetInt(TestKey, 23);
			PlayerPrefs.Save();
			Require(EvolutionEconomy.GetMoney() == 23, "E9 balance was not reread from persistent storage.");
			TestHud();
		}
		finally
		{
			EvolutionEconomy.OnMoneyChanged -= changes.Add;
			EvolutionEconomy.EndTests();
		}

		Require(PlayerPrefs.HasKey(WalletKey) == liveWalletExisted && PlayerPrefs.GetInt(WalletKey) == liveMoney
			&& !PlayerPrefs.HasKey(TestKey), "E9 test preferences leaked.");
		Debug.Log("[E9 ECONOMY PASS] Credit, spend, overflow, preference reread, events and authored HUD lifecycle verified.");
	}

	internal static IEnumerator RunLive()
	{
		var oldHud = InGameUIMgr.Instance;
		var oldBoard = GameAPP.board;
		var oldBoardInstance = Board.Instance;
		int oldStatus = GameAPP.theGameStatus;
		var boardObject = new GameObject("E9 wallet board");
		boardObject.SetActive(false);
		var screen = new GameObject("E9 live wallet canvas", typeof(RectTransform), typeof(Canvas));
		screen.SetActive(false);
		screen.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
		EvolutionEconomy.ResetForTests();
		try
		{
			var board = boardObject.AddComponent<Board>();
			board.theSun = 91;
			// The inactive fixture skips Board.Awake, which normally publishes this singleton.
			Board.Instance = board;
			GameAPP.board = boardObject;
			GameAPP.theGameStatus = 0;
			var prefab = Resources.Load<GameObject>("UI/InGameMenu/InGameUIFHD");
			var hud = Object.Instantiate(prefab, screen.transform, false).GetComponent<InGameUIMgr>();
			// Keep the prefab's serialized controls and font, but isolate their unrelated gameplay callbacks.
			foreach (Transform control in hud.transform)
				control.gameObject.SetActive(false);
			screen.SetActive(true);
			yield return null;
			Require(hud.sun.text == "91" && screen.transform.Find("EvolutionMoney") == null,
				"E9 real HUD must process sunshine separately from the empty wallet.");

			Require(TMP_Settings.defaultFontAsset != null && TMP_Settings.defaultSpriteAsset != null,
				"E9 HUD default font and sprite references must resolve when the first label wakes.");
			EvolutionEconomy.AddMoney(100);
			var label = screen.transform.Find("EvolutionMoney")?.GetComponent<TextMeshProUGUI>();
			Require(label != null && label.isActiveAndEnabled, "E9 credit did not activate the wallet label.");
			Require(label.text == "金币 100", $"E9 unexpected live wallet text '{label.text}'.");
			Require(!label.raycastTarget, "E9 newly activated wallet captured pointer events.");
			Require(label.font != null && label.font.material != null, $"E9 wallet font/material missing. HUD font={hud.sun.font}, wallet font={label.font}.");
			Canvas.ForceUpdateCanvases();
			label.ForceMeshUpdate();
			var bounds = label.rectTransform.rect;
			Require(bounds.width > 0 && bounds.height > 0 && !label.isTextOverflowing
				&& label.textInfo.characterCount == label.text.Length
				&& label.textInfo.characterInfo.Take(label.text.Length).Count(c => c.isVisible) == 5,
				"E9 wallet label has no drawable room or missing visible glyphs.");
			hud.enabled = false;
			Require(!label.gameObject.activeSelf && EvolutionEconomy.TrySpendMoney(30)
				&& label.text == "金币 100", "E9 inactive HUD received a debit.");
			hud.enabled = true;
			Require(label.isActiveAndEnabled && label.text == "金币 70", "E9 re-enabled HUD missed its balance.");
			Require(EvolutionEconomy.TrySpendMoney(70) && !label.gameObject.activeSelf,
				"E9 zero balance stayed visible in PlayMode.");
			Debug.Log("[E9 ECONOMY LIVE PASS] Authored HUD showed the wallet independently of sun, rendered five glyphs, and tracked enable, disable, debit and zero balance.");
		}
		finally
		{
			screen.SetActive(false);
			Object.DestroyImmediate(screen);
			Object.DestroyImmediate(boardObject);
			GameAPP.board = oldBoard;
			Board.Instance = oldBoardInstance;
			GameAPP.theGameStatus = oldStatus;
			InGameUIMgr.Instance = oldHud;
			EvolutionEconomy.EndTests();
		}
	}

	private static void TestHud()
	{
		var savedInstance = InGameUIMgr.Instance;
		var screen = new GameObject("E9 wallet canvas", typeof(RectTransform), typeof(Canvas));
		screen.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
		var hudPrefab = Resources.Load<GameObject>("UI/InGameMenu/InGameUIFHD");
		Require(hudPrefab != null, "E9 missing authored in-game HUD.");
		InGameUIMgr hud = null;
		try
		{
			hud = Object.Instantiate(hudPrefab, screen.transform, false).GetComponent<InGameUIMgr>();
			Require(hud != null && hud.sun != null, "E9 HUD missing sun text.");
			// Unity does not dispatch game MonoBehaviour callbacks consistently in Edit Mode.
			Call(hud, "OnDisable");
			Call(hud, "OnEnable");
			Transform labelNode = screen.transform.Find("EvolutionMoney");
			Require(labelNode != null, "E9 HUD did not display the persisted balance on enable.");
			var label = labelNode.GetComponent<TextMeshProUGUI>();
			Require(label.text == "金币 23" && label.gameObject.activeSelf, $"E9 wrong wallet text '{label.text}' or inactive label.");
			Require(!label.raycastTarget, "E9 edit-mode wallet captured pointer events.");
			Require(label.font != null && label.font.material != null, $"E9 wallet font/material missing. HUD font={hud.sun.font}, wallet font={label.font}.");
			var sunFont = hud.sun.font;
			var expectedFont = sunFont != null && sunFont.material != null && sunFont.HasCharacters("金币 ")
				? sunFont : TMP_Settings.defaultFontAsset;
			Require(label.font == expectedFont, $"E9 expected {expectedFont}, got wallet font {label.font}.");
			Require(label.rectTransform.pivot == Vector2.one && label.rectTransform.anchoredPosition.y < 0,
				"E9 wallet did not use the inset HUD corner.");
			EvolutionEconomy.AddMoney(7);
			Require(label.text == "金币 30", "E9 HUD did not react to currency events.");
			Call(hud, "OnDisable");
			EvolutionEconomy.AddMoney(11);
			Require(!label.gameObject.activeSelf && label.text == "金币 30", "E9 disabled HUD stayed subscribed.");
			Call(hud, "OnEnable");
			Require(label.gameObject.activeSelf && label.text == "金币 41", "E9 HUD did not catch up on enable.");
			Require(EvolutionEconomy.TrySpendMoney(41) && !label.gameObject.activeSelf, "E9 empty HUD remained visible.");
		}
		finally
		{
			if (hud != null)
			{
				Call(hud, "OnDisable");
				Call(hud, "OnDestroy");
			}
			Object.DestroyImmediate(screen);
			InGameUIMgr.Instance = savedInstance;
		}
	}

	private static void Call(InGameUIMgr hud, string name)
	{
		typeof(InGameUIMgr).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(hud, null);
	}
}
