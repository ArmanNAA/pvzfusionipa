using UnityEngine;

public class ThreePeater : Shooter
{
	protected override Bullet Shoot1()
	{
		if (board == null || CreateBullet.Instance == null) return null;
		Vector3 position = base.transform.Find("headPos2").Find("Shoot").transform.position;
		float num = position.x + 0.1f;
		float y = position.y;
		int num2 = thePlantRow;
		GameObject obj = CreateBullet.Instance.SetBullet(num, y, num2, GetBulletType(), 0);
		ApplyShotDamage(obj);
		GameAPP.PlaySound(Random.Range(3, 5));
		if (board.roadNum <= 1)
		{
			Invoke(nameof(ExtraBullet), 0.2f);
			return obj != null ? obj.GetComponent<Bullet>() : null;
		}
		if (thePlantRow == 0)
		{
			ShootLower(num, y, num2 + 1);
			Invoke(nameof(ExtraBullet), 0.2f);
			return obj != null ? obj.GetComponent<Bullet>() : null;
		}
		if (thePlantRow == board.roadNum - 1)
		{
			ShootUpper(num, y, num2 - 1);
			Invoke(nameof(ExtraBullet), 0.2f);
			return obj != null ? obj.GetComponent<Bullet>() : null;
		}
		ShootLower(num, y, num2 + 1);
		ShootUpper(num, y, num2 - 1);
		return obj != null ? obj.GetComponent<Bullet>() : null;
	}

	private void ShootUpper(float X, float Y, int row)
	{
		ApplyShotDamage(CreateBullet.Instance.SetBullet(X, Y, row, GetBulletType(), 4));
	}

	private void ShootLower(float X, float Y, int row)
	{
		ApplyShotDamage(CreateBullet.Instance.SetBullet(X, Y, row, GetBulletType(), 5));
	}

	private void ExtraBullet()
	{
		Vector3 position = base.transform.Find("headPos2").Find("Shoot").transform.position;
		float theX = position.x + 0.1f;
		float y = position.y;
		int theRow = thePlantRow;
		if (board != null && thePlantHealth > 0 && CreateBullet.Instance != null)
			ApplyShotDamage(CreateBullet.Instance.SetBullet(theX, y, theRow, GetBulletType(), 0));
	}

	private void ApplyShotDamage(GameObject shot)
	{
		if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
		{
			bullet.Damage = attackDamage;
			bullet.fromType = (MixData.PlantType)thePlantType;
		}
	}

	protected override GameObject SearchZombie()
	{
		if (board == null || board.zombieArray == null) return null;
		float entrance = IOSDisplayAdapter.UsesLetterbox
			? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f) : 9.2f;
		float origin = shadow != null ? shadow.transform.position.x : transform.position.x;
		foreach (GameObject item in board.zombieArray)
		{
			if (item == null || !item.TryGetComponent<Zombie>(out var target)
				|| Mathf.Abs(target.theZombieRow - thePlantRow) > 1) continue;
			float targetX = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
			if (targetX < entrance && targetX > origin && SearchUniqueZombie(target))
				return item;
		}
		return null;
	}
}
