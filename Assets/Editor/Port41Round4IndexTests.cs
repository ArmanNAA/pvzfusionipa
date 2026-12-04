using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

internal static class Port41Round4IndexTests
{
	internal static void Run()
	{
		var manifest = Port41ContentBootstrap.GetLoadedManifest();
		var registered = EvolutionCardIndex.GetRegisteredIds();
		Require(manifest != null && manifest.plants.Count >= 110, "E8 requires the three merged plant batches.");
		var names = new HashSet<string>();
		foreach (var plant in manifest.plants)
		{
			int id = plant.seedType;
			Require(registered.BinarySearch(id) >= 0 && EvolutionCardIndex.IsRegistered(id), $"Missing index entry {id}.");
			Require(AlmanacMgr.TryGetPlantInfo(id, out var text) && !string.IsNullOrWhiteSpace(text.name)
				&& !string.IsNullOrWhiteSpace(AlmanacMgr.GetDisplayDescription(text)), $"Missing almanac data for {id}.");
			Require(AlmanacMgr.GetPlantName(id) == plant.nameZh, $"Incorrect index label for {id}.");
			bool selectable = CardUI.TryGetEvolutionStats(id, out int price, out float cooldown);
			Require(plant.cd > 0f
				? selectable && price == plant.cost && Mathf.Approximately(cooldown, PlantData.plantData[id].coolDownTime)
				: !selectable && TypeConfiguration.HasPlantCategory(id, PlantCategory.CursePlants),
				$"Unavailable or mismatched selection card {id}.");
			names.Add(text.name);
		}

		var eventHost = new GameObject("E8 pointer", typeof(EventSystem));
		var pointer = new PointerEventData(eventHost.GetComponent<EventSystem>()) { pointerId = 1 };
		try
		{
			TestAlmanac(names, registered.Count, pointer);
			TestDrawer(pointer);
		}
		finally
		{
			Object.DestroyImmediate(eventHost);
		}
		Debug.Log($"[E8 INDEX PASS] {manifest.plants.Count} indexed plants with names, descriptions and card stats; actual almanac scroll, detail and seed-bank selection verified.");
	}

	private static void TestAlmanac(HashSet<string> names, int registeredCount, PointerEventData pointer)
	{
		var priorCanvas = GameAPP.canvasUp;
		var screen = new GameObject("E8 almanac canvas", typeof(RectTransform), typeof(Canvas));
		GameAPP.canvasUp = screen;
		var book = Object.Instantiate(Resources.Load<GameObject>("UI/Almanac/AlmanacPlant"));
		EvolutionCardPanel panel = null;
		try
		{
			var controller = book.GetComponent<AlmanacPlantCtrl>();
			Call(controller, "Start");
			controller.AttachEvolutionIndex();
			var entry = screen.GetComponentInChildren<EvolutionEntryButton>();
			Require(entry != null, "The explicitly attached almanac index has no entry.");
			entry.onClick.Invoke();
			panel = Object.FindObjectOfType<EvolutionCardPanel>();
			Require(panel != null, "Almanac index did not open.");
			Canvas.ForceUpdateCanvases();
			var scroll = panel.GetComponentInChildren<ScrollRect>();
			var seen = new HashSet<string>();
			for (int step = 0; step <= registeredCount; step++)
			{
				scroll.verticalNormalizedPosition = 1f - (float)step / registeredCount;
				scroll.onValueChanged.Invoke(scroll.normalizedPosition);
				foreach (var tile in panel.GetComponentsInChildren<EvolutionCardTile>())
					seen.Add(tile.GetComponentInChildren<TMP_Text>().text);
			}
			Require(names.IsSubsetOf(seen), "Some registered plant labels could not be reached by scrolling the real almanac.");
			scroll.verticalNormalizedPosition = 1;
			scroll.onValueChanged.Invoke(scroll.normalizedPosition);
			ClickNamedCard(panel, "海蘑菇", pointer);
			Require(controller.plantSelected == 19 && controller.transform.Find("CardBank") != null,
				"Sea-shroom almanac card did not open its display.");
		}
		finally
		{
			if (panel != null) panel.Close();
			Object.DestroyImmediate(screen);
			Object.DestroyImmediate(book);
			GameAPP.canvasUp = priorCanvas;
		}
	}

	private static void TestDrawer(PointerEventData pointer)
	{
		int previousStatus = GameAPP.theGameStatus, previousBoardType = GameAPP.theBoardType;
		bool previousDevMode = GameAPP.developerMode;
		var screen = new GameObject("E8 selection canvas", typeof(RectTransform), typeof(Canvas));
		var view = Object.Instantiate(Resources.Load<GameObject>("UI/InGameMenu/InGameUIFHD"), screen.transform, false);
		EvolutionCardPanel panel = null;
		try
		{
			GameAPP.theGameStatus = 3;
			GameAPP.theBoardType = 0;
			GameAPP.developerMode = false;
			var deck = view.GetComponent<InGameUIMgr>();
			panel = EvolutionCardPanel.Open(screen.transform, "选卡", new[] { "可选", "全部" },
				filter => EvolutionCardIndex.GetRegisteredIds().FindAll(id => filter != 0
					|| (EvolutionCardIndex.IsUnlocked(id) && CardUI.TryGetEvolutionStats(id, out _, out _))),
				AlmanacMgr.GetPlantName, id =>
				{
					if (deck.TrySelectEvolutionCard(id)) panel.Close();
				});
			Require(panel != null && EvolutionCardPanel.IsOpen, "Standalone card selection panel did not open.");
			Canvas.ForceUpdateCanvases();
			ClickNamedCard(panel, "海蘑菇", pointer);
			Require(!EvolutionCardPanel.IsOpen && deck.cardOnBank[0] != null, "Tapping the Batch-3 packet did not populate the seed bank.");
			var card = deck.cardOnBank[0].GetComponent<CardUI>();
			Require(card.isSelected && card.theSeedType == 19 && card.theSeedCost == PlantData.plantData[19].cardPrice
				&& Mathf.Approximately(card.fullCD, PlantData.plantData[19].coolDownTime)
				&& card.transform.parent == deck.seed[0].transform, "Batch-3 packet lost its slot or stats.");
			deck.RemoveCardFromBank(card.gameObject);
			Require(deck.cardOnBank[0] == null, "Batch-3 packet did not leave its slot.");
		}
		finally
		{
			if (panel != null) panel.Close();
			Object.DestroyImmediate(screen);
			GameAPP.theGameStatus = previousStatus;
			GameAPP.theBoardType = previousBoardType;
			GameAPP.developerMode = previousDevMode;
		}
	}

	private static void ClickNamedCard(EvolutionCardPanel panel, string name, PointerEventData pointer)
	{
		var tile = panel.GetComponentsInChildren<EvolutionCardTile>()
			.FirstOrDefault(t => t.GetComponentInChildren<TMP_Text>().text.Split('\n')[0] == name);
		Require(tile != null, "Expected a visible tile for " + name);
		pointer.position = new Vector2(120, 80);
		tile.OnPointerDown(pointer);
		tile.OnPointerUp(pointer);
		tile.OnPointerClick(pointer);
	}

	private static void Call(MonoBehaviour component, string method)
	{
		var callback = component.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
		Require(callback != null, "Missing UI entry point " + method);
		callback.Invoke(component, null);
	}
}
