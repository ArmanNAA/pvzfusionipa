using UnityEngine;

public class CreateBullet : MonoBehaviour
{
	public enum BulletType
	{
		Pea = 0,
		Cherry = 1,
		Peanut = 2,
		SuperCherry = 3,
		ZombieBlock1 = 4,
		ZombieBlock2 = 5,
		ZombieBlock3 = 6,
		Potato = 7,
		SmallSun = 8,
		Puff = 9,
		PuffPea = 10,
		IronPea = 11,
		ThreeSpike = 12,
		Puff_randomColor = 13,
		Puff_love = 14,
		SnowPea = 15,
		Puff_snowPea = 16,
		IceSpark = 17,
		IceSpark_small = 18,
		Track = 20,
		Puff_snow = 21,
		Puff_dark = 22,
		Doom = 23,
		IceDoom = 24,
		FirePea_yellow = 25,
		FirePea_orange = 26,
		FirePea_red = 27,
		Squash = 28,
		Tangkelp = 29,
		Firekelp = 30,
		SquashKelp = 32,
		NormalTrack = 33,
		IceTrack = 34,
		FireTrack = 35,
		CherrySquashBullet = 36
	}

	public static CreateBullet Instance;

	private void Awake()
	{
		Instance = this;
	}

	public GameObject SetBullet(float theX, float theY, int theRow, int theBulletType, int theMovingWay)
	{
		if (Board.Instance == null) return null;
		GameObject prefab = GameAPP.bulletPrefab[theBulletType];
		if (prefab == null)
		{
			Debug.LogWarning($"未登记的子弹类型：{theBulletType}");
			return null;
		}
		GameObject gameObject = Object.Instantiate(prefab, new Vector3(theX, theY, 1f), Quaternion.identity, base.transform);
		if (!gameObject.TryGetComponent<Bullet>(out var bullet))
			bullet = AddUniqueComponent(theBulletType, gameObject);
		bullet.theBulletType = theBulletType;
		bullet.theBulletRow = theRow;
		bullet.theMovingWay = theMovingWay;
		if (theBulletType is 264 or 266)
			bullet.Damage = 40;
		else if (theBulletType == 267)
			bullet.Damage = 80;
		else if (Port41ContentBootstrap.TryGetBulletDefaultDamage(theBulletType, out int defaultDamage) && defaultDamage > 0)
			bullet.theBulletDamage = defaultDamage;
		if (bullet is Bullet_winterMelon_ultimate winterMelon && theMovingWay == (int)BulletMoveWay.Throw
			&& UltimateWinterCloud.Instance != null && Lawnf.TravelAdvanced(AdvBuff.永寂新星))
		{
			winterMelon.theStatus = BulletStatus.Raised;
			winterMelon.existBlackHole = true;
		}
		SetLayer(theRow, gameObject);
		AddToList(bullet);
		return gameObject;
	}

	private void AddToList(Bullet bullet)
	{
		bullet.TrackOnBoard(Board.Instance);
	}

	public void SetLayer(int theRow, GameObject theBullet)
	{
		var field = Board.Instance;
		int visualRow = field != null ? field.VisualRow(theRow) : theRow;
		if (theBullet.transform.childCount != 0)
		{
			foreach (Transform item in theBullet.transform)
			{
				if (!(item.gameObject.name == "Shadow"))
				{
					if (item.TryGetComponent<SpriteRenderer>(out var component))
					{
						component.sortingOrder += (theRow + 1) * 100;
						component.sortingLayerName = $"bullet{visualRow}";
					}
					else if (item.TryGetComponent<ParticleSystemRenderer>(out var particleRenderer))
					{
						particleRenderer.sortingOrder += (theRow + 1) * 100;
						particleRenderer.sortingLayerName = $"bullet{visualRow}";
					}
				}
			}
		}
		if (theBullet.TryGetComponent<SpriteRenderer>(out var component3))
		{
			component3.sortingOrder += (theRow + 1) * 100 + (field != null ? field.currentBulletNum * 5 : 0);
			component3.sortingLayerName = $"bullet{visualRow}";
		}
	}

	public Bullet AddUniqueComponent(int theBulletType, GameObject bullet)
	{
		Bullet bullet2;
		switch (theBulletType)
		{
		case 0:
			bullet2 = bullet.AddComponent<Pea>();
			break;
		case 10:
			bullet2 = bullet.AddComponent<Pea>();
			bullet2.isShort = true;
			break;
		case 1:
			bullet2 = bullet.AddComponent<CherryBullet>();
			break;
		case 2:
			bullet2 = bullet.AddComponent<NutBullet>();
			break;
		case 3:
			bullet2 = bullet.AddComponent<SuperCherryBullet>();
			break;
		case 4:
			bullet2 = bullet.AddComponent<ZombieBlock>();
			bullet2.zombieBlockType = 0;
			break;
		case 5:
			bullet2 = bullet.AddComponent<ZombieBlock>();
			bullet2.zombieBlockType = 1;
			break;
		case 6:
			bullet2 = bullet.AddComponent<ZombieBlock>();
			bullet2.zombieBlockType = 2;
			break;
		case 7:
			bullet2 = bullet.AddComponent<PotatoPea>();
			break;
		case 8:
			bullet2 = bullet.AddComponent<SmallSun>();
			break;
		case 9:
			bullet2 = bullet.AddComponent<Puff>();
			bullet2.isShort = true;
			break;
		case 11:
			bullet2 = bullet.AddComponent<IronPea>();
			break;
		case 13:
			bullet2 = bullet.AddComponent<PuffRandomColor>();
			break;
		case 14:
			bullet2 = bullet.AddComponent<PuffLove>();
			break;
		case 15:
		case 16:
		case 21:
			bullet2 = bullet.AddComponent<SnowPea>();
			break;
		case 17:
			bullet2 = bullet.AddComponent<IceSpark>();
			break;
		case 18:
			bullet2 = bullet.AddComponent<IceSpark>();
			bullet2.isShort = true;
			break;
		case 22:
			bullet2 = bullet.AddComponent<PuffBlack>();
			break;
		case 23:
			bullet2 = bullet.AddComponent<DoomBullet>();
			break;
		case 24:
			bullet2 = bullet.AddComponent<IceDoomBullet>();
			break;
		case (int)BulletType.FirePea_yellow:
		case (int)BulletType.FirePea_orange:
		case (int)BulletType.FirePea_red:
			bullet2 = bullet.AddComponent<FirePea>();
			bullet2.isHot = true;
			bullet2.fireLevel = theBulletType - (int)BulletType.FirePea_yellow + 1;
			break;
		case 28:
			bullet2 = bullet.AddComponent<SquashBullet>();
			break;
		case 29:
			bullet2 = bullet.AddComponent<KelpBullet>();
			break;
		case 30:
			bullet2 = bullet.AddComponent<FireKelpBullet>();
			break;
		case 12:
			bullet2 = bullet.AddComponent<ThreeSpikeBullet>();
			break;
		case 20:
			bullet2 = bullet.AddComponent<TrackBullet>();
			break;
		case 32:
			bullet2 = bullet.AddComponent<SquashKelpBullet>();
			break;
		case 33:
			bullet2 = bullet.AddComponent<NormalTrack>();
			break;
		case 34:
			bullet2 = bullet.AddComponent<IceTrack>();
			break;
		case 35:
			bullet2 = bullet.AddComponent<FireTrack>();
			break;
		case 36:
			bullet2 = bullet.AddComponent<CherrySquashBullet>();
			break;
		default:
			bullet2 = bullet.AddComponent<Pea>();
			break;
		}
		if (bullet.GetComponent<Collider2D>() == null)
		{
			var col = bullet.AddComponent<BoxCollider2D>();
			col.isTrigger = true;
			col.size = new Vector2(0.4f, 0.4f);
		}
		return bullet2;
	}

    public void RemoveFromList(Bullet bullet)
    {
        if (bullet != null) bullet.UntrackFromBoard();
    }
}
