using UnityEngine;

public class CherryGatling : Shooter
{
	protected override GameObject FireShot() => Shoot1()?.gameObject;

	protected override Bullet Shoot1()
	{
		Transform head = transform.Find("GatlingPea_head");
		if (CreateBullet.Instance == null || head == null || head.childCount == 0) return null;

		Vector3 position = head.GetChild(0).position;
		GameObject shot = CreateBullet.Instance.SetBullet(position.x + 0.1f, position.y, thePlantRow, 1, 0);
		if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

		bullet.Damage = attackDamage;
		bullet.fromType = (MixData.PlantType)thePlantType;
		GameAPP.PlaySound(Random.Range(3, 5));
		return bullet;
	}
}
