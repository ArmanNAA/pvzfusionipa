using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using PlantType = MixData.PlantType;

public class LanternSquash : Squash
{
	private int launchLight;
	private bool hit;
	private bool refunded;
	private bool preparingJump;
	private Vector2 queuedStartJumpPos;

	protected override void SquashUpdate()
	{
		if (preparingJump || shadow == null || board == null)
		{
			return;
		}

		launchLight = Mathf.Max(0, this.GetLightLevel());
		if (launchLight < 1)
		{
			base.SquashUpdate();
			if (targetZombie != null && targetZombie.shadow != null)
			{
				queuedStartJumpPos = targetZombie.shadow.transform.position;
			}
			return;
		}

		float colWidth = Mathf.Abs(Lawnf.GetBoxXFromColumn(1) - Lawnf.GetBoxXFromColumn(0));
		float maxDist = colWidth * 2f + range.x * 0.5f;
		Vector2 selfPos = shadow.transform.position;

		Zombie best = null;
		float nearest = float.MaxValue;
		foreach (GameObject go in board.zombieArray)
		{
			if (go == null || !go.TryGetComponent<Zombie>(out var z) || z == null)
			{
				continue;
			}
			if (z.isMindControlled || z.beforeDying || z.theStatus == (int)ZombieStatus.Dying ||
				z.IsAwaitingVisibleEntrance || z.shadow == null || !IsThrowLandStatus(z))
			{
				continue;
			}
			if (launchLight < 2 && z.theZombieRow != thePlantRow)
			{
				continue;
			}
			float dx = Mathf.Abs(z.shadow.transform.position.x - selfPos.x - 0.5f);
			if ((launchLight < 2 && dx > maxDist) || dx >= nearest)
			{
				continue;
			}
			nearest = dx;
			best = z;
		}

		if (best == null)
		{
			return;
		}

		targetZombie = best;
		queuedStartJumpPos = best.shadow.transform.position;
		if (anim != null)
		{
			anim.SetTrigger(queuedStartJumpPos.x > selfPos.x ? "lookright" : "lookleft");
		}
		GameAPP.PlaySound(Random.Range(72, 74), 0.5f, 1f);
		isAshy = true;
		foreach (BoxCollider2D col in GetComponents<BoxCollider2D>())
		{
			if (col != null) col.enabled = false;
		}
	}

	protected override void AnimMove()
	{
		if (preparingJump || shadow == null)
		{
			return;
		}

		preparingJump = true;
		Vector3 landing;
		if (targetZombie != null && targetZombie.shadow != null)
		{
			landing = targetZombie.shadow.transform.position;
		}
		else if (queuedStartJumpPos != Vector2.zero)
		{
			landing = new Vector3(queuedStartJumpPos.x, queuedStartJumpPos.y, shadow.transform.position.z);
		}
		else
		{
			landing = shadow.transform.position;
		}

		StartCoroutine(Pounce(landing));
	}

	private IEnumerator Pounce(Vector3 landing)
	{
		Vector3 from = shadow != null ? shadow.transform.position : transform.position;
		Zombie lockedTarget = targetZombie;
		int landingRow = lockedTarget != null ? lockedTarget.theZombieRow : thePlantRow;

		float distance = Vector3.Distance(from, landing);
		float riseDuration = Mathf.Clamp(distance * 0.0625f, 0.32f, 0.65f);

		if (anim != null)
		{
			anim.SetTrigger("rise");
		}
		CreateParticle.SetParticle((int)ParticleType.Dirt, from, thePlantRow);

		if (TryGetComponent<LanternSquashFogLight>(out var fogLight))
		{
			fogLight.SetProjection(thePlantColumn, thePlantRow);
		}

		RemoveFromList();
		SetPounceLayer();

		if (launchLight < 2)
		{
			if (lockedTarget != null && !lockedTarget.beforeDying && lockedTarget.shadow != null)
			{
				landing = lockedTarget.shadow.transform.position;
				thePlantRow = lockedTarget.theZombieRow;
				SetPounceLayer();
			}

			Vector3 apex = (from + landing) * 0.5f;
			apex.y = Mathf.Max(from.y, landing.y) + 1.8f;

			float elapsed = 0f;
			while (elapsed < riseDuration)
			{
				if (GameAPP.theGameStatus == 0)
				{
					elapsed += Time.deltaTime;
					float t = Mathf.Clamp01(elapsed / riseDuration);
					Vector3 a = Vector3.Lerp(from, apex, t);
					Vector3 b = Vector3.Lerp(apex, landing, t);
					SetPouncePosition(Vector3.Lerp(a, b, t));
				}
				yield return null;
			}
		}
		else
		{
			float topY = Mathf.Max(landing.y + 8f, 9f);
			Camera cam = Camera.main;
			if (cam != null)
			{
				float camTop = cam.ViewportToWorldPoint(new Vector3(0.5f, 1f, 10f)).y + 2f;
				if (camTop > topY) topY = camTop;
			}

			float ascendDuration = 0.3f;
			float elapsed = 0f;
			while (elapsed < ascendDuration)
			{
				if (GameAPP.theGameStatus == 0)
				{
					elapsed += Time.deltaTime;
					float u = Mathf.Clamp01(elapsed / ascendDuration);
					float eased = 1f - Mathf.Pow(1f - u, 3f);
					Vector3 targetApex = new Vector3(from.x, topY, from.z);
					SetPouncePosition(Vector3.Lerp(from, targetApex, eased));
				}
				yield return null;
			}

			float wait = 2f;
			while (wait > 0f)
			{
				if (GameAPP.theGameStatus == 0)
				{
					wait -= Time.deltaTime;
				}
				yield return null;
			}

			if (lockedTarget != null && !lockedTarget.beforeDying && lockedTarget.theStatus != (int)ZombieStatus.Dying && lockedTarget.shadow != null)
			{
				landing = lockedTarget.shadow.transform.position;
				landingRow = lockedTarget.theZombieRow;
			}

			thePlantRow = landingRow;
			SetPounceLayer();
			Vector3 dropStart = new Vector3(landing.x, topY, landing.z);
			SetPouncePosition(dropStart);

			if (fogLight != null)
			{
				fogLight.SetProjection(Lawnf.GetColumnFromX(landing.x), thePlantRow);
			}

			if (anim != null)
			{
				anim.SetTrigger("fall");
			}

			float fallDuration = 0.32f;
			float fallElapsed = 0f;
			while (fallElapsed < fallDuration)
			{
				if (GameAPP.theGameStatus == 0)
				{
					fallElapsed += Time.deltaTime;
					float t = Mathf.Clamp01(fallElapsed / fallDuration);
					SetPouncePosition(Vector3.Lerp(dropStart, landing, t * t));
				}
				yield return null;
			}
		}

		SetPouncePosition(landing);
		if (anim != null)
		{
			anim.SetTrigger("land");
		}
	}

	private void SetPouncePosition(Vector3 targetPos)
	{
		if (shadow != null)
		{
			transform.position += targetPos - shadow.transform.position;
		}
		else
		{
			transform.position = targetPos;
		}
	}

	public void LandEvent()
	{
		hit = false;
		AttackZombie();
		if (!refunded && shadow != null && ((!hit && launchLight >= 1) || Random.value < (launchLight + 1) * 0.02f))
		{
			refunded = true;
			Lawnf.SetDroppedCard(shadow.transform.position, (PlantType)thePlantType);
		}
	}

	public void FinishPounce()
	{
		Die((int)DieReason.BySelf);
	}

	private void SetPounceLayer()
	{
		if (TryGetComponent<SortingGroup>(out var sg))
		{
			int visualRow = board != null ? board.VisualRow(thePlantRow) : Mathf.Clamp(thePlantRow, 0, 5);
			sg.sortingLayerName = $"bullet{visualRow}";
		}
	}

	protected override void ActionOnZombie(Zombie zombie, int damage)
	{
		hit = true;
		if (zombie == null)
		{
			return;
		}
		int totalDamage = damage + launchLight * 600;
		zombie.TakeSourcedDamage(DamageType.Squash, totalDamage, (PlantType)thePlantType);
	}
}
