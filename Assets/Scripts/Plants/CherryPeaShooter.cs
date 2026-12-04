using UnityEngine;

public class CherryPeaShooter : Shooter
{
	protected override GameObject FireShot() => Shoot1()?.gameObject;

	protected override Bullet Shoot1()
	{
		if (board == null || CreateBullet.Instance == null) return null;

		Transform muzzle = transform.Find("Shoot") ?? transform;
		Vector3 position = muzzle.position;
		GameObject shot = CreateBullet.Instance.SetBullet(position.x + 0.1f, position.y, thePlantRow,
			(int)CreateBullet.BulletType.Cherry, 0);
		if (shot == null || !shot.TryGetComponent<Bullet>(out var projectile)) return null;

		int damage = attackDamage;
		projectile.Damage = damage > 0 ? damage : this.CalculateAttackDamage(60);
		projectile.parentPlant = gameObject;
		projectile.fromType = (MixData.PlantType)thePlantType;
		GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
		return projectile;
	}
}
