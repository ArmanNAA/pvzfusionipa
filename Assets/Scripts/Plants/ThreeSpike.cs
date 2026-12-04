using UnityEngine;

public class ThreeSpike : Caltrop
{
	private float shootTime;

	private const float ShootInterval = 1.5f;
	private const float CompensationDelay = 0.2f;

	protected override void Update()
	{
		base.Update();
		if (GameAPP.theGameStatus == 0 && this.IsPlantActive())
		{
			PlantShootUpdate();
		}
	}

	protected override void PlantShootUpdate()
	{
		shootTime -= Time.deltaTime;
		if (shootTime < 0f)
		{
			shootTime = ShootInterval + Random.Range(-0.1f, 0.1f);
			if (SearchZombie() != null)
			{
				anim?.SetTrigger("shoot");
			}
		}
	}

	private void AnimShoot()
	{
		if (board == null || CreateBullet.Instance == null || !this.IsPlantActive()) return;

		Vector3 origin = (transform.Find("Shoot") ?? transform).position;
		float x = origin.x + 0.1f;
		LaunchSpike(x, origin.y, thePlantRow, BulletMoveWay.MoveRight);
		GameAPP.PlaySound(Random.Range(3, 5));

		if (Lawnf.EveBalaced())
		{
			LaunchSpike(x - 0.2f, origin.y, thePlantRow, BulletMoveWay.MoveRight);
			LaunchSpike(x + 0.2f, origin.y, thePlantRow, BulletMoveWay.MoveRight);
			return;
		}

		LaunchSideSpike(x, origin.y, thePlantRow + 1);
		LaunchSideSpike(x, origin.y, thePlantRow - 1);
	}

	private void LaunchSideSpike(float x, float y, int row)
	{
		if (row < 0 || row >= board.roadNum || board.GetBoxType(thePlantColumn, row) == BoxType.Water)
		{
			Invoke(nameof(ExtraBullet), CompensationDelay);
			return;
		}
		LaunchSpike(x, y, row, BulletMoveWay.MoveRight_threePeater);
	}

	private void LaunchSpike(float x, float y, int row, BulletMoveWay moveWay)
	{
		Port41BulletHelper.SpawnBullet(x, y, row, (int)CreateBullet.BulletType.ThreeSpike,
			(int)moveWay, 5, thePlantType);
	}

	private void ExtraBullet()
	{
		if (!isActiveAndEnabled || !this.IsPlantActive() || board == null) return;
		Vector3 origin = (transform.Find("Shoot") ?? transform).position;
		LaunchSpike(origin.x, origin.y, thePlantRow, BulletMoveWay.MoveRight);
	}

	protected override GameObject SearchZombie()
	{
		if (board == null) return null;
		float originX = shadow != null ? shadow.transform.position.x : transform.position.x;
		float entrance = IOSDisplayAdapter.UsesLetterbox
			? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f) : 9.2f;
		foreach (GameObject item in board.zombieArray)
		{
			if (item == null || !item.TryGetComponent<Zombie>(out var target)
				|| Mathf.Abs(target.theZombieRow - thePlantRow) > 1 || !SearchUniqueZombie(target)) continue;
			float targetX = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
			if (targetX > originX && targetX < entrance) return item;
		}
		return null;
	}
}
