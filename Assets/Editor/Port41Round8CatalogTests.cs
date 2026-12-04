using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round8CatalogTests
{
	private static readonly int[] FlagshipPlants = { 4000, 4001, 5000, 5004, 5005, 5008 };
	private static readonly int[] FlagshipZombies = { 247, 254, 260, 261, 262, 336, 339 };
	private static readonly FieldInfo TileIdField = typeof(EvolutionCardTile).GetField("seedType",
		BindingFlags.Instance | BindingFlags.NonPublic);
	private const string ZombieIndexTitle = "僵尸与玩法图鉴";

	[Serializable]
	private sealed class ZombieText
	{
		public List<EvolutionZombieIndex.ZombieInfo> zombies;
	}

	public static void Run()
	{
		Port41Manifest manifest = Port41ContentBootstrap.GetLoadedManifest();
		Require(manifest != null, "E12 full manifest is unavailable.");
		RequireCount(manifest.plants.Select(plant => plant.seedType), 653, "evolution plants");
		RequireCount(manifest.bullets.Select(bullet => bullet.bulletType), 231, "evolution bullets");
		RequireCount(manifest.zombies.Select(zombie => zombie.zombieType), 203, "evolution zombies");
		int activeRecipes = manifest.recipes.Count(recipe => recipe.result != 0
			&& MixData.data[recipe.left, recipe.right] == recipe.result);
		Require(activeRecipes == 970, $"E12 expected 970 active recipes, received {activeRecipes}.");

		AlmanacMgr.PlantData plantText = ReadText<AlmanacMgr.PlantData>("Port41Data/LawnStrings_Port41");
		ZombieText zombieText = ReadText<ZombieText>("Port41Data/ZombieStrings_Port41");
		RequireCount(plantText.plants.Select(plant => plant.seedType), 762, "plant almanac entries");
		RequireCount(zombieText.zombies.Select(zombie => zombie.theZombieType), 243, "zombie almanac entries");

		foreach (var row in plantText.plants)
		{
			Require(AlmanacMgr.TryGetPlantInfo(row.seedType, out var entry)
				&& !string.IsNullOrWhiteSpace(entry.name) && !string.IsNullOrWhiteSpace(entry.info)
				&& !string.IsNullOrWhiteSpace(entry.introduce),
				$"E12 plant almanac entry {row.seedType} is unavailable or incomplete.");
		}
		foreach (var row in zombieText.zombies)
		{
			Require(EvolutionZombieIndex.TryGetZombie(row.theZombieType, out var entry)
				&& !string.IsNullOrWhiteSpace(entry.name) && !string.IsNullOrWhiteSpace(entry.info)
				&& !string.IsNullOrWhiteSpace(entry.introduce),
				$"E12 zombie almanac entry {row.theZombieType} is unavailable or incomplete.");
		}
		Require(EvolutionZombieIndex.TryGetZombie(247, out var voodoo) && voodoo.name == "巫毒娃娃僵尸",
			"E12 zombie 247 must resolve to the Voodoo Doll almanac entry.");

		var plantIds = EvolutionCardIndex.GetRegisteredIds();
		foreach (var plant in manifest.plants)
			Require(plantIds.BinarySearch(plant.seedType) >= 0 && AlmanacMgr.TryGetPlantInfo(plant.seedType, out _),
				$"E12 manifest plant {plant.seedType} is missing from the evolution almanac.");
		var zombieIds = EvolutionZombieIndex.GetRegisteredIds();
		foreach (var zombie in manifest.zombies)
			Require(zombieIds.BinarySearch(zombie.zombieType) >= 0 && EvolutionZombieIndex.TryGetZombie(zombie.zombieType, out _),
				$"E12 manifest zombie {zombie.zombieType} is missing from the zombie almanac.");

		foreach (int id in FlagshipPlants.Concat(new[] { 228, 250 }))
		{
			var unit = GameAPP.plantPrefab[id];
			Require(unit != null && unit.GetComponent<Plant>() != null && unit.transform.Find("Shadow") != null,
				$"E12 plant {id} battle prefab or planting origin is missing.");
			VerifyAnimation(id, unit);
			var preview = GameAPP.prePlantPrefab[id];
			Require(preview != null && preview.TryGetComponent<SpriteRenderer>(out var renderer) && renderer.sprite != null,
				$"E12 plant {id} selector portrait is missing.");
			VerifyScripts(id, preview);
			Require(Port41ContentBootstrap.TryGetPlantEntry(id, out var entry)
				&& CardUI.TryGetEvolutionStats(id, out int cost, out float cooldown)
				&& cost == entry.cost && Mathf.Approximately(cooldown, entry.cd),
				$"E12 plant {id} card's sunshine cost or cooldown differs from its manifest.");
		}
		VerifyNegativeCost(228, -125);
		VerifyNegativeCost(250, -100);

		foreach (int id in FlagshipZombies)
		{
			var unit = GameAPP.zombiePrefab[id];
			Require(unit != null && unit.GetComponent<Zombie>() != null && unit.transform.Find("Shadow") != null,
				$"E12 zombie {id} battle prefab or positioning origin is missing.");
			VerifyAnimation(id, unit);
			Require(id == 247 || ZombiePreview.FindPortrait(unit) != null,
				$"E12 zombie {id} has no renderable body sprite.");
			Require(EvolutionZombieIndex.GetThumbnail(id) != null && EvolutionZombieIndex.GetPortrait(id) != null,
				$"E12 zombie {id} has no almanac portrait.");
			VerifyScripts(id, GameAPP.preZombiePrefab[id]);
		}
		Require(EvolutionZombieIndex.GetPortrait(247) == Resources.Load<Sprite>("Image/Brain"),
			"E12 the Voodoo Doll's shadow-only prefab must use the labeled generic zombie icon.");
		Debug.Log($"[E12 CATALOG EDIT PASS] Exact 653/231/203/{activeRecipes} manifest, 762 readable plant and 243 zombie entries, flagship previews and negative prices.");
	}

	public static IEnumerator RunLive()
	{
		using (var fixture = new Fixture())
		{
			yield return null;
			Canvas.ForceUpdateCanvases();
			var modeEntry = FindComponent<Button>(fixture.Canvas.transform, "EvolutionModeControls/演进模式");
			modeEntry.onClick.Invoke();
			Require(EvolutionModePanel.IsOpen && !EvolutionCardPanel.IsOpen, "E12 real mode drawer did not open.");
			yield return null;
			modeEntry.onClick.Invoke();
			Require(!EvolutionModePanel.IsOpen, "E12 mode drawer did not collapse.");
			yield return null;

			var plantEntry = FindComponent<Button>(fixture.Canvas.transform, "Almanac evolution controls/演进图鉴");
			plantEntry.onClick.Invoke();
			fixture.Panel = Object.FindObjectOfType<EvolutionCardPanel>();
			Require(fixture.Panel != null && EvolutionCardPanel.IsOpen, "E12 real plant almanac did not open.");
			yield return null;
			var plantIds = EvolutionCardIndex.GetRegisteredIds();
			VerifyVisibleIndex(fixture.Panel, plantIds, AlmanacMgr.GetPlantName);
			var lastPlantTile = FindTile(fixture.Panel, plantIds, 5008);
			Require(lastPlantTile.transform.Find("Portrait").GetComponent<Image>().sprite != null,
				"E12 last high-ID plant has no pictured card.");
			Click(lastPlantTile, fixture.Pointer);
			yield return null;
			var plantCard = fixture.Almanac.transform.Find("CardBank");
			Require(!EvolutionCardPanel.IsOpen && fixture.Almanac.plantSelected == 5008 && plantCard != null
				&& plantCard.Find("Name").GetComponent<TextMeshPro>().text == AlmanacMgr.GetPlantName(5008)
				&& !string.IsNullOrWhiteSpace(plantCard.Find("Info").GetComponent<TextMeshPro>().text),
				"E12 ID 5008 failed to open its real plant almanac detail.");

			foreach (int id in FlagshipPlants.Concat(new[] { 228, 250 }))
				VerifyCardSelection(fixture.Hud, id);
			yield return null;

			modeEntry.onClick.Invoke();
			Require(EvolutionModePanel.IsOpen, "E12 mode drawer did not reopen after the plant index.");
			fixture.Panel = EvolutionZombieIndex.Open(fixture.Canvas.transform);
			Require(!EvolutionModePanel.IsOpen && EvolutionCardPanel.IsOpen,
				"E12 opening the zombie almanac did not yield input from the mode drawer.");
			yield return null;
			FindComponent<Button>(fixture.Panel.transform, $"SafeArea/{ZombieIndexTitle}/Filters/全部僵尸词条").onClick.Invoke();
			var zombieIds = ReadText<ZombieText>("Port41Data/ZombieStrings_Port41").zombies
				.Select(zombie => zombie.theZombieType).OrderBy(id => id).ToList();
			VerifyVisibleIndex(fixture.Panel, zombieIds, id => {
				Require(EvolutionZombieIndex.TryGetZombie(id, out var entry), $"E12 zombie text {id} missing.");
				return entry.name;
			});
			foreach (int id in new[] { 247, 339 })
			{
				var tile = FindTile(fixture.Panel, zombieIds, id);
				Click(tile, fixture.Pointer);
				yield return null;
				var detail = fixture.Panel.transform.Find("SafeArea/Detail");
				Require(EvolutionZombieIndex.TryGetZombie(id, out var entry)
					&& detail != null && detail.Find("Title").GetComponentInChildren<TMP_Text>().text == entry.name
					&& detail.Find("Text viewport/Description").GetComponent<TMP_Text>().text.Contains(entry.info)
					&& detail.Find("Portrait").GetComponent<Image>().sprite == EvolutionZombieIndex.GetPortrait(id),
					$"E12 zombie {id} did not open its pictured almanac detail.");
				if (id == 247)
					Require(detail.Find("Text viewport/Description").GetComponent<TMP_Text>().text.StartsWith("通用僵尸图标"),
						"E12 the Voodoo Doll's fallback icon should be identified in its detail.");
				detail.Find("Back").GetComponent<Button>().onClick.Invoke();
				yield return null;
			}
			FindComponent<Button>(fixture.Panel.transform, $"SafeArea/{ZombieIndexTitle}/Close").onClick.Invoke();
			Require(!EvolutionCardPanel.IsOpen, "E12 zombie almanac did not close.");
		}
		Debug.Log("[E12 CATALOG LIVE PASS] Real plant/zombie almanac scrolling and details, high-ID and negative-cost packets, and mode drawer input handoff.");
	}

	private static T FindComponent<T>(Transform parent, string path) where T : Component
	{
		var component = parent.Find(path)?.GetComponent<T>();
		Require(component != null, $"E12 expected {typeof(T).Name} at {parent.name}/{path}.");
		return component;
	}

	private static T ReadText<T>(string name)
	{
		var asset = Resources.Load<TextAsset>(name);
		Require(asset != null, $"E12 cannot load {name}.");
		return JsonUtility.FromJson<T>(asset.text);
	}

	private static void RequireCount(IEnumerable<int> ids, int expected, string label)
	{
		var list = ids.ToList();
		Require(list.Count == expected && list.Distinct().Count() == expected,
			$"E12 expected {expected} unique {label}, found {list.Count} rows.");
	}

	private static void VerifyScripts(int id, GameObject root)
	{
		Require(root != null, $"E12 prefab {id} could not be loaded.");
		foreach (var node in root.GetComponentsInChildren<Transform>(true))
			Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) == 0,
				$"E12 {id}/{node.name} contains a missing script.");
	}

	private static void VerifyAnimation(int id, GameObject prefab)
	{
		VerifyScripts(id, prefab);
		var animators = prefab.GetComponentsInChildren<Animator>(true);
		Require(animators.Length > 0 && animators.All(animator => animator.runtimeAnimatorController != null),
			$"E12 unit {id} is missing an Animator controller.");
		Require(prefab.GetComponentsInChildren<SpriteRenderer>(true).Any(renderer => renderer.sprite != null),
			$"E12 unit {id} has no battle sprites.");
	}

	private static void VerifyNegativeCost(int id, int expected)
	{
		Require(CardUI.TryGetEvolutionStats(id, out int cost, out float cooldown) && cost == expected && cooldown > 0f,
			$"E12 card {id} no longer accepts its negative sunshine cost.");
	}

	private static void VerifyCardSelection(InGameUIMgr hud, int id)
	{
		Require(hud.TrySelectEvolutionCard(id), $"E12 could not select packet {id}.");
		var card = hud.cardOnBank.Where(packet => packet != null)
			.Select(packet => packet.GetComponent<CardUI>()).FirstOrDefault(packet => packet.theSeedType == id);
		Require(Port41ContentBootstrap.TryGetPlantEntry(id, out var entry)
			&& card != null && card.isSelected && card.theSeedCost == entry.cost
			&& card.transform.GetChild(1).GetComponent<TextMeshProUGUI>().text == entry.cost.ToString()
			&& card.transform.GetChild(0).GetComponent<Image>().sprite == GameAPP.prePlantPrefab[id].GetComponent<SpriteRenderer>().sprite,
			$"E12 selected packet {id} lost its portrait or sunshine cost.");
		hud.RemoveCardFromBank(card.gameObject);
	}

	private static void VerifyVisibleIndex(EvolutionCardPanel panel, IReadOnlyList<int> ids, Func<int, string> caption)
	{
		var scroll = panel.GetComponentInChildren<ScrollRect>();
		var seen = new HashSet<int>();
		for (int step = 0; step <= ids.Count; step++)
		{
			ScrollTo(scroll, step, ids.Count);
			foreach (var tile in panel.GetComponentsInChildren<EvolutionCardTile>())
			{
				int id = GetTileId(tile);
				if (seen.Add(id))
					Require(tile.GetComponentInChildren<TMP_Text>().text == caption(id), $"E12 tile {id} caption mismatch.");
			}
		}
		Require(seen.SetEquals(ids),
			$"E12 runtime index did not expose all {ids.Count} expected rows. Missing: {string.Join(", ", ids.Where(id => !seen.Contains(id)).Take(12))}.");
	}

	private static EvolutionCardTile FindTile(EvolutionCardPanel panel, IReadOnlyList<int> ids, int targetId)
	{
		var scroll = panel.GetComponentInChildren<ScrollRect>();
		for (int step = 0; step <= ids.Count; step++)
		{
			ScrollTo(scroll, step, ids.Count);
			var tile = panel.GetComponentsInChildren<EvolutionCardTile>().FirstOrDefault(item => GetTileId(item) == targetId);
			if (tile != null) return tile;
		}
		throw new InvalidOperationException($"E12 could not scroll to index tile {targetId}.");
	}

	private static void ScrollTo(ScrollRect scroll, int step, int count)
	{
		scroll.verticalNormalizedPosition = 1f - (float)step / count;
		scroll.onValueChanged.Invoke(scroll.normalizedPosition);
	}

	private static int GetTileId(EvolutionCardTile tile) => (int)TileIdField.GetValue(tile);

	private static void Click(EvolutionCardTile tile, PointerEventData pointer)
	{
		tile.OnPointerDown(pointer);
		tile.OnPointerUp(pointer);
		tile.OnPointerClick(pointer);
	}

	private sealed class Fixture : IDisposable
	{
		private readonly GameObject root = new GameObject("E12 real almanac and HUD");
		private readonly Board previousBoard = Board.Instance;
		private readonly GameObject previousBoardObject = GameAPP.board;
		private readonly GameObject previousCanvasUp = GameAPP.canvasUp;
		private readonly InGameUIMgr previousHud = InGameUIMgr.Instance;
		private readonly int previousStatus = GameAPP.theGameStatus;
		private readonly int previousType = GameAPP.theBoardType;
		private readonly bool previousDeveloperMode = GameAPP.developerMode;

		public readonly Canvas Canvas;
		public readonly InGameUIMgr Hud;
		public readonly AlmanacPlantCtrl Almanac;
		public readonly PointerEventData Pointer;
		public EvolutionCardPanel Panel;

		public Fixture()
		{
			EvolutionModeDirector.ResetForTests();
			GameAPP.theBoardType = 0;
			GameAPP.theGameStatus = 3;
			GameAPP.developerMode = true;
			var board = new GameObject("E12 catalog board");
			board.transform.SetParent(root.transform, false);
			board.SetActive(false);
			Board.Instance = board.AddComponent<Board>();
			GameAPP.board = board;

			var screen = new GameObject("E12 UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
			screen.transform.SetParent(root.transform, false);
			screen.SetActive(false);
			Canvas = screen.GetComponent<Canvas>();
			Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			var scaler = screen.GetComponent<CanvasScaler>();
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(1920, 1080);
			GameAPP.canvasUp = screen;
			var hud = Object.Instantiate(Resources.Load<GameObject>("UI/InGameMenu/InGameUIFHD"), screen.transform, false);
			foreach (Transform child in hud.transform) child.gameObject.SetActive(false);
			Hud = hud.GetComponent<InGameUIMgr>();
			screen.SetActive(true);
			var attachMode = typeof(EvolutionModePanel).GetMethod("Attach",
				BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
			Require(attachMode != null && attachMode.Invoke(null, new object[] { Canvas }) is EvolutionModePanel,
				"E12 standalone mode controls attach to the fixture canvas.");

			var book = Object.Instantiate(Resources.Load<GameObject>("UI/Almanac/AlmanacPlant"), root.transform, false);
			Almanac = book.GetComponent<AlmanacPlantCtrl>();
			Almanac.AttachEvolutionIndex();
			var events = new GameObject("E12 almanac events", typeof(EventSystem));
			events.transform.SetParent(root.transform, false);
			Pointer = new PointerEventData(events.GetComponent<EventSystem>()) { pointerId = 1, position = new Vector2(120, 80) };
		}

		public void Dispose()
		{
			if (Panel != null && Panel.isActiveAndEnabled) Panel.Close();
			root.SetActive(false);
			Object.DestroyImmediate(root);
			EvolutionModeDirector.ResetForTests();
			Board.Instance = previousBoard;
			GameAPP.board = previousBoardObject;
			GameAPP.canvasUp = previousCanvasUp;
			InGameUIMgr.Instance = previousHud;
			GameAPP.theGameStatus = previousStatus;
			GameAPP.theBoardType = previousType;
			GameAPP.developerMode = previousDeveloperMode;
		}
	}
}
