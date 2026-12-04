using System;
using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class GoldCaltrop : Caltrop
{
	private const float superDuration = 3f;
	private const float superCooldown = 3.5f;
	private const float superBonus = 4f;
	private const float pullRangeInColumns = 3f;

	private readonly List<Zombie> pulledZombies = new List<Zombie>();
	private float superRemaining;

	protected override void Update()
	{
		base.Update();
		if (GameAPP.theGameStatus == 0)
		{
			float dt = Time.deltaTime;
			AdvanceSuper(dt);
			if (superRemaining > 0f)
			{
				CollectPullTargets();
			}
		}
	}

	protected override void UpdateAttackCountDown()
	{
		float speedMult = superRemaining > 0f ? Mathf.Max(1f, thePlantSpeed) : 1f;
		thePlantAttackCountDown -= Time.deltaTime * speedMult;
	}

	public override bool SuperSkill()
	{
		if (thePlantType != (int)PlantType.GoldCaltrop || thePlantHealth <= 0 || isCrashed ||
			!this.IsPlantActive() || board == null || board.over)
		{
			return false;
		}
		if (attributeCountdown > 0f || superRemaining > 0f)
		{
			return false;
		}

		attributeCountdown = superCooldown;
		superRemaining = superDuration;
		this.AddSpeed(superBonus);

		Vector3 pos = shadow != null ? shadow.transform.position : transform.position;
		CreateParticle.SetParticle((int)ParticleType.SuperKillEffect, pos + Vector3.up * 0.75f, thePlantRow);
		GameAPP.PlaySound(66, 0.5f, 1f);
		return true;
	}

	public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
	{
		StopSuper();
		base.OnMove(originalColumn, originalRow, newColumn, newRow);
	}

	protected override void HitContactTarget(Zombie zombie)
	{
		if (thePlantHealth <= 0 || zombie == null)
		{
			return;
		}
		if (superRemaining > 0f)
		{
			int dmg = (int)Math.Min(int.MaxValue, (long)attackDamage * 5L);
			zombie.TakeSourcedDamage(DamageType.Shieldless, dmg, (PlantType)thePlantType);
			return;
		}
		base.HitContactTarget(zombie);
	}

	protected override void KillCar()
	{
		if (thePlantHealth <= 0)
		{
			return;
		}

		Collider2D[] colliders = GetContactColliders();
		for (int i = 0; i < colliders.Length; i++)
		{
			Collider2D col = colliders[i];
			if (col == null) continue;
			Zombie vehicle = col.GetComponentInParent<Zombie>();
			if (vehicle == null || !vehicle.Alive || vehicle.isMindControlled || vehicle.theZombieRow != thePlantRow)
			{
				continue;
			}
			if (!TypeMgr.IsDriverZombie(vehicle.theZombieType) && !TypeMgr.IsVehicleZombie(vehicle))
			{
				continue;
			}

			bool wasSuper = superRemaining > 0f;
			StopSuper();
			vehicle.gameObject.SendMessage("KillByCaltrop", SendMessageOptions.DontRequireReceiver);
			GameAPP.PlaySound(77, 0.5f, 1f);
			if (!wasSuper && !this.TryProtectByCaltropPumpkin(vehicle))
			{
				Die();
			}
			return;
		}
	}

	public override void Crashed()
	{
		if (thePlantHealth > 0 && currentCrashAttacker != null && !currentCrashAttacker.isMindControlled)
		{
			Zombie zombie = currentCrashAttacker;
			if (zombie is JacksonDriverBoss && superRemaining > 0f)
			{
				StopSuper();
				zombie.gameObject.SendMessage("KillByCaltrop", SendMessageOptions.DontRequireReceiver);
				GameAPP.PlaySound(77, 0.5f, 1f);

				if (board != null && zombie.shadow != null && zombie.TryGetComponent<Collider2D>(out var zCol))
				{
					Bounds combinedBounds = default;
					bool hasBounds = false;
					Collider2D[] myCols = GetContactColliders();
					for (int i = 0; i < myCols.Length; i++)
					{
						if (myCols[i] == null) continue;
						if (!hasBounds)
						{
							combinedBounds = myCols[i].bounds;
							hasBounds = true;
						}
						else
						{
							combinedBounds.Encapsulate(myCols[i].bounds);
						}
					}

					float colWidth = board.EnsureGridSystem().ColumnWidth;
					Bounds zBounds = zCol.bounds;
					float shiftX;
					if (hasBounds)
					{
						shiftX = zombie.isMindControlled
							? (combinedBounds.min.x - zBounds.max.x - colWidth)
							: (combinedBounds.max.x - zBounds.min.x + colWidth);
					}
					else
					{
						shiftX = zombie.isMindControlled ? -colWidth : colWidth;
					}

					zombie.ClearLaunchRootMotion();
					Vector3 foot = zombie.shadow.transform.position;
					zombie.AdjustPosition(zombie.gameObject, new Vector3(foot.x + shiftX, foot.y, foot.z));
					Physics2D.SyncTransforms();
				}
				return;
			}

			if (superRemaining > 0f && TypeMgr.IsDriverZombie(zombie.theZombieType))
			{
				StopSuper();
			}
		}

		base.Crashed();
	}

	public override void DieEventMustExecute(DieReason reason = DieReason.Default)
	{
		StopSuper();
		base.DieEventMustExecute(reason);
	}

	private void OnDisable()
	{
		StopSuper();
	}

	private void AdvanceSuper(float dt)
	{
		if (superRemaining <= 0f)
		{
			return;
		}
		if (dt >= superRemaining || board == null || board.over)
		{
			StopSuper();
			return;
		}
		superRemaining -= dt;
	}

	private void StopSuper()
	{
		if (superRemaining > 0f)
		{
			superRemaining = 0f;
			this.AddSpeed(-superBonus);
		}
		for (int i = 0; i < pulledZombies.Count; i++)
		{
			Zombie z = pulledZombies[i];
			if (z != null)
			{
				z.ReleaseGoldCaltropPull(this);
			}
		}
		pulledZombies.Clear();
	}

	private void CollectPullTargets()
	{
		for (int i = pulledZombies.Count - 1; i >= 0; i--)
		{
			Zombie z = pulledZombies[i];
			if (z == null || !z.IsPulledByGoldCaltrop(this))
			{
				pulledZombies.RemoveAt(i);
			}
		}

		if (board == null || board.zombieArray == null)
		{
			return;
		}

		float selfX = shadow != null ? shadow.transform.position.x : transform.position.x;
		float maxX = selfX + board.EnsureGridSystem().ColumnWidth * pullRangeInColumns;

		foreach (GameObject go in board.zombieArray)
		{
			if (go == null || !go.TryGetComponent<Zombie>(out var z) || z == null)
			{
				continue;
			}
			if (z.board != board || z.shadow == null || TypeMgr.IsBossZombie(z.theZombieType))
			{
				continue;
			}
			if (!SearchUniqueZombie(z))
			{
				continue;
			}

			float zx = z.shadow.transform.position.x;
			if (zx <= selfX || zx > maxX)
			{
				continue;
			}

			if (z.TryStartGoldCaltropPull(this))
			{
				pulledZombies.Add(z);
			}
		}
	}
}
