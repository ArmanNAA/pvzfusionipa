using UnityEngine;

public class TorchWood : Plant
{
	private void OnTriggerEnter2D(Collider2D collision)
	{
		if (!TryGetIncomingBullet(collision, out var bullet)) return;

		switch (JalaTorch.TorchBulletType(bullet))
		{
			case 0:
				JalaTorch.ConvertBullet(bullet, this, 25, 20);
				break;
			case 15:
				JalaTorch.ConvertBullet(bullet, this, 0, 0);
				break;
		}
	}

	protected bool TryGetIncomingBullet(Collider2D collision, out Bullet bullet)
	{
		bullet = null;
		return board != null && board == Board.Instance && collision != null && collision.enabled
			&& collision.TryGetComponent(out bullet) && !bullet.hasHitTarget
			&& bullet.torchWood != gameObject && !bullet.isZombieBullet
			&& (bullet.theBulletRow == thePlantRow || bullet.HitMoveWay is
				BulletMoveWay.Track or BulletMoveWay.Free or BulletMoveWay.SmoothTrack or BulletMoveWay.SuperGatling);
	}
}
