using System;
using UnityEngine;

public class SaveInfo : MonoBehaviour
{
	private const string PlayerFile = "playerData.json";
	private const string EndlessFile = "poolEndless.json";
	private AtomicJsonSaveStore store;

	public static SaveInfo Instance;

	private void Awake()
	{
		Instance = this;
		store = EvolutionSaveProfiles.Current.LegacySaves();
		LoadPlayerData();
		ReloadShootingWallet();
		LoadEndLessData();
		ReloadStarAdventureData();
		Application.quitting += SavePlayerData;
		Application.quitting += SaveEndlessData;
	}

	private void OnDestroy()
	{
		Application.quitting -= SavePlayerData;
		Application.quitting -= SaveEndlessData;
		if (Instance == this) Instance = null;
	}

	public bool SelectLocalPlayer(string id)
	{
		var profiles = EvolutionSaveProfiles.Current;
		if (profiles.SelectedId == id) return true;
		if (store == null || !store.TrySave(PlayerFile, CapturePlayerData())
			|| !store.TrySave(EndlessFile, CaptureEndlessData())
			|| !EvolutionModeSaves.Current.SaveStarAdventure(AdvantureConfig.data) || !profiles.Select(id))
			return false;

		store = profiles.LegacySaves();
		GameAPP.advLevelCompleted = new bool[128];
		GameAPP.clgLevelCompleted = new bool[256];
		GameAPP.gameLevelCompleted = new bool[128];
		GameAPP.survivalLevelCompleted = new bool[128];
		GameAPP.unlockMixPlant.Clear();
		GameAPP.exploreLevelCompleted.Clear();
		GameAPP.skinLevelCompleted.Clear();
		GameAPP.config = new GameConfig();
		GameAPP.difficulty = 2;
		GameAPP.gameSpeed = 1f;
		GameAPP.gameMusicVolume = 1f;
		GameAPP.gameSoundVolume = 1f;
		PlantsInLevel.plant = new int[1024];
		PlantsInLevel.boardData = new int[3];
		PlantsInLevel.maxRound = 0;
		PlantsInLevel.wave = 0;
		SaveMgr.plant = new int[1024];
		SaveMgr.boardData = new int[3];
		SaveMgr.travelData = new bool[5];
		SaveMgr.loadedSurvivalData = null;
		LoadPlayerData();
		ReloadShootingWallet();
		LoadEndLessData();
		ReloadStarAdventureData();
		return true;
	}

	private void LoadPlayerData()
	{
		var level = store.Load<LevelCompleted>(PlayerFile, out var source);
		if (!HasReadableSave(source)) return;
		GameAPP.advLevelCompleted = KeepAtLeast(level.advLevelCompleted, GameAPP.advLevelCompleted, 128);
		GameAPP.clgLevelCompleted = KeepAtLeast(level.clgLevelCompleted, GameAPP.clgLevelCompleted, 256);
		GameAPP.gameLevelCompleted = KeepAtLeast(level.gameLevelCompleted, GameAPP.gameLevelCompleted, 128);
		GameAPP.survivalLevelCompleted = KeepAtLeast(level.survivalLevelCompleted, GameAPP.survivalLevelCompleted, 128);
		level.ReadPlantUnlocks(GameAPP.unlockMixPlant);
		if (level.exploreLevelCompleted != null)
		{
			GameAPP.exploreLevelCompleted.Clear();
			foreach (int id in level.exploreLevelCompleted)
				GameAPP.exploreLevelCompleted.Add(id);
		}
		if (level.skinLevelCompleted != null)
		{
			GameAPP.skinLevelCompleted.Clear();
			GameAPP.skinLevelCompleted.UnionWith(level.skinLevelCompleted);
		}
		GameAPP.config = level.config ?? GameAPP.config ?? new GameConfig();
		GameAPP.config.EnsureDefaults();
		if (level.savedCardGroups != null)
		{
			GameAPP.config.savedCardGroups.Clear();
			foreach (var group in level.savedCardGroups)
			{
				if (group == null || string.IsNullOrEmpty(group.name)) continue;
				var copy = new SavedCardGroup { name = group.name, savedCards = new System.Collections.Generic.List<SavedCard>() };
				if (group.savedCards != null)
				{
					foreach (var card in group.savedCards)
					{
						if (card != null)
							copy.savedCards.Add(new SavedCard { plantType = card.plantType, extra = card.extra });
					}
				}
				GameAPP.config.savedCardGroups.Add(copy);
			}
		}
		GameAPP.difficulty = level.difficulty;
		GameAPP.gameSpeed = GameSpeedMgr.Normalize(level.gameSpeed);
		GameAPP.gameMusicVolume = level.gameMusicVolume;
		GameAPP.gameSoundVolume = level.gameSoundVolume;
	}

	private void ReloadShootingWallet()
	{
		GameAPP.config ??= new GameConfig();
		GameAPP.config.EnsureDefaults();
		GameLevel.RogueShooting.ShootingManager.RestoreShootingWallet(store, GameAPP.config.shootingData);
	}

	internal void LoadEndLessData()
	{
		var endless = store.Load<PoolEndless>(EndlessFile, out var source);
		if (!HasReadableSave(source)) return;
		PlantsInLevel.plant = KeepAtLeast(endless.plant, PlantsInLevel.plant, 1024);
		PlantsInLevel.boardData = KeepAtLeast(endless.boardData, PlantsInLevel.boardData, 3);
		PlantsInLevel.maxRound = endless.maxRound;
		PlantsInLevel.wave = Mathf.Max(0, endless.wave);
	}

	private static LevelCompleted CapturePlayerData()
	{
		var groups = GameAPP.config?.savedCardGroups;
		var savedGroups = groups != null ? new SavedCardGroup[groups.Count] : System.Array.Empty<SavedCardGroup>();
		if (groups != null)
		{
			for (int i = 0; i < groups.Count; i++)
			{
				var g = groups[i];
				if (g == null) continue;
				var copy = new SavedCardGroup { name = g.name, savedCards = new System.Collections.Generic.List<SavedCard>() };
				if (g.savedCards != null)
				{
					foreach (var card in g.savedCards)
					{
						if (card != null)
							copy.savedCards.Add(new SavedCard { plantType = card.plantType, extra = card.extra });
					}
				}
				savedGroups[i] = copy;
			}
		}
		var exploreIds = new int[GameAPP.exploreLevelCompleted.Count];
		GameAPP.exploreLevelCompleted.CopyTo(exploreIds);
		var skinIds = new int[GameAPP.skinLevelCompleted.Count];
		GameAPP.skinLevelCompleted.CopyTo(skinIds);
		var data = new LevelCompleted
		{
			isSaved = true,
			advLevelCompleted = GameAPP.advLevelCompleted,
			clgLevelCompleted = GameAPP.clgLevelCompleted,
			gameLevelCompleted = GameAPP.gameLevelCompleted,
			difficulty = GameAPP.difficulty,
			gameMusicVolume = GameAPP.gameMusicVolume,
			gameSoundVolume = GameAPP.gameSoundVolume,
			gameSpeed = GameAPP.gameSpeed,
			survivalLevelCompleted = GameAPP.survivalLevelCompleted,
			savedCardGroups = savedGroups,
			exploreLevelCompleted = exploreIds,
			skinLevelCompleted = skinIds,
			config = GameAPP.config
		};
		data.WritePlantUnlocks(GameAPP.unlockMixPlant);
		return data;
	}

	private static PoolEndless CaptureEndlessData() => new PoolEndless
	{
		plant = PlantsInLevel.plant,
		boardData = PlantsInLevel.boardData,
		maxRound = PlantsInLevel.maxRound,
		wave = PlantsInLevel.wave
	};

	public void SavePlayerData() => TrySavePlayerData();

	internal bool TrySavePlayerData(bool preservePrevious = true)
	{
		if (store == null) return false;
		bool saved = store.TrySave(PlayerFile, CapturePlayerData(), preservePrevious);
		if (saved) Debug.Log("Player data saved.");
		bool starSaved = AdvantureConfig.data == null || EvolutionModeSaves.Current.SaveStarAdventure(AdvantureConfig.data);
		return saved && starSaved;
	}

	public void ReloadStarAdventureData()
	{
		AdvantureConfig.LoadData(EvolutionModeSaves.Current.LoadStarAdventure());
		PlantDataManager.ReloadProfile();
	}

	public void SaveEndlessData() => store?.TrySave(EndlessFile, CaptureEndlessData());

	internal void ClearEndlessCheckpoint()
	{
		store?.TrySave(EndlessFile, CaptureEndlessData(), preservePrevious: false);
	}

	public void SaveSurvivalData(int level) => TrySaveLegacySurvivalData(level, preservePrevious: true);

	internal bool TrySaveLegacySurvivalData(int level, bool preservePrevious)
	{
		return store != null && store.TrySave(GetFileName(level), new Survival
		{
			plant = SaveMgr.plant,
			boardData = SaveMgr.boardData,
			travelData = SaveMgr.travelData
		}, preservePrevious);
	}

	internal void ClearTypedSurvivalCheckpoint(int level)
	{
		store?.TrySave(GetSurvivalFileName(level, -1), new SurvivalData(), preservePrevious: false);
	}

	public void LoadSurvivalData(int level)
	{
		if (store == null) return;
		var saved = store.Load<Survival>(GetFileName(level));
		SaveMgr.plant = KeepAtLeast(saved.plant, null, 1024);
		SaveMgr.boardData = KeepAtLeast(saved.boardData, null, 3);
		SaveMgr.travelData = KeepAtLeast(saved.travelData, null, 5);
	}

	private static bool HasReadableSave(JsonSaveSource source) =>
		source == JsonSaveSource.Primary || source == JsonSaveSource.Backup;

	private static T[] KeepAtLeast<T>(T[] stored, T[] defaults, int minimumLength)
	{
		if (stored == null) return defaults ?? new T[minimumLength];
		if (stored.Length < minimumLength) Array.Resize(ref stored, minimumLength);
		return stored;
	}

	public void SaveSurvivalData(SurvivalData data, int level, int id = -1)
	{
		if (data == null || store == null) return;
		store.TrySave(GetSurvivalFileName(level, id), data);
	}

	public SurvivalData GetSurvivalData(int level, int id = -1)
	{
		if (store == null) return null;
		var loaded = store.Load<SurvivalData>(GetSurvivalFileName(level, id), out var source);
		return HasReadableSave(source) ? loaded : null;
	}

	public SurvivalData GetSurvivalData(AdvantureLevel level, int id = -1) => GetSurvivalData((int)level, id);

	private const string CustomTravelFile = "survival-custom-travel-40.json";

	internal SurvivalData GetCustomTravelCheckpoint()
	{
		if (store == null) return null;
		var data = store.Load<SurvivalData>(CustomTravelFile, out var source);
		if (HasReadableSave(source))
			return HasCustomTravelBoard(data) ? data : null;
		if (source != JsonSaveSource.Missing) return null;

		// Earlier typed data can identify the route. The numeric legacy arrays
		// carry no mode or route identity.
		var legacy = GetSurvivalData((int)SurvivalLevel.CustomTravel);
		return HasCustomTravelBoard(legacy) ? legacy : null;
	}

	private static bool HasCustomTravelBoard(SurvivalData data) =>
		data?.boardData?.isBoardSaved == true && data.boardData.theCurrentSurvivalRound > 0
		&& data.travelData != null && TravelDictionary.travelPackages.ContainsKey(data.travelData.routeBossType);

	internal bool TrySaveCustomTravelCheckpoint(SurvivalData data, bool preservePrevious = true) =>
		store != null && store.TrySave(CustomTravelFile, data, preservePrevious);

	internal void ClearCustomTravelCheckpoint() =>
		TrySaveCustomTravelCheckpoint(new SurvivalData(), preservePrevious: false);

	private static string GetSurvivalFileName(int level, int id) =>
		id < 0 ? $"survival_{level}.json" : $"survival_{level}_{id}.json";

	private static string GetFileName(int level) => $"level{level}.json";

	private void OnApplicationPause(bool paused)
	{
		if (!paused) return;
		SavePlayerData();
		SaveEndlessData();
	}

	private void OnApplicationFocus(bool focused)
	{
		if (focused) return;
		SavePlayerData();
		SaveEndlessData();
	}

	public static string GetDataPath()
	{
		return Application.persistentDataPath;
	}

	public string GetPath(int level, int id = -1)
	{
		string fileName = GetSurvivalFileName(level, id);
		if (store != null) return store.FilePath(fileName);
		return System.IO.Path.Combine(GetDataPath(), fileName);
	}

	internal static void WriteJsonAtomically(string path, string jsonData)
	{
		if (string.IsNullOrEmpty(path)) return;
		string dir = System.IO.Path.GetDirectoryName(path);
		if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
		string tmp = path + ".tmp";
		System.IO.File.WriteAllText(tmp, jsonData ?? string.Empty);
		if (System.IO.File.Exists(path))
		{
			string bak = path + ".bak";
			try
			{
				System.IO.File.Replace(tmp, path, bak);
			}
			catch
			{
				try { System.IO.File.Copy(path, bak, true); } catch { }
				if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
				System.IO.File.Move(tmp, path);
			}
		}
		else
		{
			System.IO.File.Move(tmp, path);
		}
	}
}

