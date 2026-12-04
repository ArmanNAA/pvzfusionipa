using UnityEngine;

public class PeaMine : PotatoMine
{
	private bool deathBurstStarted;

	protected override void Update()
	{
		base.Update();
		if (GameAPP.theGameStatus != 0 || !this.IsPlantActive() || thePlantSpeed <= 0f
			|| anim == null || anim.speed == 0f)
			return;

		SetInterval();
		PlantShootUpdate();
	}

	public GameObject AnimShoot()
	{
		Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
		GameObject shot = CreateBullet.Instance?.SetBullet(origin.x, origin.y + 0.5f, thePlantRow, 7, 0);
		if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

		bullet.Damage = attackDamage;
		bullet.fromType = (MixData.PlantType)thePlantType;
		GameAPP.PlaySound(Random.Range(3, 5));
		return shot;
	}

	private void SetInterval()
	{
		GameObject target = GetNearestZombie();
		float distance = target != null ? target.transform.position.x - transform.position.x : 6f;
		thePlantAttackInterval = Mathf.Lerp(1.5f, 0.5f, (6f - distance) / 5f);
	}

	public override void Die(int reason = 0)
	{
		if (deathBurstStarted) return;
		deathBurstStarted = true;
		base.Die(reason);
	}

	protected override void BombEffect()
	{
		Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
		AoeDamage.SmallBombPotato(origin, 1f, zombieLayer, thePlantRow, attackDamage * 60, thePlantType);
	}

	public override void DieEvent(DieReason reason = DieReason.Default)
	{
		var factory = CreateBullet.Instance;
		if (board == null || factory == null) return;

		Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
		for (int angle = 0; angle < 360; angle += 10)
		{
			// Live mode 2 advances along the projectile's rotated local X axis.
			GameObject shot = factory.SetBullet(origin.x, origin.y, thePlantRow, 7, 2);
			if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) continue;

			shot.transform.rotation = Quaternion.AngleAxis(angle - 90f, Vector3.forward);
			bullet.Damage = attackDamage;
			bullet.fromType = (MixData.PlantType)thePlantType;
		}
	}
}
