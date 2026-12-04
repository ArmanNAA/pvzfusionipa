using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class HypnoVehicleKnockAway : MonoBehaviour
{
	private const float HorizontalSpeed = 14f;
	private const float VerticalSpeed = 10f;
	private const float SpinSpeed = -900f;

	private Zombie zombie;
	private SpriteRenderer[] renderers;

	public static bool CanKnockAway(Zombie target, long health)
	{
		if (target == null || !target.Alive || target.isMindControlled || target.beforeDying || target.shadow == null)
		{
			return false;
		}
		if (target.GetComponent<HypnoVehicleKnockAway>() != null)
		{
			return false;
		}
		if (TypeMgr.IsGargantuar(target.theZombieType) ||
			TypeMgr.IsDriverZombie(target.theZombieType) ||
			TypeMgr.IsBossZombie(target.theZombieType) ||
			TypeMgr.IsLeaderZombie(target.theZombieType))
		{
			return false;
		}

		long totalHp = (long)Mathf.Max(0, target.theFirstArmorHealth) + (long)Mathf.Max(0f, target.theHealth);
		if (totalHp >= health)
		{
			return false;
		}

		int st = target.theStatus;
		if (st == 7 || st == 16 || (st >= 21 && st <= 24) || st == 44)
		{
			return false;
		}
		return true;
	}

	public static bool TryStart(Zombie target, long health)
	{
		if (!CanKnockAway(target, health))
		{
			return false;
		}

		var comp = target.gameObject.AddComponent<HypnoVehicleKnockAway>();
		comp.zombie = target;

		target.RemoveBuff((int)EffectType.Launch);
		target.RemoveBuff((int)EffectType.Portal);
		target.RemoveBuff((int)EffectType.Kelp);

		target.enabled = false;
		target.StopAllCoroutines();
		target.CancelAttack();
		target.ClearLaunchRootMotion();
		target.isAttacking = false;
		target.beforeDying = true;
		target.theStatus = 16;

		if (target.anim != null)
		{
			target.anim.enabled = false;
		}

		var colliders = target.GetComponentsInChildren<Collider2D>(true);
		for (int i = 0; i < colliders.Length; i++)
		{
			if (colliders[i] != null) colliders[i].enabled = false;
		}

		if (target.TryGetComponent<Rigidbody2D>(out var rb))
		{
			rb.velocity = Vector2.zero;
			rb.angularVelocity = 0f;
			rb.simulated = false;
		}

		comp.renderers = target.GetComponentsInChildren<SpriteRenderer>(true);
		for (int i = 0; i < comp.renderers.Length; i++)
		{
			SpriteRenderer sr = comp.renderers[i];
			if (sr == null) continue;
			if (sr.transform == target.shadow.transform || sr.gameObject.name.StartsWith("Shadow", StringComparison.Ordinal))
			{
				sr.enabled = false;
			}
		}

		var tmp = target.GetComponentInChildren<TMPro.TextMeshPro>(true);
		if (tmp != null)
		{
			tmp.gameObject.SetActive(false);
		}
		if (target.TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var sg))
		{
			sg.sortingLayerName = "up";
		}
		return true;
	}

	private void Update()
	{
		if (zombie == null)
		{
			enabled = false;
			return;
		}
		if (GameAPP.theGameStatus != 0)
		{
			return;
		}

		float dt = Time.deltaTime;
		Transform tf = zombie.transform;
		Vector3 pivot = zombie.shadow != null ? zombie.shadow.transform.position : tf.position;
		tf.RotateAround(pivot, Vector3.forward, SpinSpeed * dt);

		Vector3 pos = tf.position;
		pos.x += HorizontalSpeed * dt;
		pos.y += VerticalSpeed * dt;
		tf.position = pos;

		Vector3 center = zombie.shadow != null ? zombie.shadow.transform.position : tf.position;
		Bounds bounds = new Bounds(center, Vector3.one * 0.5f);
		if (renderers != null)
		{
			for (int i = 0; i < renderers.Length; i++)
			{
				SpriteRenderer sr = renderers[i];
				if (sr != null && sr.enabled && sr.gameObject.activeInHierarchy)
				{
					bounds.Encapsulate(sr.bounds);
				}
			}
		}

		float maxRight = zombie.board != null ? Lawnf.GetBoxXFromColumn(9) + 2f : 11f;
		float maxTop = 8f;
		Camera cam = Camera.main;
		if (cam != null && cam.orthographic)
		{
			Vector3 camPos = cam.transform.position;
			float camRight = camPos.x + cam.orthographicSize * cam.aspect + 1f;
			if (camRight > maxRight) maxRight = camRight;
			maxTop = camPos.y + cam.orthographicSize + 1f;
		}

		if (bounds.min.x > maxRight || bounds.min.y > maxTop)
		{
			zombie.Die(2);
			enabled = false;
		}
	}
}
