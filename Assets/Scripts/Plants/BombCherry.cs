using System.Collections.Generic;
using UnityEngine;

public class BombCherry : MonoBehaviour
{
	public bool isFromZombie;

	public int bombType;

	public int bombRow;
	internal float maLiangDamageMultiplier = 1f;
	internal int? projectileDamage;
	internal bool physicalCherry;
	internal bool hitsAirborne;
	internal System.Action<Zombie> zombieAction;
	internal bool detonateOnStart = true;
	internal float projectileRadius = 1.5f;
	internal int projectileMaxRow = 1;
	internal MixData.PlantType projectileSource = (MixData.PlantType)(-1);

	public GameObject targetPlant;

	private Board board;
	private bool detonated;
	private bool appliesDolphinFragile;
	private bool sputtering = true;
	private int damageToPlant;
	private bool EnemyCherryBullet => isFromZombie
		&& (CherryBombType)bombType is CherryBombType.Bullet or CherryBombType.BulletAll;

	private void Start() { if (detonateOnStart) Detonate(); }

	internal void Detonate()
	{
		if (detonated || GameAPP.board == null) return;
		detonated = true;
		board = GameAPP.board.GetComponent<Board>();
		Vector3 position = base.transform.position;
		base.transform.position = new Vector3(position.x, position.y, 1f);
		if (isFromZombie)
		{
			sputtering = !AdvantureData.GetResult((int)AdvantureLevel.Day4, (int)MissionResult.Second);
			damageToPlant = !sputtering ? 300 : Lawnf.EveBalaced() ? 80 : 1000;
			// PC uses the board's Raised Dolphin state at detonation time.
			appliesDolphinFragile = Lawnf.GetAllZombies(board).Exists(zombie =>
				zombie.theZombieType == (int)ZombieType.UltimateDolphin && zombie.theStatus == (int)ZombieStatus.Raised);
			float radius = projectileDamage.HasValue ? projectileRadius : 1.5f;
			ZombieExplode(position, radius);
			PetPaper.NotifyCherryExplosion(board, position, bombRow, radius, projectileMaxRow);
		}
		else if (projectileDamage.HasValue || bombType == 2)
		{
			Explode(position, projectileDamage.HasValue ? projectileRadius : 1.5f);
		}
		else
		{
			Explode(position, 2f);
		}
	}

	private void Explode(Vector2 explosionPosition, float explosionRadius)
	{
		Collider2D[] array = Physics2D.OverlapCircleAll(explosionPosition, explosionRadius);
		HashSet<Zombie> projectileHits = projectileDamage.HasValue ? new HashSet<Zombie>() : null;
		var reactedPlants = new HashSet<Plant>();
		bool realCherry = Lawnf.TravelAdvanced(AdvBuff.真樱);
		foreach (Collider2D collider2D in array)
		{
			if (collider2D.CompareTag("Plant"))
			{
				if (collider2D.TryGetComponent<Plant>(out var plant) &&
					Mathf.Abs(plant.thePlantRow - bombRow) <= projectileMaxRow && reactedPlants.Add(plant))
					HandlePlants(plant, realCherry);
			}
			else if (collider2D.CompareTag("Zombie") && collider2D.TryGetComponent<Zombie>(out var zombie)
				&& (projectileHits == null || projectileHits.Add(zombie)))
			{
				HitFriendlyBlast(zombie);
			}
		}
		PetPaper.NotifyCherryExplosion(board, explosionPosition, bombRow, explosionRadius, projectileMaxRow);
	}

	internal static void HandlePlants(Plant plant, bool realCherry)
	{
		if (plant == null || plant.thePlantHealth <= 0) return;

		switch ((MixData.PlantType)plant.thePlantType)
		{
			case MixData.PlantType.CherryPot or MixData.PlantType.DragonPot when plant is CherryPot pot:
				pot.RecoverAll(realCherry);
				break;
			case MixData.PlantType.CherryPumpkin when plant is CherryPumpkin pumpkin:
				pumpkin.ChargeByCherry();
				break;
			case MixData.PlantType.UltimateCattail or MixData.PlantType.UltimateFireSeaShroom when plant is IChargeByFire chargeable:
				chargeable.ChargeByFire(60);
				break;
			case MixData.PlantType.UltimateChomper:
			case MixData.PlantType.CherryUltimatePumpkin:
			case MixData.PlantType.CherryNut:
			case MixData.PlantType.BigPumpkin:
				plant.Recover(200);
				plant.FlashOnce();
				break;
		}
	}

	private void HitFriendlyBlast(Zombie zombie)
	{
		if (zombie.isMindControlled || zombie.theStatus == 1) return;
		int petBonus = !isFromZombie ? PetPaper.GetActiveCherryBlastBonus(board) : 0;
		if (projectileDamage.HasValue)
		{
			if (Mathf.Abs(zombie.theZombieRow - bombRow) > projectileMaxRow || !CanHitWithProjectileBlast(zombie))
				return;
			int mult = 1 + petBonus + (!isFromZombie && (bombType == 2 || bombType == 5) && Lawnf.TravelAdvanced(AdvBuff.力大砖飞) ? 2 : 0);
			int damageFromProjectile = projectileDamage.Value * mult;
			if (zombie.theZombieType == (int)ZombieType.CherryNutZombie)
				damageFromProjectile /= 2;
			if (bombType == (int)CherryBombType.IceCharry) zombie.SetFreeze(4f);
			if (damageFromProjectile > 0)
				zombie.TakeSourcedDamage(DamageType.Explode, damageFromProjectile, projectileSource);
			zombieAction?.Invoke(zombie);
			return;
		}
		if (zombie.theZombieType == 107)
		{
			zombie.TakeDamage(10, Mathf.RoundToInt(150 * maLiangDamageMultiplier));
			return;
		}
		if (Mathf.Abs(zombie.theZombieRow - bombRow) > 1) return;
		if (bombType == 2)
		{
			if (zombie.theStatus != 7)
			{
				int mult = 1 + petBonus + (!isFromZombie && Lawnf.TravelAdvanced(AdvBuff.力大砖飞) ? 2 : 0);
				int smallDmg = Mathf.RoundToInt(300 * maLiangDamageMultiplier) * mult;
				zombie.TakeDamage(10, smallDmg);
			}
			return;
		}
		int damage = Mathf.RoundToInt(1800 * maLiangDamageMultiplier);
		if (zombie.theHealth > damage)
		{
			zombie.TakeDamage(10, damage);
			return;
		}
		if (bombType == 1)
			board.GetComponent<CreateCoin>().SetCoin(0, 0, 0, 0, transform.position);
		zombie.Charred();
	}

	private bool CanHitWithProjectileBlast(Zombie target)
	{
		ZombieStatus status = (ZombieStatus)target.theStatus;
		if (!isFromZombie && ((bombType == (int)CherryBombType.BulletAll && status == ZombieStatus.Flying)
			|| (hitsAirborne && TypeMgr.IsAirborneZombie(target))))
			return true;
		return status switch
		{
			ZombieStatus.Dying or ZombieStatus.Snokle_inWater or ZombieStatus.Flying
				or ZombieStatus.Miner_digging or ZombieStatus.Imp_fly or ZombieStatus.Polo_bigJump
				or ZombieStatus.Boss or ZombieStatus.Bungi_wating or ZombieStatus.Bungi_down
				or ZombieStatus.Bungi_up or ZombieStatus.Bungi_awake => false,
			_ => !TypeMgr.IsAirborneZombie(target)
		};
	}

	private void ZombieExplode(Vector2 explosionPosition, float explosionRadius)
	{
		Plant directHit = targetPlant != null ? targetPlant.GetComponent<Plant>() : null;
		if (directHit != null)
		{
			if (Lawnf.GetAllZombies(board).Exists(zombie =>
				zombie.theZombieType == (int)ZombieType.UltimatePaperZombie
				&& !zombie.isMindControlled && zombie.theStatus != (int)ZombieStatus.Paper_lookPaper))
				PaperExplode(directHit);

			bool canPierce = sputtering && !(directHit.isShort && GameAPP.difficulty != 5)
				&& !directHit.isNut && !TypeMgr.BigNut(directHit.thePlantType)
				&& (MixData.PlantType)directHit.thePlantType is not
					(MixData.PlantType.Firecracker or MixData.PlantType.CherryJalapeno);
			int column = directHit.thePlantColumn;
			int row = directHit.thePlantRow;
			PlantTakeDamage(directHit);
			if (!canPierce)
				return;

			bool affectsOtherRows = !Lawnf.EveBalaced();
			foreach (Plant plant in Lawnf.Get3x3Plants(column, row))
			{
				if (plant == null || plant == directHit) continue;
				if ((plant.thePlantRow == row && Mathf.Abs(plant.thePlantColumn - column) == 1)
					|| (affectsOtherRows && plant.thePlantColumn == column && Mathf.Abs(plant.thePlantRow - row) == 1))
					PlantTakeDamage(plant);
			}
		}

		bool affectsPlants = directHit == null && !EnemyCherryBullet && targetPlant == null;
		int layers = LayerMask.GetMask("Zombie", "MindControlledZombie", "Plant");
		var hitZombies = new HashSet<Zombie>();
		var hitPlants = affectsPlants ? new HashSet<Plant>() : null;
		int damage = projectileDamage ?? 300;
		foreach (Collider2D collider in Physics2D.OverlapCircleAll(explosionPosition, explosionRadius, layers))
		{
			if (affectsPlants && collider.TryGetComponent<Plant>(out var plant)
				&& collider.contactCaptureLayers.value != 0
				&& Mathf.Abs(plant.thePlantRow - bombRow) <= projectileMaxRow && hitPlants.Add(plant))
			{
				PlantTakeDamage(plant);
				continue;
			}
			if (!BulletHitFilter.TryResolveZombie(collider, out var zombie)
				|| Mathf.Abs(zombie.theZombieRow - bombRow) > projectileMaxRow
				|| !hitZombies.Add(zombie)) continue;

			if (!zombie.isMindControlled)
			{
				if (zombie.theZombieType == (int)ZombieType.CherrySubmarine)
				{
					if (zombie.theOriginSpeed < 4f) zombie.theOriginSpeed += 0.1f;
					zombie.Recover(damage / 2);
					zombie.UpdateHealthText();
				}
				continue;
			}

			bool cherryNut = zombie.theZombieType == (int)ZombieType.CherryNutZombie;
			if (cherryNut || InLandBlastRange((ZombieStatus)zombie.theStatus))
				zombie.TakeSourcedDamage(DamageType.Explode, cherryNut ? damage / 2 : damage, projectileSource);
		}
	}

	private static bool InLandBlastRange(ZombieStatus status) => status is not
		(ZombieStatus.Dying or ZombieStatus.Snokle_inWater or ZombieStatus.Flying
		or ZombieStatus.Miner_digging or ZombieStatus.Imp_fly or ZombieStatus.Polo_bigJump
		or ZombieStatus.Boss or ZombieStatus.Bungi_wating or ZombieStatus.Bungi_down
		or ZombieStatus.Bungi_up or ZombieStatus.Bungi_awake);

	private void PaperExplode(Plant directHit)
	{
		Vector3 position = directHit.shadow != null ? directHit.shadow.transform.position : directHit.transform.position;
		ParticleManager.Instance?.SetParticle(ParticleType.BombCloud_white, position + Vector3.up * 0.7f, directHit.thePlantRow);
		int column = directHit.thePlantColumn;
		int row = directHit.thePlantRow;
		foreach (Plant plant in Lawnf.Get3x3Plants(column, row))
			if (plant != null && (plant.thePlantColumn == column || plant.thePlantRow == row))
				ApplyPlantDamage(plant, 300);
	}

	private void PlantTakeDamage(Plant plant)
	{
		if (plant == null || TypeMgr.IsCaltrop(plant.thePlantType) || TypeMgr.FlyingPlants(plant.thePlantType))
			return;

		int damage = damageToPlant;

		ApplyFragileDamage(plant, damage);
		if (plant.thePlantHealth <= 0) return;

		switch ((MixData.PlantType)plant.thePlantType)
		{
			case MixData.PlantType.CherryPot or MixData.PlantType.DragonPot when plant is CherryPot pot:
				pot.RecoverAll(false);
				break;
			case MixData.PlantType.LilyPad:
			case MixData.PlantType.UltimateMinigun:
			case MixData.PlantType.Tower_lilyPad:
			case MixData.PlantType.GarlicUltimateChomper:
			case MixData.PlantType.PickaxeStar:
				return;
			case MixData.PlantType.UltimateChomper:
			case MixData.PlantType.CherryNut:
			case MixData.PlantType.CherryUltimatePumpkin:
			case MixData.PlantType.BigPumpkin:
				plant.Recover(200);
				break;
			case MixData.PlantType.CherryPumpkin when plant is CherryPumpkin cherryPumpkin:
				cherryPumpkin.ChargeByCherry();
				break;
			case MixData.PlantType.UltimatePumpkin:
				foreach (var connected in MagnetSystem.GetPlants(plant))
				{
					if (connected != null && (connected.thePlantType == (int)MixData.PlantType.IFVPumpkin ||
						connected.thePlantType == (int)MixData.PlantType.IronPumpkin))
					{
						damage /= 2;
						break;
					}
				}
				ApplyPlantDamage(plant, damage);
				break;
			default:
				var shell = plant.GetProtectingPumpkin();
				if (shell != null && (shell.thePlantType == (int)MixData.PlantType.CherryUltimatePumpkin ||
					shell.thePlantType == (int)MixData.PlantType.CherryPumpkin || shell.thePlantType == (int)MixData.PlantType.BigPumpkin))
					return;
				ApplyPlantDamage(plant, TakesHalfCherryDamage((MixData.PlantType)plant.thePlantType) ? damage / 2 : damage);
				break;
		}
		plant.FlashOnce();
	}

	private void ApplyFragileDamage(Plant plant, int damage)
	{
		var effects = plant.GetEffects();
		if (appliesDolphinFragile)
		{
			float increment = effects.TryGetValue(EffectType.Fragile_plant, out var current) && current.Value >= 3f
				? 0f : 0.03f;
			EffectManager.SetEffect(plant, EffectType.Fragile_plant, 15f, increment);
		}

		if (effects.TryGetValue(EffectType.Fragile_plant, out var effect) && effect is PlantFragileEffect fragile)
			plant.RealTakeDamage((int)(damage * fragile.Value * 0.1f));
	}

	private static bool TakesHalfCherryDamage(MixData.PlantType type) => type switch
	{
		MixData.PlantType.IFVPumpkin or MixData.PlantType.UltimateSpring or MixData.PlantType.IFVIronPuff or
		MixData.PlantType.UltimateHelmetGatling or MixData.PlantType.UltimateCornFume or MixData.PlantType.IronPea or
		MixData.PlantType.TallNutFootball or MixData.PlantType.IronNut or MixData.PlantType.IronStar or
		MixData.PlantType.IronPumpkin or MixData.PlantType.IronPuff or MixData.PlantType.IronFume or
		MixData.PlantType.HelmetFume or MixData.PlantType.IronCorn or MixData.PlantType.IronSquash or
		MixData.PlantType.HelmetGatling or MixData.PlantType.IronMelon => true,
		_ => false
	};

	private void ApplyPlantDamage(Plant plant, int damage)
	{
		var type = physicalCherry || EnemyCherryBullet ? DamageType.PhysicalCherryExplode : DamageType.CherryExplode;
		plant.TakeDamage(damage, (int)type);
	}
}
