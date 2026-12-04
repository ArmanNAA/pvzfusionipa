using UnityEngine;

public class NutShooter : Shooter
{
	protected override void Update()
	{
		base.Update();
		ReplaceSprite();
	}

	protected override GameObject FireShot() => Shoot1()?.gameObject;

	private void ReplaceSprite()
	{
		if (thePlantHealth < thePlantMaxHealth * 2 / 3 && thePlantHealth > thePlantMaxHealth / 3)
		{
			base.transform.GetChild(1).gameObject.SetActive(value: false);
			base.transform.GetChild(2).gameObject.SetActive(value: true);
			base.transform.GetChild(3).gameObject.SetActive(value: false);
		}
		else if (thePlantHealth < thePlantMaxHealth / 3)
		{
			base.transform.GetChild(1).gameObject.SetActive(value: false);
			base.transform.GetChild(2).gameObject.SetActive(value: false);
			base.transform.GetChild(3).gameObject.SetActive(value: true);
		}
		else
		{
			base.transform.GetChild(1).gameObject.SetActive(value: true);
			base.transform.GetChild(2).gameObject.SetActive(value: false);
			base.transform.GetChild(3).gameObject.SetActive(value: false);
		}
	}

	protected override Bullet Shoot1()
	{
		if (board == null || CreateBullet.Instance == null) return null;

		Vector3 position = (transform.Find("Shoot") ?? transform).position;
		// The stock Bullet maps the PC PeaNut movement (10) to its rolling branch (1).
		GameObject shot = CreateBullet.Instance.SetBullet(position.x + 0.2f, position.y, thePlantRow, 2, 1);
		if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

		bullet.Damage = attackDamage;
		bullet.fromType = (MixData.PlantType)thePlantType;
		GameAPP.PlaySound(Random.Range(3, 5));
		return bullet;
	}
}
