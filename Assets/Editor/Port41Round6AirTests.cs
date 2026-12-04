using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round6AirTests
{
	private static readonly int[] AirIds = { 25, 26, 29 };
	private static readonly int[] LandIds = { 24, 28, 31, 32, 33, 35, 36, 37 };

	private sealed class Fixture : IDisposable
	{
		private readonly GameObject root = new GameObject("E10 water and aerial combat");
		private readonly Board oldBoard = Board.Instance;
		private readonly GameObject oldBoardObject = GameAPP.board;
		private readonly Mouse oldMouse = Mouse.Instance;
		private readonly CreateZombie oldZombieFactory = CreateZombie.Instance;
		private readonly CreateBullet oldBulletFactory = CreateBullet.Instance;
		private readonly int oldStatus = GameAPP.theGameStatus;
		private readonly int oldDifficulty = GameAPP.difficulty;
		private readonly List<SoundCtrl> oldSounds = GameAPP.sound;
		private readonly UnityEngine.Random.State oldRandom = UnityEngine.Random.state;
		public readonly Board board;
		public readonly CreateZombie Spawner;
		private readonly Transform projectiles;

		public Fixture()
		{
			var map = new GameObject("Dormant board services");
			map.transform.SetParent(root.transform, false);
			map.SetActive(false);
			board = map.AddComponent<Board>();
			Board.Instance = board;
			GameAPP.board = map;
			board.roadNum = 6;
			board.roadType[2] = board.roadType[3] = 1;
			board.theMaxWave = 10;
			Spawner = map.AddComponent<CreateZombie>();
			CreateZombie.Instance = Spawner;
			Mouse.Instance = map.AddComponent<Mouse>();
			projectiles = new GameObject("Projectile factory").transform;
			projectiles.SetParent(root.transform, false);
			CreateBullet.Instance = projectiles.gameObject.AddComponent<CreateBullet>();
			GameAPP.theGameStatus = 0;
			GameAPP.difficulty = 2;
			GameAPP.sound = new List<SoundCtrl>();
		}

		public Zombie Spawn(int id, int row, float x = 4f, bool live = false)
		{
			var unit = Spawner.SetZombie(0, row, id, x);
			Require(unit != null && unit.TryGetComponent<Zombie>(out _), $"E10 missing real zombie {id} in row {row}.");
			var zombie = unit.GetComponent<Zombie>();
			Require(zombie.theZombieRow == row && board.zombieArray.Contains(unit), $"E10 zombie {id} not tracked in expected row {row}.");
			Require(Mathf.Abs(zombie.shadow.transform.position.y - Mouse.Instance.GetBoxYFromRow(row) - 0.1f) < 0.001f,
				$"E10 zombie {id} shadow did not align with row {row}.");
			if (live)
				unit.transform.SetParent(root.transform, true);
			return zombie;
		}

		public T Plant<T>(int id, int row, bool live = false) where T : Plant
		{
			var prefab = GameAPP.plantPrefab[id];
			Require(prefab != null, $"E10 missing plant prefab {id}.");
			var plant = Object.Instantiate(prefab, live ? root.transform : board.transform).GetComponent<T>();
			Require(plant != null && plant.transform.Find("Shadow") != null, $"E10 invalid plant prefab {id}.");
			plant.shadow = plant.transform.Find("Shadow").gameObject;
			plant.board = board;
			plant.thePlantType = id;
			plant.thePlantRow = row;
			plant.thePlantColumn = 3;
			plant.transform.position += new Vector3(0f, Mouse.Instance.GetBoxYFromRow(row)) - plant.shadow.transform.position;
			board.plantArray[Array.FindIndex(board.plantArray, slot => slot == null)] = plant.gameObject;
			return plant;
		}

		public void ClearProjectiles()
		{
			while (projectiles.childCount > 0)
				Object.DestroyImmediate(projectiles.GetChild(0).gameObject);
			board.bulletArray.Clear();
			board.currentBulletNum = 0;
		}

		public void Dispose()
		{
			foreach (var sound in GameAPP.sound.ToArray())
				if (sound != null) Object.DestroyImmediate(sound.gameObject);
			Object.DestroyImmediate(root);
			Board.Instance = oldBoard;
			GameAPP.board = oldBoardObject;
			Mouse.Instance = oldMouse;
			CreateZombie.Instance = oldZombieFactory;
			CreateBullet.Instance = oldBulletFactory;
			GameAPP.theGameStatus = oldStatus;
			GameAPP.difficulty = oldDifficulty;
			GameAPP.sound = oldSounds;
			UnityEngine.Random.state = oldRandom;
		}
	}

	public static void Run()
	{
		using (var fixture = new Fixture())
		{
			foreach (int id in AirIds)
			{
				Require(TypeMgr.IsAirborneZombie(fixture.Spawn(id, 0)), $"E10 {id} is airborne on land.");
				Require(TypeMgr.IsAirborneZombie(fixture.Spawn(id, 2)), $"E10 {id} is airborne over water.");
			}
			foreach (int id in LandIds)
			{
				Require(!TypeMgr.IsAirborneZombie(fixture.Spawn(id, 0)), $"E10 {id} is a ground unit.");
				Require(fixture.Spawner.SetZombie(0, 2, id) == null, $"E10 land zombie {id} entered a water row.");
			}
			fixture.Spawn(45, 0);
			fixture.Spawn(45, 2);
			Require(fixture.Spawn(0, 2).theZombieType == 11 && fixture.Spawn(2, 2).theZombieType == 12
				&& fixture.Spawn(4, 2).theZombieType == 13, "E10 legacy pool conversions regressed.");

			Require(Port41ContentBootstrap.TryGetZombieEntry(28, out var manifestEntry) && !manifestEntry.isWater,
				"E10 Miner must begin as a land-only manifest entry.");
			try
			{
				manifestEntry.isWater = true;
				Require(fixture.Spawn(28, 2).theZombieType == 28, "E10 explicit manifest water entry must keep its ID.");
			}
			finally { manifestEntry.isWater = false; }
		}
		Debug.Log("[E10 WATER PASS] Real 12 Batch-4 prefabs, land-only lane rejections, flying/bungee paths, explicit manifest water, and legacy pool conversions.");
	}

	public static IEnumerator RunLive()
	{
		using (var fixture = new Fixture())
		{
			var balloon = fixture.Spawn(25, 2, 4f, live: true);
			var airship = fixture.Spawn(26, 0, 6f, live: true);
			var iron = fixture.Spawn(29, 2, 7f, live: true);
			var driver = fixture.Spawn(16, 1, 4f);
			driver.theStatus = 7;
			var snorkel = fixture.Spawn(17, 3, 5f);
			snorkel.theStatus = 7;
			Require(balloon is BalloonZombie && airship is KirovAirship && iron is IronBalloonZombie
				&& driver is DriverZombie && snorkel is SnorkleZombie, "E10 use the actual authored zombie scripts.");
			float driverHealth = driver.theHealth, snorkelHealth = snorkel.theHealth, ironHealth = iron.theHealth;
			int ironArmor = iron.theFirstArmorHealth;
			Require(TypeMgr.IsVehicleZombie(driver) && !TypeMgr.IsAirborneZombie(driver)
				&& !TypeMgr.IsAirborneZombie(snorkel), "E10 water state 7 on grounded controls is not an air target.");
			var blover = fixture.Plant<Blover>(22, 4, live: true);

			float deadline = Time.realtimeSinceStartup + 8f;
			while (blover != null && Time.realtimeSinceStartup < deadline)
				yield return null;
			Require(blover == null, "E10 actual Blover did not finish its blow and retire.");
			Require((balloon == null || balloon.theStatus == 1) && (airship == null || airship.theStatus == 1),
				$"E10 Blover must defeat Balloon and Kirov: {Status(balloon)}, {Status(airship)}.");
			Require(TypeMgr.IsAirborneZombie(iron) && iron.theHealth == ironHealth && iron.theFirstArmorHealth == ironArmor
				&& driver.theHealth == driverHealth && snorkel.theHealth == snorkelHealth,
				"E10 Blover must preserve Iron Balloon, sled and snorkel.");
			while ((airship != null || balloon != null) && Time.realtimeSinceStartup < deadline)
				yield return null;
			Require(airship == null && balloon == null, "E10 crash/death animation did not remove Blover victims.");
			Object.DestroyImmediate(iron.gameObject);

			IEnumerator[] cactusTests =
			{
				VerifyCactus(fixture, fixture.Plant<Cactus>(21, 1), 37, cactus => ((Cactus)cactus).Shoot2(), 1),
				VerifyCactus(fixture, fixture.Plant<CactusStar>(1085, 0), 42, cactus => cactus.AnimShoot(), 2),
				VerifyCactus(fixture, fixture.Plant<UltimateCactus>(933, 1), 100, cactus => ((Cactus)cactus).Shoot2(), 1)
			};
			foreach (var cactusTest in cactusTests)
			{
				while (cactusTest.MoveNext())
					yield return cactusTest.Current;
			}
			yield return null;
		}
		Debug.Log("[E10 AIR LIVE PASS] Real Blover retires Balloon/Kirov, preserves Iron Balloon/sled/snorkel, and three authored cactus projectiles land Iron Balloon.");
	}

	private static IEnumerator VerifyCactus(Fixture fixture, Shooter cactus, int bulletType,
		Func<Shooter, GameObject> shoot, int targetRow)
	{
		var iron = (IronBalloonZombie)fixture.Spawn(29, targetRow, 6f, live: true);
		Require((GameObject)Invoke(cactus, "SearchZombie") == iron.gameObject,
			$"E10 plant {cactus.thePlantType} must prioritize the airborne Iron Balloon.");
		var collider = iron.GetComponent<Collider2D>();
		Require(collider != null && collider.CompareTag("Zombie"), "E10 Iron Balloon needs an actual trigger target.");
		Require(Port41ContentBootstrap.TryGetZombieEntry(29, out var ironEntry) && ironEntry.firstArmorHealth > 0,
			"E10 Iron Balloon needs registered flight armour.");
		int shots = 0;
		int damage = 0;
		while (TypeMgr.IsAirborneZombie(iron) && shots < 100)
		{
			var projectile = shoot(cactus);
			Require(projectile != null && projectile.TryGetComponent<Bullet>(out _), "E10 cactus shot must have a real projectile.");
			var bullet = projectile.GetComponent<Bullet>();
			Require(bullet.theBulletType == bulletType && bullet.theBulletDamage > 0, $"E10 wrong projectile for plant {cactus.thePlantType}.");
			if (bullet is Bullet_cactusStar star)
			{
				yield return null;
				Require(star != null && star.track && !star.movingToCircle && star.zombie == iron.gameObject
					&& (GameObject)Invoke(star, "FindStarTarget") == iron.gameObject,
					"E10 Cactus Star projectile must leave orbit state and track the flying target.");
			}
			damage = bullet.theBulletDamage;
			Invoke(bullet, "OnTriggerEnter2D", collider);
			shots++;
			fixture.ClearProjectiles();
		}
		int effectiveAirDamage = cactus.thePlantType == 933 ? damage * 4 : damage;
		Require(shots == Mathf.CeilToInt(ironEntry.firstArmorHealth / (float)Mathf.Max(1, effectiveAirDamage))
			&& iron.theStatus == 0 && !TypeMgr.IsAirborneZombie(iron) && iron.theHealth > 0,
			$"E10 {cactus.thePlantType} did not land Iron Balloon via its actual projectile: {shots} shots x {effectiveAirDamage}, {Status(iron)}.");
		Object.DestroyImmediate(iron.gameObject);
	}

	private static string Status(Zombie zombie) => zombie == null ? "destroyed" : $"status={zombie.theStatus}, health={zombie.theHealth}";

	private static object Invoke(MonoBehaviour component, string method, params object[] args)
	{
		var callback = component.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
		if (callback == null) throw new MissingMethodException(component.GetType().Name, method);
		return callback.Invoke(component, args);
	}
}
