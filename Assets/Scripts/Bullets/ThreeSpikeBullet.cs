using UnityEngine;

public class ThreeSpikeBullet : Bullet
{
	protected override void Update()
	{
		base.Update();
		if (IsDestructionRequested || theMovingWay != (int)BulletMoveWay.MoveRight_threePeater
			|| Mouse.Instance == null)
			return;

		Vector3 position = transform.position;
		float landY = Mouse.Instance.GetLandY(position.x, theBulletRow) + 1f;
		position.y += (landY - position.y) * StraightSpeed * Time.deltaTime;
		transform.position = position;
		if (shadow != null)
			shadow.transform.position = new Vector3(position.x, position.y - 0.7f, shadow.transform.position.z);
	}

	protected override void CheckZombie(GameObject zombie)
	{
		if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)
			|| !BulletHitFilter.CanHitZombie(this, target) || !TryRecordDistinctHit(zombie))
			return;

		HitZombie(zombie);
	}

	protected override void HitZombie(GameObject zombie)
	{
		if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;
		target.TakeSourcedDamage(DamageType.Shieldless, 5, fromType);
		if (CanPunctureVehicle(target))
		{
			float vehicleFraction = AdvantureData.GetResult(30, 2) ? 0.6f : 0.3f;
			target.TakeSourcedDamage(DamageType.Shieldless, (int)(target.theMaxHealth * vehicleFraction), fromType);
			Die();
		}

		PlaySound(target);
	}

	private static bool CanPunctureVehicle(Zombie target) =>
		target is CatapultZombie || (target is DriverZombie || target is Driver_a)
			&& target.theZombieType != (int)ZombieType.UltimateJacksonDriver;

	public override void HitLand()
	{
		GameAPP.PlaySound(Random.Range(0, 3));
		Die();
	}
}
