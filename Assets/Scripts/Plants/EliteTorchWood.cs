using UnityEngine;

public class EliteTorchWood : Plant
{
	private void OnTriggerEnter2D(Collider2D collision)
	{
		if (board == null || board != Board.Instance || collision == null
			|| !collision.TryGetComponent<Bullet>(out var bullet) || bullet.hasHitTarget
			|| bullet.torchWood == gameObject || bullet.isZombieBullet
			|| (bullet.theMovingWay != 2 && bullet.theBulletRow != thePlantRow))
			return;

		if (bullet.theBulletType == (int)CreateBullet.BulletType.Pea
			|| bullet.theBulletType == (int)CreateBullet.BulletType.Potato)
			board.OrangeFirePea(bullet, this);
	}
}
