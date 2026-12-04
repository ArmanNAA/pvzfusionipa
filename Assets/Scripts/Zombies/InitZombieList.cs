using System.Collections.Generic;
using UnityEngine;

public partial class InitZombieList : MonoBehaviour
{
	public enum ZombietType
	{
		NormalZombie = 0,
		ConeZombie = 2,
		PolevaulterZombie = 3,
		BucketZombie = 4,
		PaperZombie = 5,
		DancePolZombie = 6,
		DancePolZombie2 = 7,
		DoorZombie = 8,
		FootballZombie = 9,
		JacksonZombie = 10,
		ZombieDuck = 11,
		ConeZombieDuck = 12,
		BucketZombieDuck = 13,
		SubmarineZombie = 14,
		ElitePaperZombie = 15,
		DriverZombie = 16,
		SnorkleZombie = 17,
		SuperDriver = 18,
		Dolphinrider = 19,
		DrownZombie = 20,
		DollDiamond = 21,
		DollGold = 22,
		DollSilver = 23,
		PeaShooterZombie = 100,
		CherryShooterZombie = 101,
		SuperCherryShooterZombie = 102,
		WallNutZombie = 103,
		CherryPaperZombie = 104,
		RandomZombie = 105,
		BucketNutZombie = 106,
		CherryNutZombie = 107,
		IronPeaZzombie = 108,
		TallNutFootballZombie = 109,
		RandomPlusZombie = 110,
		TallIceNutZombie = 111,
		SuperSubmarine = 200,
		JacksonDriver = 201,
		FootballDrown = 202,
		CherryPaperZ95 = 203
	}

	public enum ChallengeLevelName
	{
		Travel1 = 1,
		Travel2 = 2,
		Travel3 = 3,
		Travel4 = 4,
		Travel5 = 5,
		Travel6 = 6,
		SuperCherryShooter1 = 7,
		SuperCherryShooter2 = 8,
		SuperCherryShooter3 = 9,
		SuperChomper1 = 10,
		SuperChomper2 = 11,
		SuperChomper3 = 12,
		FlagDay = 13,
		FlagPlantZombie = 14,
		FlagRandomPlant = 15,
		FlagRandomZombie = 16,
		FlagRandomAll = 17,
		FlagNight = 18,
		SuperHypno1 = 19,
		SuperHypno2 = 20,
		SuperHypno3 = 21,
		SuperFume1 = 22,
		SuperFume2 = 23,
		SuperFume3 = 24,
		ScaredDream = 25,
		FlagDream = 26,
		FlagElite = 27,
		PolDance = 28,
		PuffTime = 29,
		PaperBattle = 30,
		SuperTorch = 31,
		SuperKelp = 32,
		FlagPool = 33,
		DriverBattle = 34,
		TowerDefense = 35,
		TowerDefense2 = 36,
		Doll = 37,
		Column = 38,
		SuperPresent = 39
	}

	public enum ZombieStatus
	{
		Default = 0,
		Dying = 1,
		Pol_run = 2,
		Pol_jump = 3,
		Paper_lookPaper = 4,
		Paper_losePaper = 5,
		Paper_angry = 6,
		Snokle_inWater = 7,
		Dolphinrider_fast = 8,
		Dolphinrider_jump = 9
	}

	private static int multiplier = 1;

	public static int theMaxWave;

	public static int[,] zombieList = new int[50, 101];

	public static int[] zombieTypeList = new int[64];

	private static readonly SparseAssetMap<bool> allowZombieTypeSpawn = new SparseAssetMap<bool>();

	private static int zombiePoint;

	private static readonly int[] EarlyEvolutionZombies = { 55, 49, 50, 47, 28, 32 };

	private static readonly int[] MidEvolutionZombies = { 26, 66, 35, 53 };

	private static readonly int[] LateEvolutionZombies = { 35, 38, 43 };

	// Read at spawn time so a mid-level toggle does not rewrite the original wave table.
	internal static IEnumerable<int> GetExtendedWaveCandidates(int wave, int maxWave)
	{
		if (!EvolutionModeDirector.ExtendedWavesEnabled || wave < 3 || wave > maxWave
			|| (GameAPP.theBoardType == (int)LevelType.Challenge && GameAPP.theBoardLevel == (int)ChallengeLevel.MaLiang))
			yield break;

		yield return EarlyEvolutionZombies[(wave - 3) % EarlyEvolutionZombies.Length];
		if (wave >= 5)
			yield return MidEvolutionZombies[(wave - 5) % MidEvolutionZombies.Length];

		int lateWave = Mathf.Max(7, Mathf.CeilToInt(maxWave * .75f));
		if (wave >= lateWave)
			yield return LateEvolutionZombies[(wave - lateWave) % LateEvolutionZombies.Length];

		if (wave % 4 == 0)
			yield return 51; // SnowDrown enters only when a water lane is available.

		if (wave == maxWave && maxWave >= 7)
			yield return 46;
		else if (wave == lateWave)
			yield return 44;

		// Board applies the same water-lane admission check to this additional boss.
		if (wave == maxWave && maxWave >= 10)
			yield return 339;
	}

	private static readonly Dictionary<int, int> zombieWeights = new Dictionary<int, int>
	{
		{ 0, 4000 },
		{ 2, 3000 },
		{ 4, 2000 },
		{ 8, 2000 },
		{ 5, 2000 },
		{ 3, 2000 },
		{ 17, 1500 },
		{ 100, 1500 },
		{ 19, 1000 },
		{ 9, 1000 },
		{ 101, 1000 },
		{ 103, 1000 },
		{ 107, 750 },
		{ 20, 750 },
		{ 6, 750 },
		{ 16, 750 },
		{ 105, 4000 },
		{ 23, 750 },
		{ 14, 500 },
		{ 18, 500 },
		{ 111, 500 },
		{ 108, 500 },
		{ 106, 500 },
		{ 22, 500 },
		{ 104, 300 },
		{ 110, 3000 },
		{ 215, 2000 },
		{ 15, 300 },
		{ 109, 300 },
		{ 10, 300 },
		{ 21, 300 },
		{ 200, 1000 },
		{ 201, 1000 },
		{ 202, 1000 },
		{ 203, 1000 }
	};

	private static readonly List<int> zombieInLandNormal = new List<int>
	{
		2, 4, 8, 5, 3, (int)ZombieType.BucketPolevaulterZombie, 100, 9, 101, 103, 107,
		16, 111, 108, 106, 24, 25, 28, 32, 31, 33, 45
	};

	private static readonly List<int> zombieInLandHard = new List<int>
	{
		4, 9, 101, 103, 107, 20, 6, 16, 18, 111,
		108, 106, 104, 15, 109, 10, 21, 24, 25, 26,
		28, 29, 119, 30, 32, 31, 35, 36, 112, 38, 39, 40, 34, 33, 45
	};

	private static readonly List<int> zombieInPoolNormal = new List<int>
	{
		2, 4, 8, 5, 3, (int)ZombieType.BucketPolevaulterZombie, 100, 9, 101, 103, 107,
		16, 111, 108, 106, 17, 19, 24, 25, 28, 32, 31, 33, 113, 45
	};

	private static readonly List<int> zombieInPoolHard = new List<int>
	{
		4, 9, 17, 19, 14, 101, 103, 107, 20, 6,
		16, 18, 111, 108, 106, 104, 15, 109, 10, 21,
		24, 25, 26, 28, 27, 29, 119, 30, 32, 31, 35, 36, 112, 38, 39, 40, 33, 34, 113, 45
	};

	private static readonly List<int> zombieInTravel = new List<int>
	{
		210, 201, 202, 203, 204, 205, 208, 209, 216, 225, 207, 226
	};

	private static List<int> GetRandomZombiesFromLandNormal()
	{
		List<int> list = new List<int>();
		List<int> list2 = new List<int>(zombieInLandNormal);
		for (int i = 0; i < 5; i++)
		{
			if (list2.Count <= 0)
			{
				break;
			}
			int index = Random.Range(0, list2.Count);
			list.Add(list2[index]);
			list2.RemoveAt(index);
		}
		return list;
	}

	private static List<int> GetRandomZombiesFromLandHard()
	{
		List<int> list = new List<int>();
		List<int> list2 = new List<int>(zombieInLandHard);
		int num = Random.Range(7, 11);
		for (int i = 0; i < num; i++)
		{
			if (list2.Count <= 0)
			{
				break;
			}
			int index = Random.Range(0, list2.Count);
			list.Add(list2[index]);
			list2.RemoveAt(index);
		}
		return list;
	}

	private static List<int> GetRandomZombiesFromPoolNormal()
	{
		List<int> list = new List<int>();
		List<int> list2 = new List<int>(zombieInPoolNormal);
		for (int i = 0; i < 5; i++)
		{
			if (list2.Count <= 0)
			{
				break;
			}
			int index = Random.Range(0, list2.Count);
			list.Add(list2[index]);
			list2.RemoveAt(index);
		}
		return list;
	}

	private static List<int> GetRandomZombiesFromPoolHard()
	{
		List<int> list = new List<int>();
		List<int> list2 = new List<int>(zombieInPoolHard);
		int num = Random.Range(7, 11);
		for (int i = 0; i < num; i++)
		{
			if (list2.Count <= 0)
			{
				break;
			}
			int index = Random.Range(0, list2.Count);
			list.Add(list2[index]);
			list2.RemoveAt(index);
		}
		return list;
	}

	private static List<int> GetRandomZombiesFromTravel()
	{
		var candidates = zombieInTravel.FindAll(IsZombiePrefabReady);
		var picks = new List<int>();
		// The land picker rolls its stopping threshold after each draw.
		for (int i = 0; candidates.Count > 0 && i < Random.Range(5, 9); i++)
		{
			int index = Random.Range(0, candidates.Count);
			picks.Add(candidates[index]);
			candidates.RemoveAt(index);
		}
		return picks;
	}

	public static void InitZombie(int theLevelType, int theLevelNumber, int theSurvivalRound = 0)
	{
		var activeBoard = Board.Instance;
		var levelType = (LevelType)theLevelType;
		bool isSurvival = levelType == LevelType.Survival;
		bool isChallenge = levelType == LevelType.Challenge;
		bool travel1 = isChallenge && theLevelNumber == (int)ChallengeLevel.Travel1;
		bool isMaLiang = isChallenge && theLevelNumber == (int)ChallengeLevel.MaLiang;
		bool fruitNinja2 = (isChallenge && theLevelNumber == (int)ChallengeLevel.FruitNinjia2)
			|| (activeBoard != null && activeBoard.boardTag.isFruitNinjia2);
		bool fruitNinja = fruitNinja2 || (isChallenge && theLevelNumber == (int)ChallengeLevel.FruitNinjia)
			|| (activeBoard != null && activeBoard.boardTag.isFruitNinjia);
		bool midMap = activeBoard != null && activeBoard.boardTag.isMidMap;
		bool isColumn = (activeBoard != null && activeBoard.boardTag.isColumn)
			|| (isChallenge && theLevelNumber == (int)ChallengeLevel.Column);
		bool rogueShooting = activeBoard != null && activeBoard.boardTag.rogueShooting;
		bool shooting = rogueShooting || (activeBoard != null && activeBoard.boardTag.isShooting);
		bool playerShooting = (isChallenge && theLevelNumber == (int)ChallengeLevel.PlayerShooting)
			|| (activeBoard != null && activeBoard.boardTag.playerShooting);
		bool wheatProtection = isChallenge && theLevelNumber == (int)ChallengeLevel.WheatProtection;
		bool endless = activeBoard != null && activeBoard.boardTag.isEndless;
		int survivalRound = Mathf.Max(1, theSurvivalRound);

		theMaxWave = 10;
		switch (levelType)
		{
		case LevelType.Advanture:
			InitAdvWave(theLevelNumber);
			break;
		case LevelType.Challenge:
			InitChallengeWave(theLevelNumber);
			break;
		case LevelType.Survival:
			InitSurvivalWave(theLevelNumber, survivalRound);
			break;
		case LevelType.TowerLevel:
			theMaxWave = TowerData.GetWave(theLevelNumber);
			break;
		}
		GameLevel.LevelManager.TryGetLevelData(levelType, theLevelNumber, out var levelData);
		bool isRogueTravel = levelData is TravelRogueLevelData || (activeBoard != null && TravelRogueManager.IsLevel);
		int authoredWaves = levelData?.MaxWave ?? 0;
		// Travel1 keeps its authored ten-wave limit. Its roster is initialized below.
		bool useChallengeWaveTable = isChallenge && theLevelNumber >= 2 && theLevelNumber <= 39;
		if (travel1) theMaxWave = 10;
		else if (authoredWaves > 0 && !useChallengeWaveTable) theMaxWave = Mathf.Clamp(authoredWaves, 1, 1024);
		if (levelType == LevelType.NewAdvanture && theLevelNumber >= 1 && theLevelNumber <= 9)
			theMaxWave = theLevelNumber <= 2 ? 10 : theLevelNumber <= 4 ? 20 : theLevelNumber <= 6 ? 30 : 40;
		if (levelType == LevelType.Advanture && GameAPP.advantureZhouMu > 1)
			theMaxWave += 10;
		if (activeBoard != null) activeBoard.theMaxWave = theMaxWave;

		int slotCount = Lawnf.TravelDebuff(1006) || (activeBoard != null && activeBoard.boardTag.isBigMap)
			? 100 : midMap ? 75 : 50;
		if (Lawnf.TravelDebuff(TravelDebuff.精英部队)) slotCount /= 2;
		// The PC accepts the entry at the limit before rejecting further additions.
		slotCount++;
		InitList(slotCount);
		bool usesSurvivalPool = isSurvival && theLevelNumber >= 1
			&& theLevelNumber < (int)SurvivalLevel.OriginalEndless && !isRogueTravel;
		// A legacy DrawCards roster may still be registered under Challenge 1.
		var spawnZombies = usesSurvivalPool || travel1 ? null : levelData?.SpawnZombies;
		if (travel1)
			LandHard();
		else if (spawnZombies != null && spawnZombies.Count > 0)
			AllowZombies(spawnZombies);
		else if (isSurvival || theSurvivalRound > 0)
			SurvivalZombieTypeSpawn(theLevelNumber, survivalRound);
		else
			SetAllowZombieTypeSpawn(theLevelType, theLevelNumber, levelData);

		bool anyAllowed = false;
		foreach (int id in allowZombieTypeSpawn.GetRegisteredIds())
		{
			if (allowZombieTypeSpawn[id] && IsZombiePrefabReady(id))
			{
				anyAllowed = true;
				break;
			}
		}
		if (!anyAllowed)
		{
			if (isChallenge)
			{
				AllowDay();
				AllowNight();
			}
			else
			{
				AllowAll();
			}
		}

		multiplier = GameAPP.difficulty switch
		{
			0 => 1,
			1 => 3,
			2 => 5,
			3 => 7,
			_ => 10
		};
		if (levelType == LevelType.TowerLevel ||
			(activeBoard != null && (activeBoard.isTowerDefense || activeBoard.boardTag.isTowerDefence)))
			multiplier /= 2;
		float cfgMult = activeBoard != null && activeBoard.config != null
			? activeBoard.config.zombieCountMultiplier : 0f;
		if (fruitNinja && !(isChallenge && theLevelNumber == 202)) cfgMult = Mathf.Max(5f, cfgMult);
		if (cfgMult > 0f) multiplier = (int)(multiplier * cfgMult);
		if (midMap) multiplier = (int)(multiplier * 1.5f);
		if (activeBoard != null && activeBoard.boardTag.smallZombie) multiplier *= 3;

		if (isChallenge && activeBoard != null && (activeBoard.boardTag.billiardBall || activeBoard.boardTag.isBrick))
		{
			BuildBallChallengeWaves();
			return;
		}

		var spawnConfig = levelData?.SpawnConfig;
		int overBudgetZombie = -1;
		// Use the requested level so boardless callers follow the same substitution rules.
		if ((activeBoard != null && activeBoard.boardTag.isSuperRandom)
			|| (isChallenge && (theLevelNumber == 16 || theLevelNumber == 17 || theLevelNumber == 39
				|| isMaLiang || theLevelNumber == (int)ChallengeLevel.AskFightZombie)))
		{
			overBudgetZombie = 105;
		}
		else if (isChallenge && (theLevelNumber == 8 || theLevelNumber == 11 || theLevelNumber == 14))
		{
			overBudgetZombie = 100;
		}
		else if (levelType == LevelType.Advanture || levelType == LevelType.Explore || allowZombieTypeSpawn[0])
		{
			overBudgetZombie = 0;
		}

		bool ordinaryFlagWave = (activeBoard != null ? activeBoard.sceneType : levelData?.SceneType) != SceneType.NightSnow;
		for (int wave = 1; wave <= theMaxWave; wave++)
		{
			long rawPoints = (isSurvival ? wave + (survivalRound - 1L) * 10 : wave) * multiplier;
			if (isSurvival && theLevelNumber == 22 && survivalRound > 1) rawPoints /= 2;
			long wavePoints = isColumn ? rawPoints * 2 : rawPoints / 3;
			zombiePoint = (int)System.Math.Min(int.MaxValue / 2, System.Math.Max(1L, wavePoints));

			if (wave % 10 == 0)
			{
				if (ordinaryFlagWave)
				{
					int flagZombie = (int)ZombieType.FlagZombie;
					if (IsZombiePrefabReady(flagZombie)) AddZombieToList(flagZombie, wave);
					else if (allowZombieTypeSpawn[0] && IsZombiePrefabReady(0)) AddZombieToList(0, wave);
				}
				if (allowZombieTypeSpawn[70] && IsZombiePrefabReady(70)) AddZombieToList(70, wave);
				if (allowZombieTypeSpawn[63] && IsZombiePrefabReady(63)) AddZombieToList(63, wave);
				if (allowZombieTypeSpawn[254] && IsZombiePrefabReady(254)) AddZombieToList(254, wave);
				zombiePoint *= 2;
				UltimateBoss(wave);
			}

			List<int> finalRoster = null;
			int lastSlot = slotCount - 1;
			if (wave == theMaxWave && !isRogueTravel)
			{
				finalRoster = allowZombieTypeSpawn.GetRegisteredIds();
				finalRoster.RemoveAll(id => !allowZombieTypeSpawn[id] || !IsZombiePrefabReady(id)
					|| TypeMgr.IsLeaderZombie((ZombieType)id) || !IsInSpawnWindow(spawnConfig, id, wave));
				if (!isMaLiang) lastSlot -= finalRoster.Count;
			}
			int replacement = IsInSpawnWindow(spawnConfig, overBudgetZombie, wave) ? overBudgetZombie : -1;
			while (zombiePoint > 0 && lastSlot >= 0 && zombieList[lastSlot, wave] == -1)
			{
				int zombie = -1;
				for (int attempt = 0; attempt < 1000; attempt++)
				{
					zombie = PickZombie(spawnConfig, wave);
					if (TypeMgr.IsLeaderZombie((ZombieType)zombie) && IsZombiePrefabReady(0)) zombie = 0;
					if (zombie == 215 && wave < theMaxWave * 3 / 10 && !endless && IsZombiePrefabReady(110))
						zombie = 110;
					if (zombie == 254 && IsZombiePrefabReady(204)) zombie = 204;
					else if (zombie == 63 && IsZombiePrefabReady(45)) zombie = 45;
					else if (zombie == 70 && IsZombiePrefabReady(69)) zombie = 69;

					int modeZombie = -1;
					if (fruitNinja2)
						modeZombie = (int)FruitNinjaManager.GetZombieType(wave);
					else if (isRogueTravel)
						modeZombie = (int)TravelRogueManager.GetSpawnZombie(wave);
					else if (rogueShooting)
						modeZombie = (int)GameLevel.RogueShooting.ShootingManager.GetZombieType(wave, 5);
					else if (playerShooting)
						modeZombie = (int)PlayerShootingManager.GetZombieType(wave / 2, (ZombieType)zombie);
					if (IsZombiePrefabReady(modeZombie)) zombie = modeZombie;
					if (zombie < 0) break;

					var type = (ZombieType)zombie;
					bool rejected;
					if (shooting)
						rejected = ShootingLimit(type, wave);
					else if (wheatProtection)
						rejected = WheatProtectionLimit(type, wave);
					else
						rejected = !isRogueTravel && wave < 10 && GameAPP.difficulty != 5 && TypeMgr.EliteZombie(type);
					if (!rejected) break;
				}
				// An empty spawn window leaves the remaining slots free. A fully restricted
				// roster uses the last ready pick after the retry cap.
				if (zombie < 0) break;
				int cost = AddZombieToList(zombie, wave, replacement);
				zombiePoint -= Mathf.Max(1, cost);
			}

			if (finalRoster != null)
			{
				foreach (int id in finalRoster)
				{
					zombiePoint = 20;
					AddZombieToList(id, wave);
				}
				zombiePoint = -1;
			}
		}
	}

	private static void BuildBallChallengeWaves()
	{
		var roster = new List<(ZombieType type, int cost, int weight)>();
		foreach (int id in allowZombieTypeSpawn.GetRegisteredIds())
		{
			if (!allowZombieTypeSpawn[id] || !IsZombiePrefabReady(id) || !TypeConfiguration.TryGetZombieAsset(id, out var asset)
				|| !asset.HasStats || asset.Data == null || asset.Data.summonLevel <= 0)
				continue;
			roster.Add(((ZombieType)id, asset.Data.summonLevel, asset.Data.summonWeight));
		}

		int slotCount = zombieList.GetLength(0);
		bool hasFlagZombie = IsZombiePrefabReady((int)ZombieType.FlagZombie);
		for (int wave = 1; wave <= theMaxWave; wave++)
		{
			int points = Mathf.Max(1, wave * multiplier / 3);
			int slot = 0;
			if (wave % 10 == 0)
			{
				if (hasFlagZombie) RecordWaveZombie((int)ZombieType.FlagZombie, wave, slot++);
				points *= 2;
			}
			var candidates = roster.FindAll(candidate => !TypeMgr.IsLeaderZombie(candidate.type)
				&& (wave >= 10 || GameAPP.difficulty == 5 || !TypeMgr.EliteZombie(candidate.type))
				&& candidate.weight > 0);
			int totalWeight = 0;
			foreach (var candidate in candidates) totalWeight += candidate.weight;
			while (points > 0 && slot < slotCount)
			{
				if (totalWeight == 0)
				{
					if (IsZombiePrefabReady(0)) RecordWaveZombie(0, wave, slot++);
					break;
				}
				int roll = Random.Range(0, totalWeight);
				foreach (var candidate in candidates)
				{
					roll -= candidate.weight;
					if (roll >= 0) continue;
					RecordWaveZombie((int)candidate.type, wave, slot++);
					points -= candidate.cost;
					break;
				}
			}
			if (wave == theMaxWave)
			{
				foreach (var candidate in roster)
				{
					if (slot >= slotCount) break;
					if (candidate.cost <= 20 && !TypeMgr.IsLeaderZombie(candidate.type))
						RecordWaveZombie((int)candidate.type, wave, slot++);
				}
			}
		}
	}

	private static void RecordWaveZombie(int id, int wave, int slot)
	{
		zombieList[slot, wave] = id;
		if (System.Array.IndexOf(zombieTypeList, id) >= 0) return;
		int index = System.Array.IndexOf(zombieTypeList, -1);
		if (index >= 0) zombieTypeList[index] = id;
	}

	private static void InitList(int slotCount)
	{
		int waveCount = Mathf.Max(zombieList.GetLength(1), theMaxWave + 1);
		if (zombieList.GetLength(0) != slotCount || zombieList.GetLength(1) != waveCount)
			zombieList = new int[slotCount, waveCount];
		for (int slot = 0; slot < slotCount; slot++)
		{
			for (int wave = 0; wave < waveCount; wave++)
				zombieList[slot, wave] = -1;
		}
		for (int i = 0; i < zombieTypeList.Length; i++)
			zombieTypeList[i] = -1;
		zombiePoint = 0;
		allowZombieTypeSpawn.Clear();
	}

	private static bool IsInSpawnWindow(SpawnZombieConfig config, int id, int wave)
	{
		return config?.minWaveSpawnConfig == null
			|| !config.minWaveSpawnConfig.TryGetValue((ZombieType)id, out var window)
			|| (wave >= window.minWave && (window.maxWave <= 0 || wave <= window.maxWave));
	}

	private static int PickZombie(SpawnZombieConfig config = null, int wave = 0)
	{
		var weighted = new List<(int id, int weight)>();
		int totalWeight = 0;
		foreach (int id in allowZombieTypeSpawn.GetRegisteredIds())
		{
			if (!allowZombieTypeSpawn[id] || !IsInSpawnWindow(config, id, wave) || !IsZombiePrefabReady(id))
				continue;

			var data = ZombieDataManager.GetZombieData((ZombieType)id);
			int weight = data != null ? data.summonWeight
				: zombieWeights.TryGetValue(id, out int legacyWeight) ? legacyWeight : 1000;
			if (weight <= 0) continue;
			weighted.Add((id, weight));
			totalWeight += weight;
		}

		if (totalWeight == 0) return -1;
		int roll = Random.Range(0, totalWeight);
		foreach (var (id, weight) in weighted)
		{
			roll -= weight;
			if (roll < 0) return id;
		}
		return -1;
	}

	private static int AddZombieToList(int zombieType, int wave, int overBudgetZombie = -1)
	{
		int cost = GetPoint((ZombieType)zombieType);
		if (cost <= 0)
		{
			cost = zombieType switch
			{
				2 or 100 => 2,
				3 or 8 or 17 or 101 => 3,
				4 or 5 or 9 or 19 or 23 or 103 or 105 or 110 => 4,
				16 or 22 or 106 or 107 or 108 or 111 or 200 or 201 or 202 or 203 or 215 => 5,
				6 or 14 or 15 or 18 or 20 or 21 => 6,
				10 or 104 or 109 => 7,
				_ => 1
			};
		}
		if (cost > zombiePoint && IsZombiePrefabReady(overBudgetZombie))
			zombieType = overBudgetZombie;

		if (!IsZombiePrefabReady(zombieType))
		{
			foreach (int id in allowZombieTypeSpawn.GetRegisteredIds())
			{
				if (!allowZombieTypeSpawn[id] || !IsZombiePrefabReady(id)) continue;
				zombieType = id;
				break;
			}
			if (!IsZombiePrefabReady(zombieType))
			{
				if (!IsZombiePrefabReady(0)) return cost;
				zombieType = 0;
			}
		}

		for (int slot = 0; slot < zombieList.GetLength(0); slot++)
		{
			if (zombieList[slot, wave] != -1) continue;
			RecordWaveZombie(zombieType, wave, slot);
			break;
		}
		return cost;
	}

	// PC WaveManager tables at RVAs 0x9615DC and 0x961730.
	private static void InitAdvWave(int level)
	{
		theMaxWave = level switch
		{
			4 or 5 or 6 or 13 or 14 or 15 or 21 or 22 or 30 or 31 or 39 or 40 => 20,
			7 or 8 or 9 or 16 or 17 or 18 or 23 or 24 or 32 or 33 or 41 or 42 => 30,
			25 or 26 or 27 or 34 or 35 or 36 or 43 or 44 or 45 => 40,
			_ => 10
		};
	}

	private static void InitChallengeWave(int level)
	{
		theMaxWave = level switch
		{
			7 or 8 or 10 or 11 or 19 or 20 or 22 or 23 or 86 => 30,
			1 or 2 or 3 or 4 or 5 or 6 or 9 or 12 or 21 or 24 or 25 or 28 or 31 or 32 or 34 or 35 or 36 or 38
				or 40 or 42 or 44 or 45 or 46 or 50 or 51 or 54 or 55 or 56 or 58 or 60 or 61 or 62 or 65 or 66
				or 67 or 70 or 71 or 72 or 74 or 75 or 76 or 78 or 79 or 82 or 84 or 89 or 90 or 91 or 92 or 94
				or 100 or 101 or 106 or 107 or 108 or 111 or 113 or 117 or 118 or 121 or 125 or 128 or 130 or 134
				or 135 or 144 or 150 or 159 or 161 or 162 or 165 or 170 or 173 => 40,
			43 or 47 or 49 or 64 or 98 => 50,
			13 or 14 or 15 or 16 or 17 or 18 or 26 or 27 or 33 or 39 or 41 or 48 or 57 or 68 or 69 or 73 or 80
				or 81 or 83 or 85 or 87 or 88 or 93 or 95 or 96 or 97 or 104 or 105 or 109 or 110 or 112 or 114
				or 119 or 120 or 136 or 138 or 148 or 151 or 152 or 153 or 154 or 155 or 156 or 157 or 158 or 167
				or 168 or 169 or 174 => 100,
			143 => GameAPP.difficulty <= 1 ? 90 : 100,
			145 => 200,
			149 => 1000,
			172 => 10,
			_ => 20
		};
	}

	private static void InitSurvivalWave(int level, int round)
	{
		int roundCap;
		switch ((SurvivalLevel)level)
		{
		case SurvivalLevel.DayHard:
		case SurvivalLevel.NightHard:
		case SurvivalLevel.PoolHard:
		case SurvivalLevel.FogHard:
		case SurvivalLevel.RoofHard:
			theMaxWave = 20;
			roundCap = 5;
			break;
		case SurvivalLevel.PoolEndless:
		case SurvivalLevel.EndlessTower:
		case SurvivalLevel.EndlessSuperRandom:
		case SurvivalLevel.DayEndless:
		case SurvivalLevel.NightEndless:
		case SurvivalLevel.FogEndless:
		case SurvivalLevel.RoofEndless:
		case SurvivalLevel.SnowEndless:
		case SurvivalLevel.EndlessTravel:
		case SurvivalLevel.EndlessReversePool:
		case SurvivalLevel.EndlessBigPool:
		case SurvivalLevel.EndlessRoofPool:
		case SurvivalLevel.TowerDayEndless:
		case SurvivalLevel.TowerNightEndless:
		case SurvivalLevel.EndlessPool_crisis:
		case SurvivalLevel.OriginalEndless:
			theMaxWave = 20;
			roundCap = int.MaxValue;
			break;
		case SurvivalLevel.UltimateEndless:
			theMaxWave = round <= 15 ? 10 : 20;
			roundCap = int.MaxValue;
			break;
		case SurvivalLevel.ClassicTravel:
		case SurvivalLevel.Travel2:
		case SurvivalLevel.Travel_hell:
		case SurvivalLevel.RandomTravel:
		case SurvivalLevel.Travel_curse:
		case SurvivalLevel.Travel_hell2:
		case SurvivalLevel.Travel_curse2:
		case SurvivalLevel.Travel_invest:
		case SurvivalLevel.Travel_invest2:
			theMaxWave = 20;
			roundCap = 21;
			break;
		case SurvivalLevel.TravelRound:
			theMaxWave = 20;
			roundCap = 22;
			break;
		case SurvivalLevel.QuickTravel:
			theMaxWave = 20;
			roundCap = 7;
			break;
		case SurvivalLevel.CustomTravel:
			theMaxWave = 20;
			return;
		default:
			theMaxWave = 10;
			roundCap = 5;
			break;
		}
		if (Board.Instance != null) Board.Instance.theSurvivalMaxRound = roundCap;
	}

	private static bool IsZombiePrefabReady(int zombieType)
	{
		if (zombieType < 0 || GameAPP.zombiePrefab == null)
		{
			return false;
		}
		return GameAPP.zombiePrefab.TryGetValue(zombieType, out GameObject prefab) && prefab != null;
	}

	private static void AllowZombieIfReady(int zombieType)
	{
		if (IsZombiePrefabReady(zombieType))
		{
			allowZombieTypeSpawn[zombieType] = true;
		}
	}

	private static void DisallowZombie(int zombieType)
	{
		if (zombieType >= 0)
		{
			allowZombieTypeSpawn[zombieType] = false;
		}
	}

	private static void SurvivalZombieTypeSpawn(int theLevelNumber, int theRound)
	{
		if (theLevelNumber == 31 || theLevelNumber == 32)
		{
			AllowZombies(TowerData.GetEndlessType((SurvivalLevel)theLevelNumber, theRound));
			return;
		}
		if (theLevelNumber == 33)
		{
			if (theRound == 1)
			{
				AllowRange(0, 2, 4);
			}
			else
			{
				var sandZombies = EndlessData.GetSandZombieTypes(Mathf.Max(1, theRound));
				if (sandZombies != null && sandZombies.Count > 0)
					AllowZombies(sandZombies);
				else
				{
					PoolHard();
					TravelWater();
				}
			}
			return;
		}
		if (theLevelNumber == 15)
		{
			if (theRound <= 5) AllowZombieIfReady(105);
			AllowZombieIfReady(110);
			if (theRound >= 2) AllowZombieIfReady(215);
			return;
		}

		var board = Board.Instance;
		if ((board != null && (board.boardTag.isTravel || board.isTravel))
			|| theLevelNumber == 12 || theLevelNumber == 24 || theLevelNumber == 25 || theLevelNumber == 26)
		{
			var scene = board != null ? board.sceneType : (SceneType)UIMgr.GetSceneType((int)LevelType.Survival, theLevelNumber);
			if (theLevelNumber == (int)SurvivalLevel.Travel2)
				AllowTravel2Roster(theRound, scene);
			else
				SetTravelZombie(theLevelNumber, theRound, scene);
			return;
		}

		if (theRound == 1)
		{
			AllowRange(0, 2, 4);
			return;
		}
		if (theRound == 2)
		{
			switch (Random.Range(0, 3))
			{
			case 0:
				AllowRange(0, 2, 8, 4, 106);
				break;
			case 1:
				AllowRange(0, 2, 3, 6, 10);
				break;
			default:
				AllowRange(0, 2, 5, 104, 15);
				break;
			}
			return;
		}

		AllowZombieIfReady(4);
		switch ((SurvivalLevel)theLevelNumber)
		{
		case SurvivalLevel.DayNormal:
		case SurvivalLevel.NightNormal:
		case SurvivalLevel.RoofNormal:
			LandNormal();
			break;
		case SurvivalLevel.PoolNormal:
		case SurvivalLevel.FogNormal:
			PoolNormal();
			break;
		case SurvivalLevel.SnowEndless:
			LandHard();
			SnowHard();
			break;
		case SurvivalLevel.UltimateEndless:
			PoolHard();
			if (theRound > 15) TravelWater();
			if (theRound >= 30)
			{
				TravelWater();
				if (theRound % 5 == 0) TravelUltimate(2);
			}
			break;
		case SurvivalLevel.PoolHard:
		case SurvivalLevel.PoolEndless:
		case SurvivalLevel.FogHard:
		case SurvivalLevel.FogEndless:
		case SurvivalLevel.EndlessReversePool:
		case SurvivalLevel.EndlessBigPool:
		case SurvivalLevel.EndlessRoofPool:
			PoolHard();
			break;
		default:
			LandHard();
			break;
		}
	}

	// Travel2 and QuickTravel have separate land groups in the PC roster dispatcher.
	private static readonly int[][] Travel2LandGroups =
	{
		new[] { 0, 2, 4, 8, 210 },
		new[] { 4, 9, 16, 15, 30, 36, 112, 34, 104 },
		new[] { 5, 203, 104, 15, 9, 204, 109, 21 },
		new[] { 10, 207, 6, 3, 20, 202 },
		new[] { 16, 201, 18, 40, 210, 203 },
		new[] { 102, 203, 104, 112, 26, 205, 209, 24, 30, 208 },
		new[] { 26, 205, 25, 29, 28, 208, 202, 204 },
		new[] { 10, 207, 34, 209, 208, 40, 210, 33 },
		new[] { 35, 38, 39, 36, 16, 201, 18, 203, 209 },
		new[] { 112, 29, 26, 30, 28, 204, 201, 203, 202 }
	};

	private static void AllowTravel2Roster(int round, SceneType scene)
	{
		if (round <= 2)
		{
			AllowRange(Travel2LandGroups[round - 1]);
			return;
		}
		if (round >= 15)
		{
			AllowRange(Travel2LandGroups[9]);
			AllowZombieIfReady(212);
			return;
		}
		int group = Random.Range(2, 10);
		AllowRange(Travel2LandGroups[group]);
		if (scene == SceneType.Travel_roof)
		{
			int second = Random.Range(2, 9);
			if (second >= group) second++;
			AllowRange(Travel2LandGroups[second]);
			DisallowZombie(201);
			AllowZombieIfReady(210);
		}
		else if (scene == SceneType.Pool || scene == SceneType.NightPool || scene == SceneType.ReversalPool)
			TravelWaterGroup(Random.Range(0, 2));
	}

	private static void LandNormal()
	{
		foreach (int item in GetRandomZombiesFromLandNormal())
		{
			AllowZombieIfReady(item);
		}
	}

	private static void LandHard()
	{
		foreach (int item in GetRandomZombiesFromLandHard())
		{
			AllowZombieIfReady(item);
		}
	}

	private static void PoolNormal()
	{
		foreach (int item in GetRandomZombiesFromPoolNormal())
		{
			AllowZombieIfReady(item);
		}
	}

	private static void PoolHard()
	{
		foreach (int item in GetRandomZombiesFromPoolHard())
		{
			AllowZombieIfReady(item);
		}
	}

	private static void Travel()
	{
		foreach (int item in GetRandomZombiesFromTravel())
		{
			AllowZombieIfReady(item);
		}
	}

	private static void SetAllowZombieTypeSpawn(int theLevelType, int theLevelNumber, GameLevel.LevelData levelData)
	{
		if (theLevelType == (int)LevelType.Explore)
		{
			var ed = ExploreDataManager.GetExploreData(theLevelNumber);
			if (ed != null && ed.zombiesToAppear != null)
			{
				AllowZombies(ed.zombiesToAppear);
			}
			return;
		}
		if (theLevelType == (int)LevelType.SkinLevel)
		{
			SkinLevelSpawner(theLevelNumber);
			return;
		}
		if (theLevelType == (int)LevelType.NewAdvanture)
		{
			NewAdvSpawner(theLevelNumber);
			return;
		}
		if (theLevelType == (int)LevelType.TowerLevel)
		{
			AllowZombies(TowerData.GetZombieTypes(theLevelNumber));
			return;
		}
		if (theLevelType == (int)LevelType.StarAdvanture)
		{
			AllowZombies(AdvantureConfig.GetZombieTypes((AdvantureLevel)theLevelNumber));
			return;
		}
		if (theLevelType == (int)LevelType.TravelAdvanture || theLevelType == (int)LevelType.AbyssRealm || theLevelType == (int)LevelType.CustomLevel)
		{
			var board = Board.Instance;
			var scene = board != null ? board.sceneType
				: levelData?.SceneType ?? (SceneType)UIMgr.GetSceneType(theLevelType, theLevelNumber);
			if (board?.SceneLayout?.IsPool ?? IsPoolScene(scene))
				PoolHard();
			else
			{
				LandHard();
				Travel();
			}
			return;
		}
		if (theLevelType == 0)
		{
			switch (theLevelNumber)
			{
			case 1:
				AllowRange(0);
				break;
			case 2:
				AllowRange(0, 2);
				break;
			case 3:
				AllowRange(0, 2, 4);
				break;
			case 4:
				AllowRange(0, 2, 3);
				break;
			case 5:
				AllowRange(0, 2, 4, 100);
				break;
			case 6:
				AllowRange(0, 2, 4, 21);
				break;
			case 7:
				AllowRange(0, 2, 4, 21, 104);
				break;
			case 8:
				AllowRange(106, 4, 108, 8);
				break;
			case 9:
				AllowRange(0, 2, 3, 106, 21, 104, 107, 4);
				break;
			case 10:
				AllowRange(0, 2);
				break;
			case 11:
				AllowRange(0, 2, 8);
				break;
			case 12:
				AllowRange(0, 2, 5, 9);
				break;
			case 13:
				AllowRange(0, 2, 5, 9, 3);
				break;
			case 14:
				AllowRange(0, 2, 4, 5, 9, 3);
				break;
			case 15:
				AllowRange(0, 2, 4, 5, 9, 6);
				break;
			case 16:
				AllowRange(0, 2, 4, 5, 9, 6, 10);
				break;
			case 17:
				AllowRange(0, 2, 4, 5, 109, 6, 10);
				break;
			case 18:
				AllowRange(0, 2, 4, 5, 109, 21, 111, 8, 9);
				break;
			case 19:
				AllowRange(0, 2);
				break;
			case 20:
				AllowRange(0, 2, 9);
				break;
			case 21:
				AllowRange(0, 2, 4, 17);
				break;
			case 22:
				AllowRange(0, 2, 3, 5, 14);
				break;
			case 23:
				AllowRange(0, 2, 4, 5, 14, 16);
				break;
			case 24:
				AllowRange(0, 2, 4, 8, 14, 18);
				break;
			case 25:
				AllowRange(0, 2, 4, 8, 14, 18, 20);
				break;
			case 26:
				AllowRange(0, 2, 4, 16, 14, 18, 20);
				break;
			case 27:
				AllowRange(0, 2, 19, 16, 14, 15, 20, 18, 17);
				break;
			case 28:
				AllowRange(0, 2);
				break;
			case 29:
				AllowRange(0, 2, 24);
				break;
			case 30:
				AllowRange(0, 2, 25, 5);
				break;
			case 31:
				AllowRange(0, 2, 25, 5, 8);
				break;
			case 32:
				AllowRange(0, 2, 26, 24, 4);
				break;
			case 33:
				AllowRange(0, 2, 3, 24, 28, 25);
				break;
			case 34:
				AllowRange(0, 2, 24, 27, 25, 28);
				break;
			case 35:
				AllowRange(26, 0, 2, 8, 30, 106, 4);
				break;
			case 36:
				AllowRange(0, 2, 24, 27, 25, 4, 28, 29, 30, 26);
				break;
			case 37:
				AllowRange(0, 2);
				break;
			case 38:
				AllowRange(0, 2, 32);
				break;
			case 39:
				AllowRange(0, 2, 4);
				break;
			case 40:
				AllowRange(0, 2, 4, 8, 33, 106);
				break;
			case 41:
				AllowRange(0, 2, 45, 31, 40);
				break;
			case 42:
				AllowRange(0, 2, 4, 34, 31);
				break;
			case 43:
				AllowRange(0, 2, 4, 35, 106);
				break;
			case 44:
				AllowRange(0, 2, 4, 38, 112, 32);
				break;
			case 45:
				AllowRange(0, 2, 32, 33, 31, 112, 35, 38, 34, 40, 45);
				break;
			default:
				AllowAll();
				break;
			}
		}
		if (theLevelType == 1)
		{
			if (theLevelNumber >= 40)
			{
				ChallengeSpawner(theLevelNumber);
				return;
			}
			switch (theLevelNumber)
			{
			case 1:
			case 2:
			case 3:
			case 4:
				LandHard();
				break;
			case 5:
				PoolHard();
				break;
			case 6:
				PoolHard();
				allowZombieTypeSpawn[203] = true;
				allowZombieTypeSpawn[200] = true;
				allowZombieTypeSpawn[202] = true;
				allowZombieTypeSpawn[201] = true;
				break;
			case 16:
			case 17:
			case 39:
				allowZombieTypeSpawn[105] = true;
				allowZombieTypeSpawn[110] = true;
				break;
			case 7:
			case 10:
				AllowDayNormal();
				break;
			case 8:
			case 11:
			case 14:
				AllowPlantZombie();
				break;
			case 9:
			case 12:
			case 13:
				AllowDay();
				break;
			case 19:
			case 22:
			case 29:
				AllowNightNormal();
				break;
			case 20:
			case 23:
			case 27:
				AllowEliteNight();
				break;
			case 18:
			case 21:
			case 24:
				AllowNight();
				break;
			case 28:
				allowZombieTypeSpawn[3] = true;
				allowZombieTypeSpawn[6] = true;
				allowZombieTypeSpawn[10] = true;
				break;
			case 30:
				allowZombieTypeSpawn[5] = true;
				allowZombieTypeSpawn[104] = true;
				allowZombieTypeSpawn[15] = true;
				break;
			case 31:
				allowZombieTypeSpawn[4] = true;
				allowZombieTypeSpawn[106] = true;
				allowZombieTypeSpawn[9] = true;
				allowZombieTypeSpawn[111] = true;
				allowZombieTypeSpawn[109] = true;
				allowZombieTypeSpawn[15] = true;
				break;
			case 32:
				allowZombieTypeSpawn[14] = true;
				allowZombieTypeSpawn[0] = true;
				allowZombieTypeSpawn[2] = true;
				allowZombieTypeSpawn[4] = true;
				allowZombieTypeSpawn[17] = true;
				allowZombieTypeSpawn[19] = true;
				break;
			case 33:
				allowZombieTypeSpawn[0] = true;
				allowZombieTypeSpawn[2] = true;
				allowZombieTypeSpawn[4] = true;
				allowZombieTypeSpawn[17] = true;
				allowZombieTypeSpawn[9] = true;
				allowZombieTypeSpawn[14] = true;
				allowZombieTypeSpawn[15] = true;
				allowZombieTypeSpawn[16] = true;
				allowZombieTypeSpawn[18] = true;
				allowZombieTypeSpawn[20] = true;
				allowZombieTypeSpawn[19] = true;
				break;
			case 34:
				allowZombieTypeSpawn[16] = true;
				allowZombieTypeSpawn[18] = true;
				allowZombieTypeSpawn[14] = true;
				break;
			case 35:
			case 36:
				allowZombieTypeSpawn[0] = true;
				allowZombieTypeSpawn[2] = true;
				allowZombieTypeSpawn[4] = true;
				allowZombieTypeSpawn[8] = true;
				allowZombieTypeSpawn[5] = true;
				allowZombieTypeSpawn[15] = true;
				allowZombieTypeSpawn[9] = true;
				allowZombieTypeSpawn[109] = true;
				allowZombieTypeSpawn[20] = true;
				allowZombieTypeSpawn[16] = true;
				allowZombieTypeSpawn[18] = true;
				allowZombieTypeSpawn[106] = true;
				allowZombieTypeSpawn[111] = true;
				allowZombieTypeSpawn[107] = true;
				break;
			case 37:
				allowZombieTypeSpawn[23] = true;
				allowZombieTypeSpawn[21] = true;
				allowZombieTypeSpawn[22] = true;
				break;
			case 38:
				allowZombieTypeSpawn[21] = true;
				allowZombieTypeSpawn[109] = true;
				allowZombieTypeSpawn[16] = true;
				allowZombieTypeSpawn[18] = true;
				allowZombieTypeSpawn[104] = true;
				allowZombieTypeSpawn[15] = true;
				allowZombieTypeSpawn[20] = true;
				allowZombieTypeSpawn[111] = true;
				allowZombieTypeSpawn[101] = true;
				allowZombieTypeSpawn[10] = true;
				break;
			default:
				ChallengeSpawner(theLevelNumber);
				break;
			}
		}
	}

	private static void AllowAll()
	{
		allowZombieTypeSpawn[0] = true;
		allowZombieTypeSpawn[2] = true;
		allowZombieTypeSpawn[3] = true;
		allowZombieTypeSpawn[4] = true;
		allowZombieTypeSpawn[5] = true;
		allowZombieTypeSpawn[6] = true;
		allowZombieTypeSpawn[8] = true;
		allowZombieTypeSpawn[9] = true;
		allowZombieTypeSpawn[10] = true;
		allowZombieTypeSpawn[11] = true;
		allowZombieTypeSpawn[12] = true;
		allowZombieTypeSpawn[13] = true;
		allowZombieTypeSpawn[15] = true;
		allowZombieTypeSpawn[100] = true;
		allowZombieTypeSpawn[101] = true;
		allowZombieTypeSpawn[103] = true;
		allowZombieTypeSpawn[104] = true;
		allowZombieTypeSpawn[105] = true;
		allowZombieTypeSpawn[106] = true;
		allowZombieTypeSpawn[107] = true;
		allowZombieTypeSpawn[108] = true;
		allowZombieTypeSpawn[109] = true;
		allowZombieTypeSpawn[110] = true;
		allowZombieTypeSpawn[111] = true;
	}

	private static void AllowDay()
	{
		allowZombieTypeSpawn[0] = true;
		allowZombieTypeSpawn[2] = true;
		allowZombieTypeSpawn[3] = true;
		AllowZombieIfReady((int)ZombieType.BucketPolevaulterZombie);
		allowZombieTypeSpawn[5] = true;
		allowZombieTypeSpawn[4] = true;
		allowZombieTypeSpawn[104] = true;
		allowZombieTypeSpawn[106] = true;
		allowZombieTypeSpawn[108] = true;
		allowZombieTypeSpawn[100] = true;
		allowZombieTypeSpawn[101] = true;
		allowZombieTypeSpawn[107] = true;
		allowZombieTypeSpawn[103] = true;
	}

	private static void AllowDayNormal()
	{
		allowZombieTypeSpawn[0] = true;
		allowZombieTypeSpawn[2] = true;
		allowZombieTypeSpawn[3] = true;
		AllowZombieIfReady((int)ZombieType.BucketPolevaulterZombie);
		allowZombieTypeSpawn[4] = true;
		allowZombieTypeSpawn[5] = true;
		allowZombieTypeSpawn[100] = true;
		allowZombieTypeSpawn[101] = true;
		allowZombieTypeSpawn[103] = true;
	}

	private static void AllowNightNormal()
	{
		allowZombieTypeSpawn[0] = true;
		allowZombieTypeSpawn[2] = true;
		allowZombieTypeSpawn[3] = true;
		AllowZombieIfReady((int)ZombieType.BucketPolevaulterZombie);
		allowZombieTypeSpawn[4] = true;
		allowZombieTypeSpawn[8] = true;
		allowZombieTypeSpawn[9] = true;
		allowZombieTypeSpawn[111] = true;
	}

	private static void AllowNight()
	{
		allowZombieTypeSpawn[0] = true;
		allowZombieTypeSpawn[2] = true;
		allowZombieTypeSpawn[3] = true;
		AllowZombieIfReady((int)ZombieType.BucketPolevaulterZombie);
		allowZombieTypeSpawn[100] = true;
		allowZombieTypeSpawn[103] = true;
		allowZombieTypeSpawn[4] = true;
		allowZombieTypeSpawn[9] = true;
		allowZombieTypeSpawn[8] = true;
		allowZombieTypeSpawn[6] = true;
		allowZombieTypeSpawn[10] = true;
		allowZombieTypeSpawn[104] = true;
		allowZombieTypeSpawn[111] = true;
		allowZombieTypeSpawn[109] = true;
	}

	private static void AllowEliteNight()
	{
		allowZombieTypeSpawn[104] = true;
		allowZombieTypeSpawn[108] = true;
		allowZombieTypeSpawn[106] = true;
		allowZombieTypeSpawn[109] = true;
		allowZombieTypeSpawn[111] = true;
		allowZombieTypeSpawn[6] = true;
		allowZombieTypeSpawn[10] = true;
	}

	private static void AllowPlantZombie()
	{
		allowZombieTypeSpawn[100] = true;
		allowZombieTypeSpawn[101] = true;
		allowZombieTypeSpawn[103] = true;
		allowZombieTypeSpawn[104] = true;
		allowZombieTypeSpawn[106] = true;
		allowZombieTypeSpawn[107] = true;
		allowZombieTypeSpawn[108] = true;
		allowZombieTypeSpawn[109] = true;
		allowZombieTypeSpawn[111] = true;
	}

	public static int GetPoint(ZombieType zombieType)
	{
		var zd = ZombieDataManager.GetZombieData(zombieType);
		return zd != null ? zd.summonLevel : 0;
	}
}

