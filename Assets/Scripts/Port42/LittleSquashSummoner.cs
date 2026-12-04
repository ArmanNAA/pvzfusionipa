using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class LittleSquashSummoner
{
	private LittleSquash littleSquash;

	public static bool IsBound(Plant plant)
	{
		if (plant == null || plant.board == null)
		{
			return false;
		}
		if (plant.board.GetBoxType(plant.thePlantColumn, plant.thePlantRow) == BoxType.Water)
		{
			return false;
		}

		Plant pumpkin = plant.GetProtectingPumpkin();
		if (pumpkin != null && pumpkin.thePlantType == (int)PlantType.SquashPumpkin)
		{
			return true;
		}

		foreach (Plant p in Lawnf.Get1x1Plants(plant.thePlantColumn, plant.thePlantRow))
		{
			if (p != null && p.thePlantType == (int)PlantType.SquashPot)
			{
				return true;
			}
		}
		return false;
	}

	public float GetAttributeSpeedBonus(Plant owner)
	{
		Plant squash = GetSquash(owner);
		if (squash == null)
		{
			return 0f;
		}

		int t = squash.thePlantType;
		if (t == (int)PlantType.JalaSquash || t == (int)PlantType.NuclearSquash || t == (int)PlantType.MagnetSquashNut)
		{
			return 2f;
		}
		return 0f;
	}

	private Plant GetSquash(Plant owner)
	{
		if (owner == null || owner.board == null)
		{
			return null;
		}

		foreach (Plant p in Lawnf.Get1x1Plants(owner.thePlantColumn, owner.thePlantRow))
		{
			if (p == null || p == owner || p.thePlantHealth <= 0) continue;
			if (TypeMgr.IsSquash(p.thePlantType))
			{
				return p;
			}
		}
		return null;
	}

	public void Summon(Plant owner) => Summon(owner, null);

	internal void Summon(Plant owner, System.Func<int, GameObject> prefabFallback)
	{
		if (littleSquash != null)
		{
			return;
		}
		if (owner == null || owner.board == null)
		{
			return;
		}
		if (owner.board.GetBoxType(owner.thePlantColumn, owner.thePlantRow) == BoxType.Water)
		{
			return;
		}

		Plant squash = GetSquash(owner);
		if (squash == null)
		{
			return;
		}

		string path = squash.thePlantType switch
		{
			1363 => "items/littlesquash/LittleSquash_corn",
			1441 => "items/littlesquash/LittleSquash_star",
			1343 => "items/littlesquash/LittleSquash_melon",
			1344 => "items/littlesquash/LittleSquash_cherry",
			965 => "items/littlesquash/LittleSquash_nuclear",
			1229 => "items/littlesquash/LittleSquash_hypno",
			248 => "items/littlesquash/LittleSquash_lour",
			902 or (int)PlantType.JalaSquash => "items/littlesquash/LittleSquash_jala",
			_ => "items/littlesquash/LittleSquash"
		};

		GameObject prefab = Resources.Load<GameObject>(path);
		if (prefab == null && squash.thePlantType == 965)
			prefab = Resources.Load<GameObject>("items/littlesquash/LittleSquash_doom");
		if (prefab == null)
			prefab = prefabFallback?.Invoke(squash.thePlantType);
		if (prefab == null)
			prefab = Resources.Load<GameObject>("items/littlesquash/LittleSquash");
		if (prefab == null)
			return;

		Vector3 spawnPos = owner.shadow != null ? owner.shadow.transform.position : owner.transform.position;
		GameObject go = Object.Instantiate(prefab, spawnPos, Quaternion.identity, owner.board.transform);
		if (!go.TryGetComponent<LittleSquash>(out var summoned))
		{
			Object.Destroy(go);
			return;
		}

		littleSquash = summoned;
		summoned.theRow = owner.thePlantRow;
		summoned.board = owner.board;
		summoned.ownerPlant = squash;
		summoned.thePlantType = squash.thePlantType;
		summoned.maxCrashCount = 6;
		summoned.theDamage = Mathf.Max(1, squash.attackDamage / 8);

		if (squash.thePlantType == 1059)
		{
			summoned.theDamage = 225;
		}
		else if (squash.thePlantType == (int)PlantType.SquashMelon)
		{
			summoned.theDamage = squash.attackDamage;
			var squashType = (PlantType)squash.thePlantType;
			summoned.onHit = (row, dmg) =>
			{
				if (UnityEngine.Random.Range(0, 4) != 0 || summoned == null || CreateBullet.Instance == null) return;
				Vector3 p = summoned.transform.position;
				var shotGo = CreateBullet.Instance.SetBullet(p.x, p.y + 0.5f, row, 55, 8);
				if (shotGo != null && shotGo.TryGetComponent<Bullet>(out var b))
				{
					b.Damage = dmg;
					b.Vx = 5f;
					b.Vy = -10f;
					b.fromType = squashType;
				}
			};
		}
		else if (squash.thePlantType == (int)PlantType.SquashCorn)
		{
			summoned.theDamage = squash.attackDamage;
			var squashType = (PlantType)squash.thePlantType;
			summoned.onHit = (row, dmg) =>
			{
				if (summoned == null || CreateBullet.Instance == null) return;
				Vector3 p = summoned.transform.position;
				var shotGo = CreateBullet.Instance.SetBullet(p.x, p.y + 0.5f, row, 59, 8);
				if (shotGo != null && shotGo.TryGetComponent<Bullet>(out var b))
				{
					b.Damage = dmg;
					b.Vx = 5f;
					b.Vy = -10f;
					b.fromType = squashType;
				}
			};
		}
		else if (squash.thePlantType == 902 || squash.thePlantType == (int)PlantType.JalaSquash)
		{
			summoned.theDamage = 1800;
			var boardRef = owner.board;
			var squashType = (PlantType)squash.thePlantType;
			summoned.onHit = (row, _) => boardRef?.boardAction?.CreateFireLine(row, 1800, fromType: (int)squashType);
		}
		else if (squash.thePlantType == (int)PlantType.NuclearSquash)
		{
			int level = squash.GetLevel();
			summoned.theDamage = Mathf.FloorToInt(squash.attackDamage * 0.125f * (1f + 0.5f * level));
		}

		CreateParticle.SetParticle((int)ParticleType.Dirt, spawnPos, owner.thePlantRow);
		GameAPP.PlaySound(22, 0.5f, 1f);
	}
}
