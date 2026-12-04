using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class HypnoVehicleCharge : MonoBehaviour
{
	public const float RetreatDistance = 0.4f;
	public const float RetreatDuration = 0.32f;
	public const float ChargeSpeed = 32f;

	private Zombie vehicle;
	private Vector2 bodyOffset;
	private Vector2 bodySize;
	private float originX;
	private float retreatTime;
	private float animatorSpeed = 1f;
	private bool charging;
	private bool hasSpeedParameter;
	private long health;

	private readonly List<Collider2D> nearbyColliders = new List<Collider2D>();
	private ContactFilter2D zombieFilter;

	public static bool TryStart(Zombie zombie, long health)
	{
		if (zombie == null || !zombie.Alive || zombie.beforeDying || !TypeMgr.IsDriverZombie(zombie.theZombieType))
		{
			return false;
		}
		if (zombie.GetComponent<HypnoVehicleCharge>() != null)
		{
			return false;
		}

		var comp = zombie.gameObject.AddComponent<HypnoVehicleCharge>();
		comp.health = health;
		comp.Init(zombie);
		return true;
	}

	private void Init(Zombie zombie)
	{
		vehicle = zombie;
		originX = zombie.shadow != null ? zombie.shadow.transform.position.x : zombie.transform.position.x;

		if (zombie.TryGetComponent<Collider2D>(out var col) && zombie.shadow != null)
		{
			Bounds b = col.bounds;
			Vector3 foot = zombie.shadow.transform.position;
			bodyOffset = new Vector2(b.center.x - foot.x, b.center.y - foot.y);
			bodySize = new Vector2(b.extents.x * 2f, b.extents.y * 2f);
		}
		else
		{
			bodyOffset = Vector2.zero;
			bodySize = new Vector2(1.5f, 1.5f);
		}

		zombieFilter = new ContactFilter2D();
		zombieFilter.useLayerMask = true;
		zombieFilter.SetLayerMask(zombie.zombieLayer);

		zombie.enabled = false;
		zombie.StopAllCoroutines();
		zombie.CancelAttack();
		zombie.ClearLaunchRootMotion();
		zombie.isAttacking = false;
		zombie.isMindControlled = true;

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

		if (zombie.anim != null)
		{
			animatorSpeed = zombie.anim.speed;
			zombie.anim.applyRootMotion = false;
			zombie.anim.fireEvents = false;
			AnimatorControllerParameter[] parameters = zombie.anim.parameters;
			for (int i = 0; i < parameters.Length; i++)
			{
				if (parameters[i].name == "Speed")
				{
					hasSpeedParameter = true;
					break;
				}
			}
		}

		retreatTime = 0f;
		charging = false;
	}

	private void Update()
	{
		if (vehicle == null)
		{
			enabled = false;
			return;
		}

		bool paused = GameAPP.theGameStatus != 0;
		if (vehicle.anim != null)
		{
			vehicle.anim.speed = paused ? 0f : animatorSpeed;
		}
		if (paused)
		{
			return;
		}
		if (!vehicle.Alive)
		{
			enabled = false;
			return;
		}

		Vector3 foot = vehicle.shadow != null ? vehicle.shadow.transform.position : vehicle.transform.position;
		float prevX = foot.x;

		if (!charging)
		{
			retreatTime = Mathf.Min(RetreatDuration, retreatTime + Time.deltaTime);
			float t = Mathf.Clamp01(retreatTime / RetreatDuration);
			float ease = t * t * (3f - 2f * t);
			float targetX = originX - ease * RetreatDistance;
			SetGroundPosition(targetX);

			if (retreatTime >= RetreatDuration)
			{
				charging = true;
				if (hasSpeedParameter && vehicle.anim != null)
				{
					vehicle.anim.SetFloat("Speed", 3f);
				}
			}
			return;
		}

		float nextX = prevX + ChargeSpeed * Time.deltaTime;
		SetGroundPosition(nextX);

		Vector3 newFoot = vehicle.shadow != null ? vehicle.shadow.transform.position : vehicle.transform.position;
		KnockAwayAlong(new Vector2(prevX, foot.y), new Vector2(newFoot.x, newFoot.y), health);

		float maxRight = vehicle.board != null ? Lawnf.GetBoxXFromColumn(9) + 2f : 11f;
		if (nextX - originX > maxRight)
		{
			vehicle.Die(2);
			enabled = false;
		}
	}

	private void SetGroundPosition(float x)
	{
		if (vehicle == null) return;
		float landY = Mouse.Instance != null ? Mouse.Instance.GetLandY(x, vehicle.theZombieRow) : vehicle.transform.position.y;
		if (vehicle.board != null && vehicle.board.boardTag.isRoof)
		{
			landY += 0.3f;
		}
		float z = vehicle.shadow != null ? vehicle.shadow.transform.position.z : vehicle.transform.position.z;
		vehicle.AdjustPosition(vehicle.gameObject, new Vector3(x, landY, z));
	}

	private void KnockAwayAlong(Vector2 from, Vector2 to, long health)
	{
		Physics2D.SyncTransforms();
		Vector2 center = (from + to) * 0.5f + bodyOffset;
		Vector2 size = new Vector2(Mathf.Abs(to.x - from.x) + bodySize.x, Mathf.Abs(to.y - from.y) + bodySize.y);

		nearbyColliders.Clear();
		Physics2D.OverlapBox(center, size, 0f, zombieFilter, nearbyColliders);
		foreach (Collider2D col in nearbyColliders)
		{
			if (col == null) continue;
			Zombie target = col.GetComponentInParent<Zombie>();
			if (target == null || target.theZombieRow != vehicle.theZombieRow) continue;
			HypnoVehicleKnockAway.TryStart(target, health);
		}
	}
}
