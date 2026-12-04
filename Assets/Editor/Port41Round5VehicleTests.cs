using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

internal static class Port41Round5VehicleTests
{
	private sealed class Fixture : IDisposable
	{
		public readonly GameObject root = new GameObject("E9 vehicles");
		public readonly Board board;
		private readonly Mouse oldMouse = Mouse.Instance;
		private readonly List<SoundCtrl> oldSounds = GameAPP.sound;
		private readonly UnityEngine.Random.State oldRandom = UnityEngine.Random.state;
		private readonly GameObject dormant;

		public Fixture(bool live)
		{
			dormant = Child(root, "Dormant services");
			dormant.SetActive(false);
			board = dormant.AddComponent<Board>();
			Mouse.Instance = dormant.AddComponent<Mouse>();
			GameAPP.sound = new List<SoundCtrl>();
			foreach (var id in live ? new[] { 0, 1, 2 } : new[] { 0, 1, 2, 77 })
			{
				var cooldown = Child(dormant, "Sound cooldown").AddComponent<SoundCtrl>();
				cooldown.theSoundID = id;
				GameAPP.sound.Add(cooldown);
			}
		}

		public Zombie Vehicle(int id, Vector3 position)
		{
			var go = Child(root, "Vehicle " + id);
			go.transform.position = position;
			go.layer = LayerMask.NameToLayer("Zombie");
			var rb = go.AddComponent<Rigidbody2D>();
			rb.gravityScale = 0f;
			rb.constraints = RigidbodyConstraints2D.FreezeAll;
			go.AddComponent<BoxCollider2D>().isTrigger = true;
			// A second collider on the same body must not count as a second vehicle.
			go.AddComponent<CircleCollider2D>().isTrigger = true;
			var zombie = go.AddComponent<Zombie>();
			zombie.enabled = false;
			zombie.board = board;
			zombie.theZombieType = id;
			zombie.theHealth = zombie.theMaxHealth = 1000;
			return zombie;
		}

		public Caltrop Plant(int id, int slot)
		{
			var prefab = GameAPP.plantPrefab[id];
			Require(prefab != null, $"Missing caltrop prefab {id}.");
			var plant = Object.Instantiate(prefab, root.transform).GetComponent<Caltrop>();
			plant.transform.position = new Vector3(500 + slot * 8, 500, 0);
			plant.shadow = plant.transform.Find("Shadow").gameObject;
			plant.board = board;
			plant.thePlantType = id;
			plant.thePlantRow = 0;
			plant.thePlantAttackCountDown = 0f; // Only a collision can start this attack.
			board.plantArray[slot] = plant.gameObject;
			return plant;
		}

		public void Dispose()
		{
			foreach (var sound in GameAPP.sound.ToArray())
				if (sound != null && !sound.transform.IsChildOf(root.transform))
					Object.DestroyImmediate(sound.gameObject);
			Object.DestroyImmediate(root);
			Mouse.Instance = oldMouse;
			GameAPP.sound = oldSounds;
			UnityEngine.Random.state = oldRandom;
		}

		private static GameObject Child(GameObject parent, string name)
		{
			var child = new GameObject(name);
			child.transform.SetParent(parent.transform, false);
			return child;
		}
	}

	public static void Run()
	{
		using (var f = new Fixture(false))
		{
			var rock = f.Plant(1060, 0);
			var center = rock.shadow.transform.position;
			var vehicle = f.Vehicle(31, center);
			TestClassification(vehicle);
			var receiver = vehicle.gameObject.AddComponent<Port41PunctureProbe>();
			f.Vehicle(40, center); // Allowed even without a message receiver.
			var legacy = f.Vehicle(201, center).gameObject.AddComponent<Port41PunctureProbe>();
			var friendly = f.Vehicle(31, center);
			friendly.isMindControlled = true;
			var otherRow = f.Vehicle(31, center);
			otherRow.theZombieRow = 1;
			var dying = f.Vehicle(31, center);
			dying.theStatus = 1;
			f.Vehicle(0, center);
			Physics2D.SyncTransforms();
			int health = rock.thePlantHealth;
			typeof(Caltrop).GetMethod("KillCar", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(rock, null);
			Require(receiver.Hits == 1 && legacy.Hits == 1 && rock.thePlantHealth == health - 150,
				"One puncture per eligible vehicle, including legacy 201 and the receiverless vehicle.");
		}
		Debug.Log("[E9 VEHICLE EDIT PASS] Air and vehicle registries, exclusions, compound colliders, receiver dispatch and SpikeRock cost.");
	}

	private static void TestClassification(Zombie z)
	{
		Require(!TypeMgr.IsAirborneZombie(null) && !TypeMgr.IsVehicleZombie(null), "Null targets.");
		foreach (int id in new[] { 25, 26, 29, 53 })
		{
			z.theZombieType = id;
			Require(TypeMgr.IsAirborneZombie(z), $"Missing flying type {id}.");
		}
		foreach (int status in new[] { 1, 3, 9 })
		{
			z.theStatus = status;
			Require(!TypeMgr.IsAirborneZombie(z), $"Untargetable status {status}.");
		}
		z.theStatus = 7;
		z.theZombieType = 0;
		Require(TypeMgr.IsAirborneZombie(z), "Legacy flying status.");
		foreach (int id in new[] { 16, 17 })
		{
			z.theZombieType = id;
			Require(!TypeMgr.IsAirborneZombie(z), $"Ground/submerged type {id} uses status 7.");
		}
		z.theStatus = 0;
		foreach (int id in new[] { 16, 18, 31, 40 })
		{
			z.theZombieType = id;
			Require(TypeMgr.IsVehicleZombie(z), $"Missing vehicle type {id}.");
		}
		int newId = 9000;
		while (TypeMgr.ExtraFlyingZombieIds.Contains(newId) || TypeMgr.ExtraVehicleZombieIds.Contains(newId))
			newId++;
		z.theZombieType = newId;
		Require(!TypeMgr.IsAirborneZombie(z) && !TypeMgr.IsVehicleZombie(z), "Classifications default to false.");
		try
		{
			TypeMgr.ExtraFlyingZombieIds.Add(newId);
			TypeMgr.ExtraVehicleZombieIds.Add(newId);
			Require(TypeMgr.IsAirborneZombie(z) && TypeMgr.IsVehicleZombie(z), "Dynamic registration.");
		}
		finally
		{
			TypeMgr.ExtraFlyingZombieIds.Remove(newId);
			TypeMgr.ExtraVehicleZombieIds.Remove(newId);
			z.theZombieType = 31;
		}
	}

	public static IEnumerator RunLive()
	{
		var simulation = Physics2D.simulationMode;
		using (var f = new Fixture(true))
		{
			try
			{
				Physics2D.simulationMode = SimulationMode2D.Script;
				var basic = f.Plant(17, 0);
				var rock = f.Plant(1060, 1);
				int health = rock.thePlantHealth;
				var received = f.Vehicle(31, basic.shadow.transform.position).gameObject.AddComponent<Port41PunctureProbe>();
				f.Vehicle(40, rock.shadow.transform.position); // No KillByCaltrop receiver.
				var basicAnim = basic.GetComponent<Animator>();
				var rockAnim = rock.GetComponent<Animator>();
				basicAnim.Update(0f);
				rockAnim.Update(0f);
				Physics2D.SyncTransforms();
				Require(Physics2D.Simulate(0.02f), "Couldn't deliver physics triggers.");
				Require(received.Hits == 0 && rock.thePlantHealth == health, "Trigger starts the attack animation.");
				// Advance the authored animation clips through the first AnimAttack event.
				for (int step = 0; step < 45 && (received.Hits == 0 || rock.thePlantHealth == health); step++)
				{
					basicAnim.Update(0.02f);
					rockAnim.Update(0.02f);
				}
				Require(received.Hits == 1 && basic != null && f.board.plantArray[0] == null,
					"Real Caltrop must dispatch once, deregister and schedule destruction.");
				Require(rock.thePlantHealth == health - 50 && f.board.plantArray[1] == rock.gameObject,
					"Real SpikeRock pays once on first impact even without a receiver.");
				Require(GameAPP.sound.Exists(s => s != null && s.theSoundID == 77 && s.GetComponent<AudioSource>() != null),
					"Vehicle impact must play the registered puncture sound.");
				rock.thePlantHealth = 25;
				for (int step = 0; step < 45 && f.board.plantArray[1] != null; step++)
					rockAnim.Update(0.02f);
				Require(rock != null && rock.thePlantHealth == -25 && f.board.plantArray[1] == null,
					"Second impact must retire SpikeRock even when health crosses zero.");
				yield return null;
				Require(basic == null && rock == null, "Both plants must be destroyed after the frame.");
			}
			finally { Physics2D.simulationMode = simulation; }
		}
		Debug.Log("[E9 VEHICLE LIVE PASS] Physics trigger, two authored attack animations, sound 77, compound colliders, receiverless vehicle, damage and deferred destruction.");
	}
}
