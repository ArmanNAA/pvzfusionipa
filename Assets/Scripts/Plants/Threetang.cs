using UnityEngine;

public class Threetang : Tanglekelp
{
	public GameObject shoot1;

	public GameObject shoot3;

	protected override void Update()
	{
		if (GameAPP.theGameStatus == 0)
		{
			PlantShootUpdate();
		}
		base.Update();
	}

	private void AnimShoot()
	{
		if (board == null || board != Board.Instance || !board.TryGetComponent<CreateBullet>(out var factory) || shoot1 == null) return;

		Vector3 position = shoot1.transform.position;
		FireAtRow(factory, position, thePlantRow + 1, 5);
		FireAtRow(factory, position, thePlantRow, 0);
		FireAtRow(factory, position, thePlantRow - 1, 4);
		GameAPP.PlaySound(Random.Range(3, 5));
	}

	private void FireAtRow(CreateBullet factory, Vector3 position, int row, int movement)
	{
		if (row < 0 || row >= board.roadNum) return;
		GameObject projectile = factory.SetBullet(position.x, position.y, row, 29, movement);
		if (projectile != null && projectile.TryGetComponent<Bullet>(out var bullet))
			bullet.theBulletDamage = 20;
	}

	protected override GameObject SearchZombie()
	{
		if (board == null || board.zombieArray == null) return null;
		float originX = shadow != null ? shadow.transform.position.x : transform.position.x;
		foreach (GameObject item in board.zombieArray)
		{
			if (item != null && item.TryGetComponent<Zombie>(out var component) && SearchUniqueZombie(component))
			{
				float targetX = component.shadow != null ? component.shadow.transform.position.x : component.transform.position.x;
				if (Mathf.Abs(component.theZombieRow - thePlantRow) <= 1 && targetX < 9.2f && targetX > originX)
				{
					return item;
				}
			}
		}
		return null;
	}
}
