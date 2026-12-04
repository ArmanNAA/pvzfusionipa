using System.Collections.Generic;
using UnityEngine;

public partial class Bullet : MonoBehaviour
{
	public int theBulletType;

	public int theMovingWay;

	public bool isZombieBullet;

	public int theBulletRow;

	public GameObject zombie;

	public GameObject torchWood;

	public float theExistTime;

	public int theBulletDamage = 20;

	public int Damage
	{
		get => theBulletDamage;
		set
		{
			var field = owningBoard != null ? owningBoard : Board.Instance;
			theBulletDamage = !isZombieBullet && field != null && field.bulletStrikeP > 0f
				&& Random.Range(0f, 100f) < field.bulletStrikeP
				? (int)(value * field.bulletStrikeMultiplier)
				: value;
		}
	}

	public bool hasHitTarget;

	// A projectile fired with a two-dimensional aiming input already tests the target's actual collider.
	public bool FreeAim { get; set; }

	public bool isShort;

	public int zombieLayer;

	private Camera mainCamara;

	private bool destructionRequested;
	protected bool IsDestructionRequested => destructionRequested;
	internal float StraightSpeed { get; set; } = 6f;
	public float trackSpeed { get; set; } = 5f;
	private Board owningBoard;
	private bool countedOnBoard;
	private Zombie measuredZombieImpact;

	public Vector2 currentDireciton = new Vector2(1f, 0f);
	public bool cold;

	public bool isFromThreeTorch;

	public int positionInList = -1;

	public int hitTimes;

	public readonly List<GameObject> Z = new List<GameObject>();

	public readonly List<Zombie> zombieToFired = new List<Zombie>();

	public int fireLevel;

	public int zombieBlockType;

	public GameObject shadow;

	public GameObject fireParticle;

	public Sprite sprite;

	public int puffColor;

	public Vector2 startPosition;

	public bool isLand;

	public bool isHot;

	public float g = 2f;

	public GameObject parentPlant;

	public MixData.PlantType fromType = (MixData.PlantType)(-1);

	public float Vx;

	public float Vy;

	public float Y;

	public float originY;

	public bool firstLand;

	protected virtual void Awake()
	{
		if (base.transform.Find("Shadow") != null)
		{
			shadow = base.transform.Find("Shadow").gameObject;
		}
		zombieLayer = LayerMask.GetMask("Zombie");
		startPosition = base.transform.position;
		mainCamara = Camera.main;
	}

	protected virtual void Start()
	{
		if (this is Bullet_cactusStar homingStar)
		{
			// This prefab can carry the orbit state of a captured star even when fired directly.
			homingStar.ReleaseFromBlover();
			if (TryGetComponent<Port41DirectionalBulletMover>(out var straightFlight))
				straightFlight.enabled = false;
		}
		if (isZombieBullet) currentDireciton = Vector2.left;
		SetShadowPosition();
	}

	protected void SetShadowPosition()
	{
		if (!(shadow != null))
		{
			return;
		}
		if (isShort)
		{
			shadow.transform.position = new Vector3(base.transform.position.x, base.transform.position.y - 0.3f);
			return;
		}
		int num = theMovingWay;
		if (((uint)num <= 1u || num == 3) && Mouse.Instance != null)
		{
			shadow.transform.position = new Vector3(shadow.transform.position.x, Mouse.Instance.GetBoxYFromRow(theBulletRow) + 0.2f);
		}
		else
		{
			shadow.transform.position = new Vector3(base.transform.position.x, base.transform.position.y - 0.6f);
		}
	}

	public virtual void Die()
	{
		if (destructionRequested)
			return;

		destructionRequested = true;
		UncountFromBoard();
		try
		{
			OnDeath();
		}
		finally
		{
			Object.Destroy(gameObject);
		}
	}

	internal void TrackOnBoard(Board field)
	{
		if (countedOnBoard || destructionRequested || field == null || field.bulletArray == null) return;
		var list = field.bulletArray;
		int slot = list.FindIndex(current => current == null);
		if (slot < 0)
		{
			slot = list.Count;
			list.Add(this);
		}
		else
		{
			list[slot] = this;
		}
		owningBoard = field;
		positionInList = slot;
		countedOnBoard = true;
		field.currentBulletNum++;
	}

	internal void UntrackFromBoard()
	{
		UncountFromBoard();
		if (owningBoard != null && owningBoard.bulletArray != null)
		{
			var list = owningBoard.bulletArray;
			if (positionInList >= 0 && positionInList < list.Count && list[positionInList] == this)
				list[positionInList] = null;
		}
		positionInList = -1;
		owningBoard = null;
	}

	private void UncountFromBoard()
	{
		if (!countedOnBoard) return;
		countedOnBoard = false;
		if (owningBoard != null)
			owningBoard.currentBulletNum = Mathf.Max(0, owningBoard.currentBulletNum - 1);
	}

	private void OnDestroy()
	{
		UntrackFromBoard();
		BulletHelper.hitBullets.Remove(this);
	}

	protected bool TryRecordDistinctHit(GameObject target)
	{
		if (destructionRequested || target == null || Z.Contains(target))
			return false;

		Z.Add(target);
		return true;
	}

	private int lastBulletTick = -1;

	protected virtual void Update() => Tick(Time.deltaTime);

	public virtual void Tick(float dt)
	{
		if (destructionRequested || (Application.isPlaying && lastBulletTick == Time.frameCount)) return;
		lastBulletTick = Time.frameCount;
		theExistTime += dt;
		if (continuingLob || throwing) return;
		BulletMoveWay movement = HitMoveWay;
		if (theExistTime > 0.75f && movement == BulletMoveWay.Puff
			&& (theMovingWay == 3 || configuredMoveWay == BulletMoveWay.Puff))
		{
			Die();
			return;
		}
		if (movement == BulletMoveWay.Track)
		{
			TrackUpdate();
			return;
		}
		if (configuredMoveWay == BulletMoveWay.Free && movement == BulletMoveWay.Free)
		{
			transform.position += (Vector3)(currentDireciton.normalized * (StraightSpeed * dt));
			return;
		}
		if (!isZombieBullet)
		{
			switch (theMovingWay)
			{
			case 0:
			case 2:
			case 3:
				base.transform.Translate(StraightSpeed * dt * Vector3.right);
				break;
			case 1:
				RollingUpdate();
				break;
			case 4:
				if (theExistTime < 0.5f)
				{
					base.transform.Translate(5.5f * (1f - theExistTime) * (1f - theExistTime) * dt * Vector3.up);
				}
				base.transform.Translate(6f * dt * Vector3.right);
				break;
			case 5:
				if (theExistTime < 0.5f)
				{
					base.transform.Translate(5.5f * (1f - theExistTime) * (1f - theExistTime) * dt * Vector3.down);
				}
				base.transform.Translate(6f * dt * Vector3.right);
				break;
			case (int)BulletMoveWay.Left:
			case (int)BulletMoveWay.Split_left:
				transform.Translate(StraightSpeed * dt * Vector3.left);
				break;
			case (int)BulletMoveWay.Sin:
				transform.position += new Vector3(1f, Mathf.Sin(2f * Mathf.PI * theExistTime), 0f)
					* (StraightSpeed * dt);
				break;
			case -1:
				break;
			}
		}
		else
		{
			base.transform.Translate(StraightSpeed * dt * Vector3.left);
		}
	}

	protected virtual bool CanTrackZombie(Zombie target) => BulletHitFilter.CanSearch(this, target);

	protected virtual bool CanAcquireTrackZombie(Zombie target) => CanTrackZombie(target);

	protected void TrackUpdate()
	{
		if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)
			|| !CanTrackZombie(target))
		{
			zombie = GetNearestZombie();
			target = zombie != null ? zombie.GetComponent<Zombie>() : null;
		}
		if (!BulletHitFilter.TryGetAimPoint(target, out var point))
		{
			transform.position += trackSpeed * Time.deltaTime * (Vector3)currentDireciton.normalized;
			return;
		}

		transform.position = BulletMovement.MoveTowardsInPlane(transform.position, point, trackSpeed * Time.deltaTime);
		Vector2 heading = point - (Vector2)transform.position;
		if (heading.sqrMagnitude > 0.01f)
			currentDireciton = heading;
		float angle = Mathf.Atan2(currentDireciton.y, currentDireciton.x) * Mathf.Rad2Deg;
		transform.rotation = Quaternion.Euler(0f, 0f, angle);

		if (shadow != null)
		{
			var visual = transform.childCount > 0 ? transform.GetChild(0) : transform;
			if (visual == shadow.transform) visual = transform;
			shadow.transform.position = visual.position - Vector3.up * 0.5f;
			shadow.transform.rotation = Quaternion.identity;
		}
	}

	protected GameObject FindClosestTrackedZombie(System.Predicate<Zombie> priority = null)
	{
		var field = owningBoard != null ? owningBoard : Board.Instance;
		if (field == null) return null;

		float entrance = IOSDisplayAdapter.UsesLetterbox
			? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(field) + 0.05f) : 9.2f;
		float closestDistance = float.PositiveInfinity;
		GameObject closest = null;
		foreach (var unit in field.zombieArray)
		{
			if (unit == null || !unit.TryGetComponent<Zombie>(out var target)
				|| (priority == null ? !CanAcquireTrackZombie(target) : !CanTrackZombie(target) || !priority(target))
				|| !BulletHitFilter.TryGetAimPoint(target, out var aim))
				continue;

			float anchorX = target.shadow != null ? target.shadow.transform.position.x : aim.x;
			float distance = (aim - (Vector2)transform.position).sqrMagnitude;
			if (anchorX < entrance && distance < closestDistance)
			{
				closest = unit;
				closestDistance = distance;
			}
		}
		return closest;
	}

	protected virtual GameObject GetNearestZombie()
	{
		var target = FindClosestTrackedZombie();
		if (target != null && CreateBullet.Instance != null)
			CreateBullet.Instance.SetLayer(5, gameObject);
		return target;
	}

	protected virtual void FixedUpdate()
	{
		if (destructionRequested) return;
		if (GameAPP.theGameStatus == 0)
		{
			if (continuingLob && AdvanceLob()) return;
			if (throwing) JumpUpdate();
			if (destructionRequested) return;
		}
		var field = owningBoard != null ? owningBoard : Board.Instance;
		var layout = field != null ? field.SceneLayout : null;
		if (layout != null)
		{
			// Panning the camera must not remove live projectiles in a different part of the board.
			var point = transform.position;
			var bounds = layout.Bounds;
			if (point.x < bounds.xMin - 4f || point.x > bounds.xMax + 4f
				|| point.y < bounds.yMin - 4f || point.y > bounds.yMax + 10f)
				Die();
			return;
		}
		if (mainCamara == null) mainCamara = Camera.main;
		if (mainCamara == null) return;

		Vector3 vector = mainCamara.WorldToScreenPoint(transform.position);
		var target = mainCamara.targetTexture;
		int width = target != null ? target.width : Screen.width;
		int height = target != null ? target.height : Screen.height;
		if (vector.x < 0f || vector.x > width || vector.y < 0f || vector.y > height)
			Die();
	}

	private void RollingUpdate()
	{
		base.transform.Translate(2.5f * Time.deltaTime * Vector3.right);
		if (!isLand)
		{
			base.transform.position = new Vector3(base.transform.position.x, base.transform.position.y - g * Time.deltaTime);
			shadow.transform.position = new Vector3(shadow.transform.position.x, shadow.transform.position.y + g * Time.deltaTime);
			g += 10f * Time.deltaTime;
			if (base.transform.position.y < startPosition.y - 0.6f)
			{
				isLand = true;
			}
		}
	}

	protected virtual void OnTriggerEnter2D(Collider2D collision)
	{
		if (!destructionRequested && !hasHitTarget && collision != null)
		{
			if (collision.CompareTag("Plant") && (isZombieBullet || (Board.Instance != null && Board.Instance.isScaredyDream)))
			{
				if (collision.TryGetComponent<Plant>(out var targetPlant))
					CheckPlant(targetPlant);
			}
			else if (collision.CompareTag("Zombie"))
			{
				if (BulletHitFilter.TryResolveZombie(collision, out var target))
				{
					var field = GetBulletDamageBoard(target.board);
					if (field != null)
						ShowZombieImpact(field, target, () => CheckZombie(target.gameObject));
					else
						CheckZombie(target.gameObject);
				}
			}
		}
	}

	protected bool CheckPlant(Plant plant, bool landing = false)
	{
		if (plant == null || plant.thePlantHealth <= 0 || destructionRequested || hasHitTarget)
			return false;
		if (Board.Instance != null && Board.Instance.isScaredyDream && !isZombieBullet
			&& (theBulletType == 0 || theBulletType == 9) && plant is Shooter shooter && !plant.isShort)
		{
			HitPlantInDream(shooter);
			return true;
		}
		BulletMoveWay movement = HitMoveWay;
		if (!isZombieBullet || plant.thePlantType == 254
			|| (movement != BulletMoveWay.Free && plant.thePlantRow != theBulletRow))
			return false;

		if (landing || movement == BulletMoveWay.Throw)
		{
			if (this is not Bullet_jackbox_black && Blocked(plant))
			{
				Die();
				return true;
			}
			hasHitTarget = true;
			ResolvePlantImpact(plant, landing: true);
			return true;
		}
		if (plant.isShort)
			return false;

		if (plant.isActiveAndEnabled && plant.IsPlantActive()
			&& plant.TryGetComponent<Animator>(out var animator) && animator.speed != 0f)
		{
			if (theBulletType != 256 &&
				(plant.thePlantType is (int)MixData.PlantType.RedEmeraldUmbrella or (int)MixData.PlantType.MelonUmbrella))
			{
				Rebound(plant);
				return true;
			}
			if (plant is Shieldshroom || plant.thePlantType == (int)MixData.PlantType.SwordShieldshroom)
			{
				ReboundFromShield(plant);
				return true;
			}
		}

		if (plant.TryGetPumpkin(out var pumpkin) && !pumpkin.isShort
			&& pumpkin.thePlantColumn == plant.thePlantColumn && pumpkin.thePlantRow == plant.thePlantRow)
			plant = pumpkin;
		ResolvePlantImpact(plant, landing: false);
		return true;
	}

	private void ResolvePlantImpact(Plant plant, bool landing)
	{
		var field = GetBulletDamageBoard(plant.board);
		int health = field != null ? plant.thePlantHealth : 0;
		Vector2 point = transform.position;
		if (landing) HitPlant(plant.gameObject);
		else HitResolvedPlant(plant);
		if (field != null)
			field.ShowBulletHitDamage(point, (long)health - (plant != null ? Mathf.Max(0, plant.thePlantHealth) : 0));
	}

	protected virtual void HitResolvedPlant(Plant plant)
	{
		hitTimes++;
		hasHitTarget = true;
		HitPlant(plant.gameObject);
	}

	private void HitPlantInDream(Shooter shooter)
	{
		if (!(shooter.gameObject != parentPlant))
		{
			return;
		}
		if (shooter.dreamTime == 0f)
		{
			shooter.dreamTime = GetTime(shooter.thePlantType);
			GameObject gameObject = shooter.AnimShoot();
			if (gameObject == null)
			{
				Die();
				return;
			}
			if (!gameObject.TryGetComponent<Bullet>(out var component))
			{
				Die();
				return;
			}
			component.parentPlant = shooter.gameObject;
			component.transform.Translate(0.2f, 0f, 0f);
			if (component.theMovingWay != 1)
			{
				if (AllowUp(shooter.thePlantType))
				{
					SpawnDreamCrossShot(component, shooter, 90);
				}
				if (AllowDown(shooter.thePlantType))
				{
					SpawnDreamCrossShot(component, shooter, -90);
				}
			}
		}
		Die();
	}

	private void SpawnDreamCrossShot(Bullet source, Shooter shooter, int angle)
	{
		var factory = CreateBullet.Instance;
		if (factory == null) return;
		var position = source.transform.position;
		var crossShot = factory.SetBullet(position.x, position.y, source.theBulletRow, source.theBulletType, 2);
		if (crossShot == null || !crossShot.TryGetComponent<Bullet>(out var bullet)) return;
		crossShot.transform.Translate(-0.5f, 0f, 0f);
		Rotate(crossShot, angle);
		bullet.parentPlant = shooter.gameObject;
	}

	private bool AllowUp(int type)
	{
		if (type == 1017 || type == 1030 || type == 1032)
		{
			return true;
		}
		return false;
	}

	private bool AllowDown(int type)
	{
		if (type == 1017 || type == 1032)
		{
			return true;
		}
		return false;
	}

	private float GetTime(int type)
	{
		switch (type)
		{
		case 7:
		case 1000:
		case 1004:
		case 1005:
		case 1023:
		case 1025:
		case 1026:
		case 1034:
		case 1037:
		case 1043:
		case 1046:
			return 0.2f;
		default:
			return 0.05f;
		}
	}

	private void Rotate(GameObject obj, int angle)
	{
		Vector2 vector = Vector2.zero;
		foreach (Transform item in obj.transform)
		{
			if (item.name == "Shadow")
			{
				vector = item.transform.position;
			}
		}
		obj.transform.Rotate(0f, 0f, angle);
		foreach (Transform item2 in obj.transform)
		{
			if (item2.name == "Shadow")
			{
				item2.Rotate(0f, 0f, -angle);
				item2.transform.position = vector;
			}
		}
	}

	protected virtual void CheckZombie(GameObject zombie)
	{
		if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
			return;

		if (!BulletHitFilter.CanHit(this, target))
			return;

		HitResolvedZombie(target);
	}

	protected virtual void HitResolvedZombie(Zombie target)
	{
		hasHitTarget = true;
		var field = target != measuredZombieImpact ? GetBulletDamageBoard(target.board) : null;
		if (field != null)
			ShowZombieImpact(field, target, () => HitZombie(target.gameObject));
		else
			HitZombie(target.gameObject);
	}

	private Board GetBulletDamageBoard(Board targetBoard)
	{
		var field = owningBoard != null ? owningBoard : targetBoard;
		return field != null && field == Board.Instance && field.showBulletDamage ? field : null;
	}

	private void ShowZombieImpact(Board field, Zombie target, System.Action hit)
	{
		Vector2 point = transform.position;
		long health = target.CurrentAllHealth;
		bool hasDamagePop = GameAPP.config?.damagePop == true;
		long reported = hasDamagePop ? field.damageReporter?.GetDamage(fromType) ?? 0L : 0L;
		var previousImpact = measuredZombieImpact;
		measuredZombieImpact = target;
		try
		{
			hit();
		}
		finally
		{
			measuredZombieImpact = previousImpact;
		}
		if (!hasDamagePop || (field.damageReporter?.GetDamage(fromType) ?? 0L) == reported)
			field.ShowBulletHitDamage(point, health - (target != null ? target.CurrentAllHealth : 0L));
	}

	protected virtual void HitPlant(GameObject plant)
	{
		GameAPP.PlaySound(Random.Range(0, 3));
		plant.GetComponent<Plant>().TakeDamage(theBulletDamage);
		Die();
	}

	protected virtual void HitZombie(GameObject zombie)
	{
		if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
		{
			target.TakeSourcedDamage(HitDamageType, theBulletDamage, fromType);
			PlaySound(target);
		}
		Die();
	}

	protected virtual DamageType HitDamageType => DamageType.Normal;

	protected virtual void PlaySound(Zombie zombie)
	{
		if (zombie.theSecondArmorType != 0)
		{
			if (zombie.theSecondArmorType == 1)
			{
				GameAPP.PlaySound(Random.Range(0, 3));
				return;
			}
			if (zombie.theSecondArmorType == 2)
			{
				GameAPP.PlaySound(Random.Range(14, 16));
				return;
			}
		}
		if (zombie.theFirstArmorType != 0)
		{
			if (zombie.theFirstArmorType == 1)
			{
				GameAPP.PlaySound(Random.Range(0, 3));
				GameAPP.PlaySound(Random.Range(12, 14));
				return;
			}
			if (zombie.theFirstArmorType == 2)
			{
				GameAPP.PlaySound(Random.Range(14, 16));
				return;
			}
		}
		switch (zombie.theZombieType)
		{
		case 14:
		case 16:
		case 18:
		case 200:
		case 201:
			GameAPP.PlaySound(Random.Range(14, 16));
			break;
		default:
			GameAPP.PlaySound(Random.Range(0, 3));
			break;
		}
	}

	public void FireZombie(GameObject zombie)
	{
		if (zombie == null || !zombie.TryGetComponent<Zombie>(out var component))
		{
			Die();
			return;
		}
		var field = component != measuredZombieImpact ? GetBulletDamageBoard(component.board) : null;
		if (field != null)
			ShowZombieImpact(field, component, () => component.TakeSourcedDamage(HitDamageType, theBulletDamage, fromType));
		else
			component.TakeSourcedDamage(HitDamageType, theBulletDamage, fromType);
		WarmFireTarget(component);
		if (AllowSputter(component))
		{
			GameAPP.PlaySound(Random.Range(59, 61));
			ParticleManager.Instance?.SetParticle(33, transform.position, component.theZombieRow);
			AttackOtherZombie(component, fromType);
		}
		else
		{
			PlaySound(component);
		}
		Die();
	}

	private void AttackOtherZombie(Zombie zombie, MixData.PlantType fireSource)
	{
		int num = theBulletDamage;
		zombieToFired.Clear();
		foreach (var contact in Physics2D.OverlapCircleAll(transform.position, 1f, zombieLayer))
		{
			if (BulletHitFilter.TryResolveZombie(contact, out var target) && target != zombie
				&& target.theZombieRow == theBulletRow && !target.isMindControlled && target.theHealth > 0
				&& !target.IsAwaitingVisibleEntrance && AllowSputter(target)
				&& !zombieToFired.Contains(target))
				zombieToFired.Add(target);
		}
		int count = zombieToFired.Count;
		if (count == 0)
		{
			return;
		}
		int splashDamage = theBulletType == (int)CreateBullet.BulletType.Cherry
			? num
			: (int)Mathf.Min(Mathf.Max(1, num / count), num * 0.33f);
		foreach (Zombie item in zombieToFired)
		{
			if (item == null) continue;
			item.TakeSourcedDamage(DamageType.Normal, splashDamage, fireSource);
			WarmFireTarget(item);
		}
	}

	private static void WarmFireTarget(Zombie target)
	{
		target.Warm();
		if (Lawnf.TravelAdvanced(9))
			target.SetJalaed();
	}

	private bool AllowSputter(Zombie zombie)
	{
		int status = zombie.theStatus;
		if (status == 1 || status == 7 || status == 9 || status == 10 || status == 12 || status == 20
			|| (status >= 22 && status <= 24) || status == 44 || TypeMgr.IsAirborneZombie(zombie))
			return false;

		// The iOS port also uses second-armor value 2 for its ladder prefab.
		if (zombie.theSecondArmorType >= 1 && zombie.theSecondArmorType <= 6)
			return false;

		int type = zombie.theZombieType;
		if ((type >= 310 && type <= 314) || (type >= 321 && type <= 323) || (type >= 333 && type <= 335))
			return false;

		switch (type)
		{
			case 14: case 16: case 18: case 31: case 38: case 39: case 40:
			case 44: case 46: case 71: case 112: case 200: case 201: case 210:
			case 216: case 219: case 221: case 222: case 234: case 237:
				return false;
			default:
				return true;
		}
	}
}
