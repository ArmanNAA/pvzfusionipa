using UnityEngine;

public class SuperHypno : PeaShooter
{
	protected override GameObject FireShot() => Shoot1()?.gameObject;

	protected override Bullet Shoot1()
	{
		if (board == null || CreateBullet.Instance == null) return null;

		Vector3 origin = (transform.Find("Shoot") ?? transform).position;
		GameObject shot = CreateBullet.Instance.SetBullet(origin.x + 0.1f, origin.y, thePlantRow, 14, 0);
		if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

		bullet.fromType = (MixData.PlantType)thePlantType;
		bullet.Damage = attackDamage > 0 ? attackDamage : this.CalculateAttackDamage(80);
		GameAPP.PlaySound(57);
		return bullet;
	}
}
