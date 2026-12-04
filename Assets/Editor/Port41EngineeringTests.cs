using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Spine.Unity;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class Port41EngineeringTests
{
	internal static void Require(bool condition, string message)
	{
		if (!condition)
		{
			throw new InvalidOperationException(message);
		}
	}

	public static void RunE1()
	{
		RunBatch(TestE1);
	}

	public static void RunE2()
	{
		RunBatch(() =>
		{
			TestE2();
			TestE1();
		});
	}

	public static void RunAll()
	{
		RunBatch(() =>
		{
			var checks = new Action[]
			{
				TestE2,
				TestE1,
				TestVisualBridge,
				BuildSpineShaderBundle,
				Port41Round2PrefabTests.ProtectFontCachesDuringBatchValidation,
				TestE4,
				Port41Round2PrefabTests.ValidateInstantiation,
				TestE7,
				TestE8,
				Port41Round5Tests.TestE9,
				Port41Round6Tests.TestE10,
				Port41Round7Tests.TestE11,
				Port41Round8Tests.TestE12,
				Port41Round10Tests.TestE13,
				Port41Round11Tests.TestE14,
				Port41Round12Tests.TestE15,
				Port41Round13Tests.TestE16,
				Port41Round14Tests.TestE17,
				Port41Round15Tests.TestE18,
				Port41Round16Tests.TestE19,
				Port41Round17Tests.TestE20,
				Port41Round18Tests.TestE21,
				Port41Round19Tests.TestE22,
				Port41Round20RealTouchTests.Run,
				Port41Round21VisionLetterboxTests.Run,
				Port41Round22ModeTests.Run,
				Port41Round23FullParityTests.Run,
				Port41Round24SurrogatePlayTests.Run,
				Port41Round25GrandUnificationTests.Run,
				Port41Round26FinalPolishTests.Run,
				Port41Round27FullMenuRouteTests.Run,
				Port41Round28ParityTests.Run,
				Port41Round29ParityTests.Run,
				Port41Round30ParityTests.Run,
				Port41Round31Authentic41Tests.Run,
				Port41Round17RealGameplayTests.Run,
				Port41Round96MaLiangChomperTests.Run,
				Port41Round97AllPlantsAuditTests.RunEditMode,
				Port41Round98V42ParityTests.RunEditMode,
			};
			var failures = new List<Exception>();
			foreach (Action check in checks)
			{
				try { check(); }
				catch (Exception error)
				{
					failures.Add(error);
					Debug.LogWarning($"[Port41EngineeringTests FAIL] {check.Method.DeclaringType.Name}.{check.Method.Name}: {error}");
				}
			}
			if (failures.Count > 0)
				throw new AggregateException("Unity engineering verification failed.", failures);
			Debug.Log("[PORT41 ENGINEERING PASS] All iOS engineering checks passed.");
		});
	}

	public static void TestE8()
	{
		Port41ContentBootstrap.ResetForTests();
		Port41ContentBootstrap.ForceRegisterInEditorOrTests();
		Port41Round4PlacementTests.Run();
		Port41Round4CombatTests.Run();
		Port41Round4IndexTests.Run();
		Debug.Log("[E8 PASS] Batch 3 planting, combat and selectable almanac content.");
	}

	public static void TestE7()
	{
		Port41Round3Tests.Run();
		TestZombieAlmanacNavigation();
	}

	public static void TestE4()
	{
		Port41ContentBootstrap.ResetForTests();
		Port41ContentBootstrap.ForceRegisterInEditorOrTests();
		var expected = new Dictionary<int, string>
		{
			{ 1090, "裂荚射手" }, { 931, "玄钢地刺坚果" }, { 1308, "阳光辣椒" }
		};
		List<int> registered = EvolutionCardIndex.GetRegisteredIds();
		foreach (var pair in expected)
		{
			Require(registered.Contains(pair.Key) && AlmanacMgr.TryGetPlantInfo(pair.Key, out var info)
				&& info.name == pair.Value, $"Missing expansion text or registration for {pair.Key}.");
			var entry = new AlmanacMgr.PlantInfo { seedType = pair.Key, info = "测试说明" };
			Require(MixData.TryGetParents(pair.Key, out int a, out int b), "Expected registered fusion.");
			string names = AlmanacMgr.GetPlantName(a) + " + " + AlmanacMgr.GetPlantName(b);
			Require(AlmanacMgr.GetDisplayDescription(entry).EndsWith("融合父株：" + names, StringComparison.Ordinal),
				$"Missing named parents for {pair.Key}.");
			AlmanacMgr.TryGetPlantInfo(pair.Key, out var documented);
			Require(!AlmanacMgr.GetDisplayDescription(documented).Contains("融合父株："),
				"Preserve the hand-written recipe without duplicating it.");
			Require(AlmanacPlantCtrl.GetPath(pair.Key).EndsWith("AlmanacDay"), "Default day frame.");
		}
		var original = JsonUtility.FromJson<AlmanacMgr.PlantData>(Resources.Load<TextAsset>("LawnStrings").text);
		Require(original.plants.Count == 106 && AlmanacMgr.TryGetPlantInfo(0, out var baseEntry)
			&& baseEntry.info == original.plants.First(x => x.seedType == 0).info, "Prefer the base description for overlapping IDs.");
		Require(!registered.Contains(0) && !registered.Contains(1075), "Legacy cards must stay on their authored pages.");
		foreach (var entry in Port41ContentBootstrap.GetLoadedManifest().plants)
			Require(registered.Contains(entry.seedType), "Every registered expansion plant must be browsable.");
		var preview = CreatePlant.SetPlantInAlmamac(Vector3.zero, 1090);
		try
		{
			Require(preview && preview.GetComponentsInChildren<Collider2D>(true).All(c => !c.enabled)
				&& preview.GetComponentsInChildren<Collider>(true).All(c => !c.enabled), "Display plant intercepts pointer input.");
		}
		finally { if (preview) Object.DestroyImmediate(preview); }

		Require(IOSDisplayAdapter.ComputeNormalizedSafePadding(new Rect(0,0,2732,2048),2732,2048) == Vector4.zero, "Full iPad viewport.");
		Require(IOSDisplayAdapter.ComputeNormalizedSafePadding(new Rect(100,50,850,425),1000,500)
			== new Vector4(.1f,.1f,.05f,.05f), "Asymmetric landscape safe area.");
		Require(IOSDisplayAdapter.ComputeNormalizedSafePadding(new Rect(-10,-20,1030,550),1000,500)
			== Vector4.zero && IOSDisplayAdapter.ComputeNormalizedSafePadding(new Rect(),0,0) == Vector4.zero, "Clamp invalid or oversized safe areas.");
		Require(!EvolutionCardTile.IsScrollGesture(Vector2.zero, new Vector2(12,0))
			&& EvolutionCardTile.IsScrollGesture(Vector2.zero,new Vector2(9,9)), "12 physical pixel gesture threshold.");
		TestEvolutionPanel();
		TestEvolutionDeck();
		Debug.Log("[E4 PASS] Primary/fallback text, named recipes, registered plants, display, safe area, pooled scroll/tap and selection slots.");
	}

	private static void TestEvolutionPanel()
	{
		var owner = new GameObject("E4 owner");
		var events = new GameObject("E4 events", typeof(EventSystem));
		EvolutionCardPanel panel = null;
		int choice = -1;
		try
		{
			const int start = 20000;
			panel = EvolutionCardPanel.Open(owner.transform, "演进图鉴", new[] { "全部", "高阶" },
				filter => filter == 0 ? Enumerable.Range(start,600).ToList() : new List<int> { 931 },
				id => id.ToString(), id => choice = id);
			Canvas.ForceUpdateCanvases();
			var scroll = panel.GetComponentInChildren<ScrollRect>();
			var tiles = panel.GetComponentsInChildren<EvolutionCardTile>();
			Require(panel.GetComponentsInChildren<TMPro.TextMeshProUGUI>().All(t => t.font != null && t.fontSharedMaterial != null),
				"Evolution interface needs a resolved font and material.");
			Require(tiles.Length > 0 && tiles.Length < 200 && scroll.content.rect.height > scroll.viewport.rect.height,
				"Large catalog must scroll with bounded visible card objects.");
			var e = new PointerEventData(events.GetComponent<EventSystem>()) {pointerId = 1, position = new Vector2(80,80)};
			var tile = tiles[0];
			tile.OnPointerDown(e);
			e.position += new Vector2(12,0);
			tile.OnPointerUp(e);
			tile.OnPointerClick(e);
			Require(choice == start, "A short press selects its visible card.");
			choice = -1;
			tile.OnPointerDown(e);
			e.position += new Vector2(0,16);
			tile.OnDrag(e);
			e.position -= new Vector2(0,16);
			tile.OnPointerUp(e);
			tile.OnPointerClick(e);
			scroll.OnEndDrag(e);
			Require(choice < 0 && e.pointerDrag == scroll.gameObject, "A drag returning to its origin still cancels selection.");
			scroll.verticalNormalizedPosition = 0f;
			scroll.onValueChanged.Invoke(scroll.normalizedPosition);
			var last = panel.GetComponentsInChildren<EvolutionCardTile>().Last();
			last.OnPointerDown(e);
			last.OnPointerUp(e);
			last.OnPointerClick(e);
			Require(choice == start+599, "The final virtualized card must be selectable.");
			panel.transform.Find("SafeArea").GetComponentsInChildren<Button>().Last().onClick.Invoke();
			Require(panel.GetComponentsInChildren<EvolutionCardTile>().Length == 1, "Filtered grid must replace the previous rows.");
		}
		finally
		{
			if (panel) panel.Close();
			Object.DestroyImmediate(events);
			Object.DestroyImmediate(owner);
		}
	}

	private static void TestEvolutionDeck()
	{
		var prefab = Resources.Load<GameObject>("UI/InGameMenu/InGameUIFHD");
		var boardUi = Object.Instantiate(prefab);
		bool dev = GameAPP.developerMode, unlocked = GameAPP.unlockMixPlant[1090];
		int status = GameAPP.theGameStatus, type = GameAPP.theBoardType;
		try
		{
			GameAPP.theGameStatus = 3;
			GameAPP.theBoardType = 0;
			GameAPP.developerMode = false;
			GameAPP.unlockMixPlant[1090] = false;
			var ui = boardUi.GetComponent<InGameUIMgr>();
			Require(!ui.TrySelectEvolutionCard(1090), "Locked packet cannot be added.");
			GameAPP.unlockMixPlant[1090] = true;
			Require(ui.TrySelectEvolutionCard(1090) && !ui.TrySelectEvolutionCard(1090), "Select once into the authored bank.");
			var card = ui.cardOnBank[0].GetComponent<CardUI>();
			Require(card.isSelected && card.theSeedType == 1090 && card.theSeedCost == PlantData.plantData[1090].cardPrice
				&& card.fullCD == PlantData.plantData[1090].coolDownTime && card.transform.parent == ui.seed[0].transform,
				"Expansion packet must use actual stats and the legacy slot.");
			Require(ui.TrySelectEvolutionCard(931), "Select second card.");
			ui.RemoveCardFromBank(card.gameObject);
			Require(ui.cardOnBank[0].GetComponent<CardUI>().theSeedType == 931 && ui.cardOnBank[1] == null,
				"Remove card and compact the bank.");
			GameAPP.theGameStatus = 0;
			Require(!ui.TrySelectEvolutionCard(1090), "Drawer selection is limited to the choosing phase.");
		}
		finally
		{
			GameAPP.theGameStatus = status;
			GameAPP.theBoardType = type;
			GameAPP.developerMode = dev;
			GameAPP.unlockMixPlant[1090] = unlocked;
			Object.DestroyImmediate(boardUi);
		}
	}

	private static void TestZombieAlmanacNavigation()
	{
		var book = Object.Instantiate(Resources.Load<GameObject>("UI/Almanac/Almanac"));
		var events = new GameObject("E7 index navigation", typeof(EventSystem));
		EvolutionCardPanel panel = null;
		try
		{
			var entry = book.GetComponentInChildren<LookZombie>(true);
			Require(entry != null, "Almanac prefab must provide the zombie index entrance.");
			panel = EvolutionZombieIndex.Open(entry.transform);
			var tabs = panel.transform.Find("SafeArea/僵尸与玩法图鉴/Filters");
			Require(tabs != null && tabs.childCount == 3, "Registered, text and mechanism tabs.");

			for (int tab = 1; tab <= 2; tab++)
			{
				tabs.GetChild(tab).GetComponent<Button>().onClick.Invoke();
				Canvas.ForceUpdateCanvases();
				var tile = panel.GetComponentInChildren<EvolutionCardTile>();
				string name = tile.GetComponentInChildren<TMPro.TMP_Text>().text;
				var e = new PointerEventData(events.GetComponent<EventSystem>()) { pointerId = 1 };
				tile.OnPointerDown(e);
				tile.OnPointerUp(e);
				tile.OnPointerClick(e);
				var detail = panel.transform.Find("SafeArea/Detail");
				Require(detail != null && detail.Find("Title").GetComponent<TMPro.TMP_Text>().text == name, "Selected entry opens its detail page.");
				var reader = detail.GetComponentInChildren<ScrollRect>();
				Require(reader != null && !string.IsNullOrWhiteSpace(reader.content.GetComponent<TMPro.TMP_Text>().text), "Scrollable detail must contain text.");
				detail.Find("Back").GetComponent<Button>().onClick.Invoke();
				Require(tabs.gameObject.activeInHierarchy && panel.GetComponentInChildren<EvolutionCardTile>().GetComponentInChildren<TMPro.TMP_Text>().text == name, "Back preserves the index tab.");
			}
			Debug.Log("[E7 INDEX PASS] Authored entrance, zombie and mechanism tabs, scrollable detail and Back.");
		}
		finally
		{
			if (panel != null) panel.Close();
			Object.DestroyImmediate(events);
			Object.DestroyImmediate(book);
		}
	}

	private static void RunBatch(Action tests)
	{
		try
		{
			Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS, "Expected iOS active build target.");
			using var profile = Port41VerificationPaths.UseSaveProfile();
			tests();
			EditorApplication.Exit(0);
		}
		catch (Exception error)
		{
			Debug.LogError(error);
			EditorApplication.Exit(1);
		}
	}

	private static void TestE1()
	{
		var asset = new GameObject("E1 registry test");
		try
		{
			Require(GameAPP.plantPrefab[5008] == null && GameAPP.plantPrefab[-1] == null, "Missing asset IDs must return null.");
			GameAPP.plantPrefab[5008] = asset;
			GameAPP.zombiePrefab[339] = asset;
			GameAPP.bulletPrefab[268] = asset;
			GameAPP.plantPrefab[-1] = asset;
			Require(GameAPP.plantPrefab.TryGetValue(5008, out GameObject registered) && registered == asset, "Plant above legacy maximum.");
			Require(GameAPP.zombiePrefab[339] == asset && GameAPP.bulletPrefab[268] == asset, "High zombie and bullet IDs.");
			Require(!GameAPP.plantPrefab.TryGetValue(-1, out _), "Negative ID must stay unregistered.");
			GameAPP.plantPrefab.Clear();
			GameAPP.zombiePrefab.Clear();
			GameAPP.bulletPrefab.Clear();

			MethodInfo track = typeof(Board).GetMethod("TrackInstance", BindingFlags.NonPublic | BindingFlags.Static);
			object[] arguments = { new[] { asset }, asset };
			track.Invoke(null, arguments);
			GameObject[] slots = (GameObject[])arguments[0];
			Require(slots.Length == 2 && slots[0] == asset && slots[1] == asset, "Full board storage must grow and track the next instance.");
			slots[0] = null;
			track.Invoke(null, arguments);
			Require(ReferenceEquals(slots, arguments[0]) && slots[0] == asset, "Existing vacant slots must be reused.");
		}
		finally
		{
			Object.DestroyImmediate(asset);
		}

		MixData.InitMixData();
		Require(MixData.data[1030, 2] == 1008 && MixData.data[2, 1030] == 1008, "Legacy recipe associations.");
		Require(MixData.TryGetParents(1008, out int a, out int b) && a == 0 && b == 1001, "Parent lookup for shared results must stay deterministic.");
		MixData.data[5008, 12] = 5003;
		Require(MixData.data[5008, 12] == 5003 && MixData.TryGetParents(5003, out a, out b) && a == 5008 && b == 12, "High ID fusion and reverse lookup.");
		MixData.data[5008, 12] = 0;
		Require(MixData.data[5008, 12] == 0 && !MixData.TryGetParents(5003, out _, out _), "Removing a fusion clears its reverse lookup.");

		var oldSave = JsonUtility.FromJson<LevelCompleted>("{\"unlockMixPlant\":[true,false,true]}");
		var unlocks = new SparseAssetMap<bool>();
		oldSave.ReadPlantUnlocks(unlocks);
		Require(unlocks[0] && !unlocks[1] && unlocks[2], "Read the legacy bool-array save.");
		unlocks[5008] = true;
		unlocks[int.MaxValue] = true;
		var newSave = new LevelCompleted();
		newSave.WritePlantUnlocks(unlocks);
		var restored = new SparseAssetMap<bool>();
		JsonUtility.FromJson<LevelCompleted>(JsonUtility.ToJson(newSave)).ReadPlantUnlocks(restored);
		Require(restored[0] && restored[2] && restored[5008] && restored[int.MaxValue], "Sparse unlocks survive save and reload.");
		Require(newSave.unlockMixPlant.Length == 2048, "Older readers retain the original serialized shape.");

		var almanac = new AlmanacMgr.PlantData();
		for (int id = 0; id < 2050; id++)
		{
			almanac.plants.Add(new AlmanacMgr.PlantInfo { seedType = 5008 + id });
		}
		Require(JsonUtility.FromJson<AlmanacMgr.PlantData>(JsonUtility.ToJson(almanac)).plants.Count == 2050, "Almanac record count must come from JSON.");
		var legacyAlmanac = JsonUtility.FromJson<AlmanacMgr.PlantData>(Resources.Load<TextAsset>("LawnStrings").text);
		Require(legacyAlmanac.plants.Count == 106, "Legacy LawnStrings entries.");

		typeof(GameAPP).GetMethod("LoadResources", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
		Require(GameAPP.plantPrefab[0] && GameAPP.zombiePrefab[0] && GameAPP.bulletPrefab[0] && GameAPP.audioPrefab[38] && GameAPP.musicPrefab[0], "Representative legacy assets still resolve.");
		Debug.Log("[E1 PASS] High and missing IDs, board capacity, legacy saves, 159 preserved recipe assignments, and almanac.");
	}

	private static void TestE2()
	{
		int loads = 0;
		var registry = new SparseAssetMap<string>(path =>
		{
			loads++;
			return path == "missing" ? null : path;
		});
		registry.RegisterPath(0, "core", core: true);
		registry.RegisterPath(5008, "mode");
		registry.RegisterPath(20, "missing");
		registry[6001] = "override";
		List<int> ids = registry.GetRegisteredIds();
		Require(ids.Count == 4 && ids[0] == 0 && ids[1] == 20 && ids[2] == 5008 && ids[3] == 6001, "Enumeration is ordered and deduplicates IDs.");
		Require(loads == 0 && registry[-1] == null && registry[6001] == "override", "Registration and ID enumeration must not load assets.");
		Require(registry[0] == "core" && registry[0] == "core" && loads == 1, "One load per cached core asset.");
		Require(registry[5008] == "mode" && registry[5008] == "mode" && loads == 2, "One load per mode asset.");
		Require(registry[20] == null && !registry.TryGetValue(20, out _) && loads == 3, "Cache failed resolutions within the mode.");
		Require(registry.EvictModeAssets() && !registry.EvictModeAssets(), "Non-core eviction is idempotent.");
		Require(registry[0] == "core" && registry[6001] == "override" && loads == 3, "Eviction keeps core assets and explicit values.");
		Require(registry[5008] == "mode" && loads == 4, "Asset loads again after a mode change.");

		typeof(GameAPP).GetMethod("LoadResources", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
		Require(GameAPP.plantPrefab.GetRegisteredIds().Count > 100, "The existing plant catalog is present.");
		Require(!GameAPP.plantPrefab.EvictModeAssets() && !GameAPP.zombiePrefab.EvictModeAssets()
			&& !GameAPP.bulletPrefab.EvictModeAssets() && !GameAPP.musicPrefab.EvictModeAssets(), "No unit, bullet or music assets cached during registration.");
		var plant = GameAPP.plantPrefab[0];
		Require(plant != null && ReferenceEquals(plant, GameAPP.plantPrefab[0]) && GameAPP.plantPrefab.EvictModeAssets(), "Legacy indexing resolves and caches actual GameObject paths.");
		Debug.Log("[E2 PASS] Lazy lookup, metadata enumeration, missing paths, core retention and mode eviction.");
	}

	private static void TestVisualBridge()
	{
		var root = new GameObject("Visual bridge fixture");
		var skeletonJson = new TextAsset("{\"skeleton\":{\"hash\":\"fixture\",\"spine\":\"4.2.0\"},\"bones\":[{\"name\":\"root\"}]}");
		var skeletonData = SkeletonDataAsset.CreateRuntimeInstance(skeletonJson, Array.Empty<AtlasAssetBase>(), true);
		var spriteShader = Shader.Find("Shader Graphs/Red");
		var spineShader = Shader.Find("Universal Render Pipeline/2D/Spine/Skeleton");
		Require(spriteShader != null && spineShader != null, "Expected project Sprite and official Spine URP shaders.");
		var spriteMaterial = new Material(spriteShader);
		var spineMaterial = new Material(spineShader);
		var animatorController = new AnimatorController();
		var clip = new AnimationClip();
		try
		{
			SpriteRenderer sprite = CreateChild(root.transform, "Sprite").AddComponent<SpriteRenderer>();
			SpriteRenderer sprite2 = CreateChild(root.transform, "Sprite 2").AddComponent<SpriteRenderer>();
			SpriteRenderer shadow = CreateChild(root.transform, "Shadow").AddComponent<SpriteRenderer>();
			sprite.sharedMaterial = sprite2.sharedMaterial = shadow.sharedMaterial = spriteMaterial;
			sprite.sortingOrder = 2;
			sprite2.sortingOrder = 5;
			shadow.sortingOrder = -10;

			GameObject spineNode = CreateChild(root.transform, "Spine");
			SkeletonAnimation skeleton = SkeletonAnimation.AddToGameObject(spineNode, skeletonData);
			Require(skeleton.Skeleton != null && skeleton.AnimationState != null, "Initialize a synthetic Spine 4.2 skeleton.");
			var mesh = spineNode.GetComponent<MeshRenderer>();
			mesh.sharedMaterial = spineMaterial;
			mesh.sortingOrder = 7;

			animatorController.AddParameter("Speed", AnimatorControllerParameterType.Float);
			animatorController.AddLayer("Base");
			animatorController.layers[0].stateMachine.AddState("Idle").motion = clip;
			var animator = root.AddComponent<Animator>();
			animator.runtimeAnimatorController = animatorController;
			animator.Rebind();
			animator.Update(0f);

			var block = new MaterialPropertyBlock();
			int preservedId = Shader.PropertyToID("_FixtureValue");
			int brightnessId = Shader.PropertyToID("_Brightness");
			int colorId = Shader.PropertyToID("_Color");
			block.SetFloat(preservedId, 19f);
			sprite.SetPropertyBlock(block);

			var bridge = root.AddComponent<UnitVisualEffectBridge>();
			var tint = new Color(0.4f, 0.7f, 0.9f, 0.6f);
			bridge.SetTintColor(tint);
			bridge.SetBrightness(2f);
			bridge.SetBrightness(2.5f);
			sprite.GetPropertyBlock(block);
			Require(sprite.color == tint && shadow.color == Color.white, "Tint the Sprite vertices, excluding Shadow.");
			Require(block.GetFloat(preservedId) == 19f && block.GetFloat(brightnessId) == 2.5f, "Brightness preserves unrelated property-block values.");
			Require(sprite.sharedMaterial == spriteMaterial && sprite2.sharedMaterial == spriteMaterial
				&& mesh.sharedMaterial == spineMaterial, "Effects keep shared materials and avoid cloning.");
			Require(Mathf.Approximately(skeleton.Skeleton.R, tint.r) && Mathf.Approximately(skeleton.Skeleton.A, tint.a), "Tint the Spine skeleton.");
			mesh.GetPropertyBlock(block);
			Color meshBrightness = block.GetColor(colorId);
			if (meshBrightness.r == 0)
			{
				mesh.GetPropertyBlock(block, 0);
				meshBrightness = block.GetColor(colorId);
			}
			Require(Mathf.Approximately(meshBrightness.r, 2.5f) && Mathf.Approximately(meshBrightness.a, 1f), "Spine brightness fallback preserves material alpha.");

			bridge.SetPlaybackSpeed(0f);
			Require(skeleton.timeScale * skeleton.AnimationState.TimeScale == 0f, "Spine freeze halts playback.");
			bridge.SetPlaybackSpeed(1.6f);
			Require(Mathf.Approximately(skeleton.timeScale * skeleton.AnimationState.TimeScale, 1.6f), "Spine speed is applied exactly once.");
			Require(Mathf.Approximately(animator.GetFloat("Speed"), 1.6f) && animator.speed == 1f, "Animator keeps its authored Speed parameter contract.");

			bridge.SetSortingLayerAndOrder("Default", 100);
			Require(sprite2.sortingOrder - sprite.sortingOrder == 3 && mesh.sortingOrder - sprite.sortingOrder == 5
				&& shadow.sortingOrder == -10, "Preserve the relative order of Sprite and Spine renderers.");
			int sortedOrder = sprite.sortingOrder;
			bridge.SetSortingLayerAndOrder("Default", 0);
			Require(sprite.sortingOrder == sortedOrder, "Changing only the sorting layer preserves orders.");

			SpriteRenderer laterSprite = CreateChild(root.transform, "Dynamic child").AddComponent<SpriteRenderer>();
			laterSprite.sharedMaterial = spriteMaterial;
			bridge.RefreshRenderers();
			bridge.SetTintColor(Color.green);
			Require(laterSprite.color == Color.green, "Refresh notices runtime renderer changes.");
			Debug.Log("[E3 PASS] Sprite and Spine tint, flash, speed, sorting, dynamic refresh, and shared materials.");
		}
		finally
		{
			Object.DestroyImmediate(root);
			Object.DestroyImmediate(clip);
			Object.DestroyImmediate(animatorController);
			Object.DestroyImmediate(spriteMaterial);
			Object.DestroyImmediate(spineMaterial);
			Object.DestroyImmediate(skeletonData);
			Object.DestroyImmediate(skeletonJson);
		}
	}

	private static GameObject CreateChild(Transform parent, string name)
	{
		var instance = new GameObject(name);
		instance.transform.SetParent(parent, false);
		return instance;
	}

	private static void BuildSpineShaderBundle()
	{
		const string package = "Packages/com.esotericsoftware.spine.urp-shaders/Shaders";
		string[] paths = AssetDatabase.FindAssets("t:Shader", new[] { package })
			.Select(AssetDatabase.GUIDToAssetPath)
			.Where(path => path.EndsWith(".shader", StringComparison.Ordinal))
			.OrderBy(path => path, StringComparer.Ordinal)
			.ToArray();
		Require(paths.Length >= 14, "Locate the official Spine URP shader files.");
		string output = Port41VerificationPaths.Artifact("e3_spine_shader_bundle");
		Directory.CreateDirectory(output);
		var bundle = new AssetBundleBuild { assetBundleName = "spine-urp-ios-shaders", assetNames = paths };
		Require(BuildPipeline.BuildAssetBundles(output, new[] { bundle }, BuildAssetBundleOptions.ForceRebuildAssetBundle, BuildTarget.iOS) != null,
			"Spine URP shaders must compile into an iOS bundle.");
		foreach (string path in paths)
		{
			var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
			foreach (var message in ShaderUtil.GetShaderMessages(shader))
			{
				Require(message.severity != UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error, $"{shader.name}: {message.message}");
			}
		}
		Debug.Log($"[E3 SHADERS PASS] {paths.Length} Spine URP shader assets built for iOS.");
	}
}
