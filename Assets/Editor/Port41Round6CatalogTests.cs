using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round6CatalogTests
{
	private static readonly int[] Batch4Zombies = { 24, 25, 26, 28, 29, 31, 32, 33, 35, 36, 37, 45 };
	private const string HudPath = "UI/InGameMenu/InGameUIFHD";

	public static void Run()
	{
		var manifest = Port41ContentBootstrap.GetLoadedManifest();
		Require(manifest != null && manifest.plants.Select(plant => plant.seedType).Distinct().Count() >= 150,
			"E10 requires 150 registered evolution plants.");
		var registeredPlants = EvolutionCardIndex.GetRegisteredIds();
		foreach (var plant in manifest.plants)
		{
			int id = plant.seedType;
			Require(registeredPlants.BinarySearch(id) >= 0 && EvolutionCardIndex.IsRegistered(id),
				$"E10 plant {id} missing from the evolution index.");
			Require(AlmanacMgr.TryGetPlantInfo(id, out var description) && description.name == plant.nameZh
				&& !string.IsNullOrWhiteSpace(AlmanacMgr.GetDisplayDescription(description)),
				$"E10 plant {id} has no usable almanac text.");
			bool selectable = CardUI.TryGetEvolutionStats(id, out int cost, out float cooldown);
			Require(GetPlantPortrait(id) != null && (plant.cd > 0f
				? selectable && cost == plant.cost && Mathf.Approximately(cooldown, plant.cd)
				: !selectable && TypeConfiguration.HasPlantCategory(id, PlantCategory.CursePlants)),
				$"E10 plant {id} has a missing portrait or incorrect selection-card stats.");
		}
		var registeredZombies = EvolutionZombieIndex.GetRegisteredIds();
		foreach (int id in Batch4Zombies)
		{
			Require(registeredZombies.BinarySearch(id) >= 0
				&& Port41ContentBootstrap.TryGetZombieEntry(id, out _)
				&& EvolutionZombieIndex.TryGetZombie(id, out var text)
				&& !string.IsNullOrWhiteSpace(text.name) && !string.IsNullOrWhiteSpace(text.info)
				&& !string.IsNullOrWhiteSpace(text.introduce),
				$"E10 zombie {id} has no registered almanac entry.");
			var thumbnail = EvolutionZombieIndex.GetThumbnail(id);
			Require(thumbnail != null && EvolutionZombieIndex.GetPortrait(id) == thumbnail,
				$"E10 zombie {id} is missing a usable portrait.");
		}
		Debug.Log($"[E10 CATALOG EDIT PASS] {manifest.plants.Count} registered plants and 12 Batch-4 zombies have almanac text and portraits; all card stats match the manifest.");
	}

	private static Sprite GetPlantPortrait(int id)
	{
		var preview = GameAPP.prePlantPrefab[id];
		return preview != null && preview.TryGetComponent<SpriteRenderer>(out var sprite) ? sprite.sprite : null;
	}

	public static IEnumerator RunLive()
	{
		using (var fixture = new Fixture())
		{
			var marigold = fixture.AddPlant<Marigold>(31, 0);
			var twin = fixture.AddPlant<Marigold>(1140, 1);
			var magnet = fixture.AddPlant<GoldMagnet>(1150, 2);
			int initialSun = fixture.TestBoard.theSun;
			Debug.Log("[E10 CATALOG STAGE] Wallet plants and authored HUD mounted.");
			yield return null; // Let the original Start callbacks set up the plants and HUD.

			marigold.thePlantProduceCountDown = 0;
			foreach (var frame in fixture.CollectFlowerCoins(1)) yield return frame;
			int afterMarigold = EvolutionEconomy.GetMoney();
			Require(IsFlowerReward(afterMarigold) && fixture.Balances.Count == 1,
				$"E10 Marigold did not award one wallet credit, balance={afterMarigold}.");
			fixture.VerifyHud(afterMarigold, initialSun);
			Debug.Log("[E10 CATALOG STAGE] Marigold credited.");
			marigold.enabled = false;

			twin.thePlantProduceCountDown = 0;
			foreach (var frame in fixture.CollectFlowerCoins(3)) yield return frame;
			int afterTwin = EvolutionEconomy.GetMoney();
			Require(fixture.Balances.Count == 3 && IsFlowerReward(fixture.Balances[1] - afterMarigold)
				&& IsFlowerReward(afterTwin - fixture.Balances[1]),
				$"E10 TwinMarigold did not award two separate wallet credits, balance={afterTwin}.");
			fixture.VerifyHud(afterTwin, initialSun);
			Debug.Log("[E10 CATALOG STAGE] TwinMarigold credited.");
			twin.enabled = false;

			var pea = fixture.AddPea(1);
			var cycleTimer = typeof(GoldMagnet).GetField("_cycleTimer", BindingFlags.Instance | BindingFlags.NonPublic);
			Require(cycleTimer != null, "E10 GoldMagnet cycle timer.");
			cycleTimer.SetValue(magnet, 0f);
			Debug.Log("[E10 CATALOG STAGE] Magnet cycle started with registered pea.");
			for (int frame = 0; frame < 8 && pea.theBulletRow != magnet.thePlantRow; frame++)
				yield return null;
			Require(pea.theBulletRow == magnet.thePlantRow && fixture.Balances.Count == 4
				&& EvolutionEconomy.GetMoney() - afterTwin == 25,
				"E10 GoldMagnet did not pull the real projectile and credit 25 coins exactly once.");
			fixture.VerifyHud(afterTwin + 25, initialSun);
			Debug.Log("[E10 CATALOG STAGE] Magnet credited.");
			marigold.enabled = twin.enabled = magnet.enabled = false;

			TestPlantSelection(fixture);
			Debug.Log("[E10 CATALOG STAGE] All plant selection cards and visual previews opened.");
			TestZombieDetails(fixture.Root.transform);
			Debug.Log("[E10 CATALOG STAGE] All zombie details opened.");
			yield return null; // Flush card removals and retired detail pages before creating world previews.
			foreach (int id in Batch4Zombies)
			{
				var cursor = ZombiePreview.CreateCursor(id);
				var lineup = ZombiePreview.CreateLineup(id, fixture.Root.transform);
				Require(cursor != null && lineup != null, $"E10 zombie {id} could not open cursor or lineup preview.");
				cursor.transform.SetParent(fixture.Root.transform, false);
				cursor.transform.position = new Vector3(-3, 0, 0);
				lineup.transform.position = new Vector3(3, 0, 0);
				VerifyPreviewGeometry(id, cursor);
				VerifyPreviewGeometry(id, lineup);
				var pogoCombatUnit = id == 32 ? fixture.SpawnPogo() : null;
				Debug.Log($"[E10 PREVIEW STAGE] Zombie {id} mounted.");
				yield return null;
				yield return null;
				VerifyZombiePreview(id, cursor);
				VerifyZombiePreview(id, lineup);
				if (id == 32)
					VerifyPreviewGeometry(id, pogoCombatUnit);
				Object.DestroyImmediate(pogoCombatUnit);
				Object.DestroyImmediate(cursor);
				Object.DestroyImmediate(lineup);
			}
		}
		Debug.Log("[E10 CATALOG LIVE PASS] Marigold, TwinMarigold and GoldMagnet updated isolated wallet and authored HUD; 150 selection cards, 12 detail pages and 24 visual-only zombie previews verified.");
	}

	private static bool IsFlowerReward(int amount) => amount == 100 || amount == 300 || amount == 1000;

	private static void TestPlantSelection(Fixture fixture)
	{
		GameAPP.theGameStatus = 3;
		GameAPP.theBoardType = 0;
		GameAPP.developerMode = true;
		foreach (var plant in Port41ContentBootstrap.GetLoadedManifest().plants)
		{
			int id = plant.seedType;
			if (plant.cd <= 0f)
			{
				Require(TypeConfiguration.HasPlantCategory(id, PlantCategory.CursePlants)
					&& !fixture.Hud.TrySelectEvolutionCard(id),
					$"E10 non-selectable plant {id} should be a CursePlant rejected by the seed bank.");
			}
			else
			{
				Require(fixture.Hud.TrySelectEvolutionCard(id), $"E10 failed to select real seed packet {id}.");
				var packet = fixture.Hud.cardOnBank.FirstOrDefault(card => card != null)?.GetComponent<CardUI>();
				Require(packet != null && packet.isSelected && packet.IsEvolutionCard && packet.theSeedType == id
					&& packet.theSeedCost == plant.cost && Mathf.Approximately(packet.fullCD, plant.cd)
					&& packet.transform.GetChild(0).GetComponent<Image>().sprite == GetPlantPortrait(id),
					$"E10 plant {id} seed packet lost its portrait or stats.");
				fixture.Hud.RemoveCardFromBank(packet.gameObject);
			}

			var preview = CreatePlant.SetPlantInAlmamac(Vector3.zero, id);
			Require(preview != null, $"E10 plant {id} could not open an almanac preview.");
			preview.transform.SetParent(fixture.Root.transform, false);
			Require(preview.GetComponentInChildren<SpriteRenderer>() != null
				&& preview.GetComponentsInChildren<Plant>(true).All(script => !script.enabled)
				&& preview.GetComponentsInChildren<Collider2D>(true).All(collider => !collider.enabled),
				$"E10 plant {id} almanac preview contains live gameplay.");
			preview.SetActive(false);
			Object.Destroy(preview);
		}
		GameAPP.theGameStatus = 0;
	}

	private static void TestZombieDetails(Transform root)
	{
		var events = new GameObject("E10 zombie index pointer", typeof(EventSystem));
		events.transform.SetParent(root, false);
		var pointer = new PointerEventData(events.GetComponent<EventSystem>()) { pointerId = 1, position = new Vector2(120, 80) };
		EvolutionCardPanel panel = EvolutionZombieIndex.Open(root);
		try
		{
			Canvas.ForceUpdateCanvases();
			var scroll = panel.GetComponentInChildren<ScrollRect>();
			var registered = EvolutionZombieIndex.GetRegisteredIds();
			foreach (int id in Batch4Zombies)
			{
				EvolutionZombieIndex.TryGetZombie(id, out var entry);
				var tile = FindZombieTile(panel, scroll, registered.Count, entry.name);
				Require(tile != null && tile.transform.Find("Portrait").GetComponent<Image>().sprite == EvolutionZombieIndex.GetThumbnail(id),
					$"E10 zombie {id} has no pictured card in the registered index.");
				tile.OnPointerDown(pointer);
				tile.OnPointerUp(pointer);
				tile.OnPointerClick(pointer);
				var detail = panel.transform.Find("SafeArea/Detail");
				Require(detail != null && detail.Find("Title").GetComponentInChildren<TMP_Text>().text == entry.name
					&& detail.Find("Text viewport/Description").GetComponent<TMP_Text>().text.Contains(entry.info)
					&& detail.Find("Portrait").GetComponent<Image>().sprite == EvolutionZombieIndex.GetPortrait(id),
					$"E10 zombie {id} did not open its pictured almanac detail.");
				detail.Find("Back").GetComponent<Button>().onClick.Invoke();
				// Give queued detail deletion a distinct name while testing several cards in one frame.
				detail.name = "Archived detail";
			}
		}
		finally
		{
			panel.Close();
		}
	}

	private static void VerifyZombiePreview(int id, GameObject preview)
	{
		Require(preview.activeInHierarchy
			&& preview.GetComponentsInChildren<MonoBehaviour>(true).Length == 0
			&& preview.GetComponentsInChildren<Collider2D>(true).Length == 0
			&& preview.GetComponentsInChildren<Rigidbody2D>(true).Length == 0
			&& preview.GetComponentInChildren<SpriteRenderer>() != null,
			$"E10 zombie {id} preview '{preview.name}' was not visual only across live frames.");
		VerifyPreviewGeometry(id, preview);
	}

	private static void VerifyPreviewGeometry(int id, GameObject preview)
	{
		foreach (var renderer in preview.GetComponentsInChildren<SpriteRenderer>())
		{
			if (renderer.sprite == null) continue;
			var bounds = renderer.bounds;
			var position = renderer.transform.position;
			var scale = renderer.transform.lossyScale;
			Require(position.sqrMagnitude < 1000000f && scale.sqrMagnitude < 1000000f
				&& bounds.center.sqrMagnitude < 1000000f && bounds.size.sqrMagnitude < 1000000f,
				$"E10 zombie {id} preview {preview.name}/{renderer.name} has invalid world bounds {bounds} at {position}, scale {scale}.");
		}
	}

	private static EvolutionCardTile FindZombieTile(EvolutionCardPanel panel, ScrollRect scroll, int registeredCount, string name)
	{
		for (int step = 0; step <= registeredCount; step++)
		{
			scroll.verticalNormalizedPosition = 1f - (float)step / registeredCount;
			scroll.onValueChanged.Invoke(scroll.normalizedPosition);
			var tile = panel.GetComponentsInChildren<EvolutionCardTile>()
				.FirstOrDefault(item => item.GetComponentInChildren<TMP_Text>().text == name);
			if (tile != null)
				return tile;
		}
		return null;
	}

	private sealed class Fixture : IDisposable
	{
		private const string WalletKey = "PvZFusion.Evolution.Wallet.Coins.v1";
		private readonly bool walletExisted = PlayerPrefs.HasKey(WalletKey);
		private readonly int liveBalance = PlayerPrefs.GetInt(WalletKey);
		private readonly Board previousBoard = Board.Instance;
		private readonly GameObject previousBoardObject = GameAPP.board;
		private readonly Mouse previousMouse = Mouse.Instance;
		private readonly CreateCoin previousCoins = CreateCoin.Instance;
		private readonly CreateItem previousItems = Board.Instance != null ? Board.Instance.GetComponent<CreateItem>() : null;
		private readonly CreateBullet previousBulletFactory = CreateBullet.Instance;
		private readonly InGameUIMgr previousHud = InGameUIMgr.Instance;
		private readonly List<SoundCtrl> previousSound = GameAPP.sound;
		private readonly int previousStatus = GameAPP.theGameStatus;
		private readonly int previousBoardType = GameAPP.theBoardType;
		private readonly bool previousDeveloperMode = GameAPP.developerMode;
		private readonly UnityEngine.Random.State previousRandom = UnityEngine.Random.state;
		private readonly GameObject screen;
		public readonly GameObject Root = new GameObject("E10 catalog and wallet");
		public readonly Board TestBoard;
		public readonly InGameUIMgr Hud;
		public readonly List<int> Balances = new List<int>();

		public Fixture()
		{
			var boardObject = new GameObject("E10 board state");
			boardObject.transform.SetParent(Root.transform, false);
			boardObject.SetActive(false);
			TestBoard = boardObject.AddComponent<Board>();
			TestBoard.theSun = 91;
			Board.Instance = TestBoard;
			Mouse.Instance = boardObject.AddComponent<Mouse>();
			CreateCoin.Instance = null;
			CreateItem.Instance = boardObject.AddComponent<CreateItem>();
			GameAPP.board = boardObject;
			GameAPP.theGameStatus = 0;
			GameAPP.sound = new List<SoundCtrl>();
			EvolutionEconomy.ResetForTests();
			EvolutionEconomy.OnMoneyChanged += Balances.Add;

			screen = new GameObject("E10 HUD Canvas", typeof(RectTransform), typeof(Canvas));
			screen.transform.SetParent(Root.transform, false);
			screen.SetActive(false);
			screen.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
			Hud = Object.Instantiate(Resources.Load<GameObject>(HudPath), screen.transform, false).GetComponent<InGameUIMgr>();
			foreach (Transform control in Hud.transform)
				control.gameObject.SetActive(false);
			screen.SetActive(true);
		}

		public T AddPlant<T>(int id, int row) where T : Plant
		{
			var spawn = new Vector3(-2f, Mouse.Instance.GetBoxYFromRow(row), 0);
			var prefab = GameAPP.plantPrefab[id];
			Require(prefab != null && prefab.GetComponent<T>() != null, $"E10 wallet producer {id} is missing.");
			var plant = Object.Instantiate(prefab, spawn, Quaternion.identity, Root.transform).GetComponent<T>();
			plant.board = TestBoard;
			plant.thePlantType = id;
			plant.thePlantRow = row;
			plant.thePlantHealth = plant.thePlantMaxHealth = Port41ContentBootstrap.TryGetPlantEntry(id, out var entry)
				? entry.maxHealth : 300;
			plant.thePlantProduceCountDown = Mathf.Max(20f, plant.thePlantProduceInterval);
			TestBoard.plantArray[row] = plant.gameObject;
			return plant;
		}

		public GameObject SpawnPogo()
		{
			const int id = 32;
			var spawner = TestBoard.gameObject.AddComponent<CreateZombie>();
			var unit = spawner.SetZombie(0, 0, id, 7f);
			Require(unit != null && unit.GetComponent<PogoZombie>() != null, "E10 live Pogo spawn failed.");
			var importedPart = GameAPP.zombiePrefab[id].GetComponentsInChildren<SpriteRenderer>(true)
				.First(part => part.name == "Zombie_innerleg_foot");
			var spawnedPart = unit.GetComponentsInChildren<SpriteRenderer>(true)
				.First(part => part.name == importedPart.name);
			Require(importedPart.sprite != null && importedPart.sprite.rect.width == 0f && spawnedPart.sprite == null,
				"E10 Pogo's empty sprite must be removed from the battle instance.");
			unit.transform.SetParent(Root.transform, true);
			return unit;
		}

		public Bullet AddPea(int row)
		{
			var factory = Root.AddComponent<CreateBullet>();
			var projectile = factory.SetBullet(0f, Mouse.Instance.GetBoxYFromRow(row), row, (int)CreateBullet.BulletType.Pea, 0);
			var pea = projectile != null ? projectile.GetComponent<Pea>() : null;
			Require(pea != null && TestBoard.bulletArray.Contains(pea), "E10 real pea factory did not register its projectile.");
			// Keep movement fixed so the magnet is the only code that can change its lane.
			pea.enabled = false;
			return pea;
		}

		public IEnumerable<object> CollectFlowerCoins(int creditCount)
		{
			float deadline = Time.realtimeSinceStartup + 8f;
			while (Balances.Count < creditCount && Time.realtimeSinceStartup < deadline)
			{
				// Keep the fixture board's Update disabled while the real coins land and collect.
				foreach (var coin in TestBoard.GetComponentsInChildren<CoinMoney>(true))
					coin.transform.SetParent(Root.transform, true);
				yield return null;
			}
		}

		public void VerifyHud(int balance, int sun)
		{
			var label = screen.transform.Find("EvolutionMoney")?.GetComponent<TextMeshProUGUI>();
			Require(label != null && label.isActiveAndEnabled && label.text == $"金币 {balance}"
				&& EvolutionEconomy.GetMoney() == balance && TestBoard.theSun == sun && Hud.sun.text == sun.ToString(),
				$"E10 expected wallet label {balance} and independent sunshine {sun}.");
		}

		public void Dispose()
		{
			EvolutionEconomy.OnMoneyChanged -= Balances.Add;
			Root.SetActive(false);
			Object.DestroyImmediate(Root);
			foreach (var sound in GameAPP.sound.ToArray())
				if (sound != null)
					Object.DestroyImmediate(sound.gameObject);
			Board.Instance = previousBoard;
			Mouse.Instance = previousMouse;
			CreateCoin.Instance = previousCoins;
			CreateItem.Instance = previousItems;
			CreateBullet.Instance = previousBulletFactory;
			InGameUIMgr.Instance = previousHud;
			GameAPP.board = previousBoardObject;
			GameAPP.theGameStatus = previousStatus;
			GameAPP.theBoardType = previousBoardType;
			GameAPP.developerMode = previousDeveloperMode;
			GameAPP.sound = previousSound;
			UnityEngine.Random.state = previousRandom;
			EvolutionEconomy.EndTests();
			Require(PlayerPrefs.HasKey(WalletKey) == walletExisted && PlayerPrefs.GetInt(WalletKey) == liveBalance,
				"E10 attempted to change the player’s saved balance.");
		}
	}
}
