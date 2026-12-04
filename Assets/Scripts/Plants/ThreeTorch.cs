using UnityEngine;

public class ThreeTorch : Plant
{
	private int shotsSinceVolley;

	private void OnTriggerEnter2D(Collider2D collision)
	{
		if (!collision.TryGetComponent<Bullet>(out var bullet) || bullet.torchWood == gameObject
			|| bullet.isZombieBullet || bullet.isHot || bullet.theBulletType != (int)CreateBullet.BulletType.Pea
			|| bullet.theBulletRow != thePlantRow || bullet.FreeAim || board == null || CreateBullet.Instance == null)
			return;

		Vector3 origin = transform.GetChild(0).position;
		if (Lawnf.EveBalaced())
		{
			LaunchFirePea(bullet, origin.x, origin.y + 0.3f, thePlantRow, 0);
			LaunchFirePea(bullet, origin.x, origin.y - 0.3f, thePlantRow, 0);
		}
		else
		{
			if (shotsSinceVolley != 1)
				LaunchFirePea(bullet, origin.x, origin.y, thePlantRow, 0);
			if (shotsSinceVolley != 0)
			{
				if (thePlantRow == 0)
					LaunchFirePea(bullet, origin.x + 0.5f, origin.y, thePlantRow, 0);
				else
					LaunchFirePea(bullet, origin.x, origin.y, thePlantRow - 1, 4);

				if (thePlantRow == board.roadNum - 1)
					LaunchFirePea(bullet, origin.x + 0.5f, origin.y, thePlantRow, 0);
				else
					LaunchFirePea(bullet, origin.x, origin.y, thePlantRow + 1, 5);
			}
		}

		shotsSinceVolley = (shotsSinceVolley + 1) % 3;
		bullet.Die();
	}

	private void LaunchFirePea(Bullet source, float x, float y, int row, int moveWay)
	{
		// The stock board attaches the type-25 flame visual to its pea projectile.
		GameObject shot = CreateBullet.Instance.SetBullet(x, y, row, (int)CreateBullet.BulletType.Pea, moveWay);
		if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return;

		board.YellowFirePea(bullet, this, fromThreeTorch: true);
		bullet.Damage = source.Damage + 20;
		bullet.fromType = source.fromType;
		bullet.parentPlant = source.parentPlant;
	}
}
