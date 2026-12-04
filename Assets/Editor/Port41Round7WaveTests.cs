using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round7WaveTests
{
	private const BindingFlags InstancePrivate = BindingFlags.NonPublic | BindingFlags.Instance;

	public static void Run()
	{
		bool oldWaves = EvolutionModeDirector.ExtendedWavesEnabled;
		try
		{
			using var fixture = new WaveFixture();
			fixture.Board.roadNum = 6;
			for (int row = 0; row < fixture.Board.roadNum; row++)
				fixture.Board.roadType[row] = row == 0 ? 0 : 1;

			EvolutionModeDirector.SetExtendedWavesEnabled(false);
			var original = fixture.SpawnWave(3);
			Require(original.Length == 1, "E11 default wave must contain only the original schedule.");

			EvolutionModeDirector.SetExtendedWavesEnabled(true);
			var waterWave = fixture.SpawnWave(4);
			Require(waterWave.Any(zombie => zombie.theZombieType == 49 && zombie.theZombieRow == 0),
				"E11 SnowGun must spawn on the only dry lane.");
			Require(waterWave.Any(zombie => zombie.theZombieType == 51 && fixture.Board.roadType[zombie.theZombieRow] == 1),
				"E11 SnowDrown must use a water lane.");
			var schedule = typeof(InitZombieList).GetMethod("GetExtendedWaveCandidates", BindingFlags.NonPublic | BindingFlags.Static);
			var candidates = Enumerable.Range(1, 10)
				.SelectMany(wave => (IEnumerable<int>)schedule.Invoke(null, new object[] { wave, 10 })).ToHashSet();
			Require(new[] { 26, 28, 32, 35, 44, 46, 47, 49, 51, 66 }.All(candidates.Contains),
				"E11 scaled schedule must include snow, air, miner, pogo, football, giant and both bosses.");
			var firstBossWave = fixture.SpawnWave(8);
			var secondBossWave = fixture.SpawnWave(10);
			Require(firstBossWave.Any(zombie => zombie.GetType() == typeof(ZombieBoss) && zombie.theZombieRow == 0),
				"E11 the first boss must use the available dry lane at the late-wave checkpoint.");
			Require(secondBossWave.Any(zombie => zombie is ZombieBoss2 && zombie.theZombieRow == 0),
				"E11 the second boss must use the available dry lane in the last wave.");
			for (int row = 0; row < fixture.Board.roadNum; row++)
				fixture.Board.roadType[row] = 1;
			var allWater = fixture.SpawnWave(5);
			var allowWater = typeof(CreateZombie).GetMethod("CanSpawnOnWater", BindingFlags.NonPublic | BindingFlags.Static);
			Require(allWater.Any(zombie => zombie.theZombieType == 26)
				&& allWater.All(zombie => (bool)allowWater.Invoke(null, new object[] { zombie.theZombieType })),
				"E11 all-water board must skip incompatible ground zombies while allowing registered flyers.");
			EvolutionModeDirector.SetExtendedWavesEnabled(false);
			Require(fixture.SpawnWave(6).Length == 1 && secondBossWave.Any(zombie => zombie is ZombieBoss2),
				"E11 disabling additional waves must only affect future spawns.");
		}
		finally
		{
			EvolutionModeDirector.SetExtendedWavesEnabled(oldWaves);
		}
		Debug.Log("[E11 WAVES EDIT PASS] Existing schedule, live toggle, scaled roster, water-only/land-only and both boss waves.");
	}

	public static IEnumerator RunLive()
	{
		bool oldWaves = EvolutionModeDirector.ExtendedWavesEnabled;
		try
		{
			using var fixture = new WaveFixture();
			EvolutionModeDirector.SetExtendedWavesEnabled(true);
			foreach ((int wave, int id) in new[] { (8, 44), (10, 46) })
			{
				var spawned = fixture.SpawnWave(wave);
				var boss = spawned.OfType<ZombieBoss>().Single(zombie => zombie.theZombieType == id);
				Require(boss.theHealth >= 40000f && boss.anim != null && boss.GetComponents<ZombieBoss>().Length == 1,
					$"E11 real boss {id} must initialize its own health and Animator in the wave factory.");
				foreach (var zombie in spawned)
				{
					if (zombie != boss)
						zombie.gameObject.SetActive(false);
				}
				yield return null;

				int beforeSpawn = fixture.Board.theTotalNumOfZombie;
				PlayUntil(boss.anim, "spawn1", 3f, () => fixture.Board.theTotalNumOfZombie > beforeSpawn);
				Require(fixture.Board.theTotalNumOfZombie == beforeSpawn + 1,
					$"E11 boss {id} authored AnimSpawn event must register a real reinforcement.");

				boss.targetRow = 1;
				boss.targetColumn = 1;
				var targets = Enumerable.Range(0, fixture.Board.roadNum).Select(fixture.PlaceCrushTarget).ToArray();
				var outsideCol = fixture.PlaceCrushTarget(1, 6, fixture.Board.roadNum);
				var targetGos = targets.Select(target => target.gameObject).ToArray();
				var targetShadows = targets.Select(target => target.shadow).ToArray();
				var outsideColGo = outsideCol.gameObject;
				PlayUntil(boss.anim, "RV_1", 4f,
					() => Array.IndexOf(fixture.Board.plantArray, targetGos[1]) < 0
						&& Array.IndexOf(fixture.Board.plantArray, targetGos[2]) < 0);
				Require(Array.IndexOf(fixture.Board.plantArray, targetGos[1]) < 0
					&& Array.IndexOf(fixture.Board.plantArray, targetGos[2]) < 0
					&& !targetShadows[1].activeSelf && !targetShadows[2].activeSelf
					&& Array.IndexOf(fixture.Board.plantArray, targetGos[0]) >= 0
					&& Array.IndexOf(fixture.Board.plantArray, targetGos[3]) >= 0
					&& Array.IndexOf(fixture.Board.plantArray, outsideColGo) >= 0,
					$"E11 boss {id} authored AnimRv event must crush only its 2x3 target footprint.");
				foreach (var go in targetGos)
					if (go != null) Object.DestroyImmediate(go);
				if (outsideColGo != null) Object.DestroyImmediate(outsideColGo);

				int beforeDefeat = fixture.Board.theCurrentNumOfZombieUncontroled;
				boss.Die();
				Require(fixture.Board.theCurrentNumOfZombieUncontroled == beforeDefeat - 1,
					$"E11 boss {id} defeat must decrement the active wave counter.");
				// Step the authored death clip in the Animator, including its completion event.
				PlayUntil(boss.anim, "death", 12f, () => boss == null);
				yield return null;
				Require(boss == null, $"E11 boss {id} must release its instance after the authored death event.");
			}
		}
		finally
		{
			EvolutionModeDirector.SetExtendedWavesEnabled(oldWaves);
		}
		Debug.Log("[E11 WAVES LIVE PASS] Real wave 44/46 bosses fired spawn/vehicle animation events and retired after the death clip.");
	}

	private static void PlayUntil(Animator animator, string state, float seconds, Func<bool> complete)
	{
		int hash = Animator.StringToHash(state);
		Require(animator.HasState(0, hash), $"E11 missing authored boss state {state}.");
		animator.Play(hash, 0, 0f);
		animator.Update(0f);
		for (int step = 0; step < seconds * 20 && !complete(); step++)
			animator.Update(.05f);
	}

	private sealed class WaveFixture : IDisposable
	{
		private readonly GameObject root = new GameObject("E11 wave board");
		private readonly Board oldBoard = Board.Instance;
		private readonly GameObject oldBoardObject = GameAPP.board;
		private readonly GameObject oldCanvasUp = GameAPP.canvasUp;
		private readonly Mouse oldMouse = Mouse.Instance;
		private readonly CreateZombie oldZombieFactory = CreateZombie.Instance;
		private readonly CreatePlant oldPlantFactory = CreatePlant.Instance;
		private readonly CreateBullet oldBulletFactory = CreateBullet.Instance;
		private readonly CreateCoin oldCoinFactory = CreateCoin.Instance;
		private readonly List<SoundCtrl> oldSounds = GameAPP.sound;
		private readonly int[,] oldSchedule = InitZombieList.zombieList;
		private readonly UnityEngine.Random.State oldRandom = UnityEngine.Random.state;
		private readonly int oldBoardType = GameAPP.theBoardType;
		private readonly int oldBoardLevel = GameAPP.theBoardLevel;
		private readonly int oldDifficulty = GameAPP.difficulty;
		private readonly int oldGameStatus = GameAPP.theGameStatus;

		public readonly Board Board;

		public WaveFixture()
		{
			var boardObject = new GameObject("Controlled board services");
			boardObject.transform.SetParent(root.transform, false);
			GameAPP.board = boardObject;
			GameAPP.theBoardType = 0;
			GameAPP.theBoardLevel = 1;
			GameAPP.difficulty = 2;
			// Hold automatic actions while testing the actual authored animation events.
			GameAPP.theGameStatus = 3;
			GameAPP.sound = new List<SoundCtrl>();
			if (Application.isPlaying)
			{
				var tutorialParent = new GameObject("Dormant tutorial parent");
				tutorialParent.SetActive(false);
				tutorialParent.transform.SetParent(root.transform, false);
				GameAPP.canvasUp = tutorialParent;
				Board = boardObject.AddComponent<Board>();
				Board.enabled = false;
				Mouse.Instance.enabled = false;
			}
			else
			{
				boardObject.SetActive(false);
				Board = boardObject.AddComponent<Board>();
				global::Board.Instance = Board;
				Mouse.Instance = boardObject.AddComponent<Mouse>();
				Board.createZombie = CreateZombie.Instance = boardObject.AddComponent<CreateZombie>();
			}
			Board.droppedAwardOrOver = true;
			Board.theMaxWave = 10;
			InitZombieList.zombieList = new int[1, 11];
		}

		public Zombie[] SpawnWave(int wave)
		{
			var before = Board.zombieArray.Where(unit => unit != null).ToHashSet();
			Board.theWave = wave - 1;
			Board.newZombieWaveCountDown = -1f;
			if (wave % 10 == 0)
			{
				typeof(Board).GetField("isHugeWave", InstancePrivate).SetValue(Board, true);
				typeof(Board).GetField("hugeWaveCountDown", InstancePrivate).SetValue(Board, 6f);
			}
			typeof(Board).GetMethod("NewZombieUpdate", InstancePrivate).Invoke(Board, null);
			if (wave == Board.theMaxWave)
			{
				var banner = Board.transform.Find("FinalWavePrefab");
				if (banner != null) banner.gameObject.SetActive(false);
			}
			var spawned = Board.zombieArray.Where(unit => unit != null && !before.Contains(unit))
				.Select(unit => unit.GetComponent<Zombie>()).ToArray();
			Require(Board.theWave == wave && spawned.Length > 0
				&& Board.zombieTotalHealth == spawned.Sum(zombie => (int)zombie.theHealth + zombie.theFirstArmorHealth + zombie.theSecondArmorHealth),
				$"E11 wave {wave} must advance and account for all spawned health.");
			return spawned;
		}

		public Plant PlaceCrushTarget(int row) => PlaceCrushTarget(row, 2, row);

		public Plant PlaceCrushTarget(int row, int column, int slot)
		{
			var target = Object.Instantiate(GameAPP.plantPrefab[3], root.transform).GetComponent<Plant>();
			target.board = Board;
			target.thePlantType = 3;
			target.thePlantColumn = column;
			target.thePlantRow = row;
			target.thePlantHealth = target.thePlantMaxHealth = 4000;
			// Hold combat idle and measure the callback against registered target state.
			target.gameObject.SetActive(false);
			Board.plantArray[slot] = target.gameObject;
			return target;
		}

		public void Dispose()
		{
			foreach (var sound in GameAPP.sound.ToArray())
				if (sound != null) Object.DestroyImmediate(sound.gameObject);
			Object.DestroyImmediate(root);
			global::Board.Instance = oldBoard;
			GameAPP.board = oldBoardObject;
			GameAPP.canvasUp = oldCanvasUp;
			Mouse.Instance = oldMouse;
			CreateZombie.Instance = oldZombieFactory;
			CreatePlant.Instance = oldPlantFactory;
			CreateBullet.Instance = oldBulletFactory;
			CreateCoin.Instance = oldCoinFactory;
			GameAPP.sound = oldSounds;
			InitZombieList.zombieList = oldSchedule;
			UnityEngine.Random.state = oldRandom;
			GameAPP.theBoardType = oldBoardType;
			GameAPP.theBoardLevel = oldBoardLevel;
			GameAPP.difficulty = oldDifficulty;
			GameAPP.theGameStatus = oldGameStatus;
		}
	}
}
