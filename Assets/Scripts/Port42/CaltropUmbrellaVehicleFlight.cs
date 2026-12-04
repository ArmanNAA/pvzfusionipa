using System;
using UnityEngine;
using UnityEngine.Rendering;
using PlantType = MixData.PlantType;

[DisallowMultipleComponent]
public sealed class CaltropUmbrellaVehicleFlight : MonoBehaviour
{
	private const float flightDuration = 0.8f;
	private const int crushDamage = 2400;

	private Zombie vehicle;
	private Vector3 launchPosition;
	private float landingX;
	private float landingY;
	private float peakY;
	private float tileWidth;
	private float elapsed;

	public static bool CanLaunch(Zombie zombie)
	{
		if (zombie == null || !zombie.isActiveAndEnabled || !zombie.Alive ||
			zombie.beforeDying || zombie.isMindControlled || zombie.isBlowed)
		{
			return false;
		}
		if (zombie.shadow == null || zombie.GetComponent<Rigidbody2D>() == null || zombie.board == null)
		{
			return false;
		}
		if (!zombie.TryGetComponent<Collider2D>(out var col) || !col.enabled)
		{
			return false;
		}
		if (!Lawnf.InLandStatus(zombie.theStatus) ||
			zombie.HasBuff(EffectType.Launch) ||
			zombie.HasBuff(EffectType.Portal))
		{
			return false;
		}
		if (!TypeMgr.IsDriverZombie(zombie.theZombieType) ||
			TypeMgr.IsBossZombie(zombie.theZombieType) ||
			TypeMgr.IsLeaderZombie(zombie.theZombieType))
		{
			return false;
		}
		return true;
	}

	public static bool TryStart(Zombie zombie)
	{
		if (!CanLaunch(zombie))
		{
			return false;
		}
		CaltropUmbrellaVehicleFlight existing = zombie.gameObject.GetComponent<CaltropUmbrellaVehicleFlight>();
		if (existing != null && existing.enabled)
		{
			return false;
		}
		CaltropUmbrellaVehicleFlight flight = existing != null
			? existing
			: zombie.gameObject.AddComponent<CaltropUmbrellaVehicleFlight>();
		flight.Begin(zombie);
		return true;
	}

	private void Begin(Zombie zombie)
	{
		vehicle = zombie;
		launchPosition = zombie.shadow.transform.position;
		tileWidth = zombie.board.EnsureGridSystem().ColumnWidth;
		landingX = launchPosition.x + tileWidth * 2f;
		landingY = Mouse.Instance != null
			? Mouse.Instance.GetLandY(landingX, zombie.theZombieRow)
			: launchPosition.y;
		if (zombie.board != null && zombie.board.boardTag.isRoof)
		{
			landingY += 0.3f;
		}

		float highestGround = Mathf.Max(launchPosition.y, landingY);
		peakY = highestGround + tileWidth * 1.1f;

		zombie.enabled = false;
		zombie.StopAllCoroutines();
		zombie.CancelAttack();
		zombie.ClearLaunchRootMotion();
		zombie.isAttacking = false;
		zombie.isMindControlled = false;
		zombie.beforeDying = true;
		zombie.theStatus = 16;

		var behaviours = zombie.GetComponentsInChildren<MonoBehaviour>(true);
		for (int i = 0; i < behaviours.Length; i++)
		{
			MonoBehaviour b = behaviours[i];
			if (b != null && b != this)
			{
				b.enabled = false;
			}
		}

		var colliders = zombie.GetComponentsInChildren<Collider2D>(true);
		for (int i = 0; i < colliders.Length; i++)
		{
			if (colliders[i] != null) colliders[i].enabled = false;
		}

		if (zombie.TryGetComponent<Rigidbody2D>(out var rb))
		{
			rb.velocity = Vector2.zero;
			rb.angularVelocity = 0f;
			rb.simulated = false;
		}

		if (zombie.shadow.TryGetComponent<Renderer>(out var shadowRenderer))
		{
			shadowRenderer.enabled = false;
		}

		if (zombie.TryGetComponent<SortingGroup>(out var sg))
		{
			sg.sortingLayerName = "up";
		}

		elapsed = 0f;
		enabled = true;
	}

	private void Update()
	{
		if (vehicle == null)
		{
			enabled = false;
			return;
		}
		if (GameAPP.theGameStatus != 0)
		{
			return;
		}
		if (elapsed >= flightDuration)
		{
			Land();
			return;
		}
		UpdateFlight(Time.deltaTime);
	}

	private void UpdateFlight(float dt)
	{
		elapsed = Mathf.Min(flightDuration, elapsed + dt);
		float t = Mathf.Clamp01(elapsed / flightDuration);
		float p = 2f * t - 1f;
		float arcT = Mathf.Clamp01(p * p);
		float endpointY = t <= 0.5f ? launchPosition.y : landingY;
		float y = Mathf.Lerp(peakY, endpointY, arcT);
		float x = Mathf.Lerp(launchPosition.x, landingX, t);

		vehicle.AdjustPosition(vehicle.gameObject, new Vector3(x, y, launchPosition.z));

		if (elapsed >= flightDuration)
		{
			Land();
		}
	}

	private void Land()
	{
		enabled = false;
		if (vehicle == null)
		{
			return;
		}

		Board ownerBoard = vehicle.board;
		int row = vehicle.theZombieRow;
		vehicle.Die(2);

		if (ownerBoard != null && ownerBoard.zombieArray != null)
		{
			GameObject[] snapshot = ownerBoard.zombieArray.ToArray();
			for (int i = 0; i < snapshot.Length; i++)
			{
				GameObject go = snapshot[i];
				if (go == null || !go.TryGetComponent<Zombie>(out var target) || target == null)
				{
					continue;
				}
				if (target == vehicle || target.isMindControlled || target.beforeDying ||
					target.theZombieRow != row || target.theStatus == 1 || target.theHealth <= 0f)
				{
					continue;
				}
				if (target.shadow == null || !Lawnf.InLandStatus(target.theStatus) || target.HasBuff(EffectType.Launch))
				{
					continue;
				}
				if (Mathf.Abs(target.shadow.transform.position.x - landingX) <= tileWidth)
				{
					target.TakeSourcedDamage(DamageType.Squash, crushDamage, PlantType.CaltropUmbrella);
				}
			}
		}

		GameAPP.PlaySound(74, 0.5f, 1f);
		ScreenShake.TriggerShake(0.05f);
	}
}
