using System.Collections;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public partial class Zombie : MonoBehaviour
{
	public enum ZombieColor
	{
		Default = 0,
		Cold = 1,
		MindConrolled = 2,
		Jalaed = 3,
		Doom = 4
	}

	public Board board;

	public int theZombieType;

	public int theZombieRow;

	public int theStatus;

	protected LayerMask plantLayer;

	public float theSpeed = 1f;

	public float theOriginSpeed = 1f;

	public float maLiangSpeed = 1f;

	public float freezeSpeed = 1f;

	public float coldSpeed = 1f;

	public float grapSpeed = 1f;

	public int theAttackDamage = 50;

	public float theFreezeCountDown;

	public float theSlowCountDown;

	public float theButterCountDown;

	public bool isMoving = true;

	public bool isAttacking;

	public int baseLayer;

	public bool isMindControlled;

	public bool[] controlledLevel = new bool[7];

	public bool isJalaed;

	public int freezeLevel;

	private int freezeLevel2;

	private int freezeMaxLevel = 100;
    internal void ReduceFreezeResistance(int amount)
    {
        freezeMaxLevel = Mathf.Max(100, freezeMaxLevel - amount);
    }


	public float theHealth = 270f;

	public int theMaxHealth = 270;

	public GameObject theFirstArmor;

	public int theFirstArmorHealth;

	public int theFirstArmorMaxHealth;

	public int theFirstArmorType;

	public int theFirstArmorBroken;

	public GameObject theSecondArmor;

	public int theSecondArmorHealth;

	public int theSecondArmorMaxHealth;

	public int theSecondArmorType;

	public int theSecondArmorBroken;

	public GameObject theAttackTarget;

	public Animator anim;

	protected bool isLoseHand;

	public GameObject shadow;

	private GameObject iceTrap;

	private GameObject grap;

	public GameObject accurateHeart;

	protected float flashTime;

	public bool inWater;

	public bool isStopped;

	public bool isChangingRow;

	private int destinationRow;
	private Vector3 rowStart;
	private float rowStartShadowY;
	private float rowEndShadowY;
	private float rowProgress;

	private bool isDying;

	private int dieReason = -1;

	protected int DeathReason => dieReason;

	public bool isDoom;
	public bool doomWithPit = true;

	private int grapTimes;

	public Game.Damage.DamageCalculator damageCalculator;

	public Game.Damage.DamageCalculator EnsureDamageCalculator()
	{
		if (damageCalculator == null)
		{
			damageCalculator = new Game.Damage.DamageCalculator();
		}
		return damageCalculator;
	}

	private bool droppedSun;

	protected virtual void Awake()
	{
		plantLayer = LayerMask.GetMask("Plant");
		anim = GetComponent<Animator>();
		if (anim != null)
		{
			anim.applyRootMotion = false;
		}
		if (base.transform.Find("Shadow") != null)
		{
			shadow = base.transform.Find("Shadow").gameObject;
		}
	}

	protected virtual void Start()
	{
		if (board != null && !board.isIZ && !board.boardTag.isIZ)
		{
			if (GameAPP.difficulty == 4) theOriginSpeed += 0.1f;
			else if (GameAPP.difficulty == 5) theOriginSpeed += 0.2f;
		}
	}

	private int lastZombieTick = -1;

	protected virtual void Update() => Tick(Time.deltaTime);

	public virtual void Tick(float dt)
	{
		if (Application.isPlaying && lastZombieTick == Time.frameCount) return;
		lastZombieTick = Time.frameCount;
		TickCompatTimers(dt);
		MoveUpdate(dt);
		ZombieUpdate(dt);
		if (theHealth <= 0f)
		{
			Die();
		}
		if (theStatus == 1)
		{
			theHealth -= 0.3f * (float)theMaxHealth / 270f;
		}
		OverRangeDie();
	}

	protected virtual void OverRangeDie()
	{
		if (GameAPP.theGameStatus == 0 && IsOutsideBoardBounds())
		{
			Die(2);
		}
	}

	public virtual void PositionUpdate() { }

	protected virtual void PositionUpdate(float dt) => PositionUpdate();

	protected virtual void ZombieUpdate() { }

	protected virtual void ZombieUpdate(float dt) => ZombieUpdate();

	protected bool IsOutsideBoardBounds()
	{
		var layout = board?.SceneLayout;
		float rightEdge = layout == null ? (isMindControlled ? 10f : 12f)
			: layout.Bounds.xMax + (isMindControlled ? 2f : 4f);
		float leftEdge = layout == null ? -10f : layout.Bounds.xMin - 4f;
		float x = transform.position.x;
		return x > rightEdge || x < leftEdge;
	}

	protected virtual void FixedUpdate()
	{
		OnFixedUpdate();
		FlashUpdate();
		UpdateGoldCaltropPull();
	}

	public virtual void ChangeRow(int targetRow)
	{
		if (board == null || board.roadNum <= 0 || shadow == null || (board.SceneLayout == null && Mouse.Instance == null))
			return;
		targetRow = Mathf.Clamp(targetRow, 0, board.roadNum - 1);
		if (targetRow == theZombieRow)
		{
			return;
		}
		destinationRow = targetRow;
		BeginAdjacentRow();
	}

	private void BeginAdjacentRow()
	{
		isChangingRow = true;
		theZombieRow += destinationRow > theZombieRow ? 1 : -1;
		rowStart = transform.position;
		rowStartShadowY = shadow.transform.position.y;
		float shadowX = shadow.transform.position.x;
		rowEndShadowY = (board.SceneLayout?.HeightAtX(theZombieRow, shadowX)
			?? Mouse.Instance.GetLandY(shadowX, theZombieRow)) + 0.1f + (inWater ? 0.3f : 0f);
		rowProgress = 0f;
		UnitVisualEffectBridge.GetOrAdd(gameObject).SetSortingLayerAndOrder($"zombie{board?.VisualRow(theZombieRow) ?? theZombieRow}", 0);
	}

	private void AdvanceRowChange(float deltaTime)
	{
		if (!isChangingRow || deltaTime <= 0f || freezeSpeed <= 0f || theSpeed <= 0f ||
			(isAttacking && rowProgress >= 0.9f))
		{
			return;
		}
		rowProgress = Mathf.Min(1f, rowProgress + deltaTime * theSpeed / 8f);
		float nextY = Mathf.Lerp(rowStartShadowY, rowEndShadowY, rowProgress);
		var position = transform.position;
		position.x = rowStart.x;
		position.y += nextY - shadow.transform.position.y;
		transform.position = position;
		if (rowProgress < 1f)
		{
			return;
		}
		if (theZombieRow == destinationRow)
			isChangingRow = false;
		else
			BeginAdjacentRow();
	}

	public virtual void Die(int reason = 0)
	{
		if (isDoom)
			reason = 2;
		if (isDying)
		{
			if (reason != dieReason)
				Object.Destroy(base.gameObject);
			return;
		}
		isDying = true;
		dieReason = reason;
		theStatus = 1;
		if (isDoom && board != null && shadow != null && Mouse.Instance != null)
		{
			Vector2 position = new Vector2(shadow.transform.position.x - 0.3f, shadow.transform.position.y + 0.2f);
			board.SetDoom(Mouse.Instance.GetColumnFromX(shadow.transform.position.x), theZombieRow, setPit: doomWithPit, position);
		}
		if (TravelRogueManager.IsLevel) TravelRogueManager.Instance?.RegisterKill(this, reason);
		if (grap != null)
		{
			Object.Destroy(grap);
		}
		ClearFreeze();
		DieEvent();
		onDeath?.Invoke(this);
		EventManager.TriggerEvent(GameEvent.ZombieDeath, this);
		if (HasBuff(EffectType.Ember)) EmberExplode();
		if (!isMindControlled)
		{
			board.theCurrentNumOfZombieUncontroled--;
			if (isGold && board.boardTag.playerShooting) PlayerShootingManager.Instance?.Evolution();
			DropItem();
		}
		switch (reason)
		{
		case 0:
			Object.Destroy(GetComponent<Collider2D>());
			if (shadow != null && shadow.TryGetComponent<SpriteRenderer>(out var shadowSprite))
				shadowSprite.enabled = false;
			if (!TryPlayDeathAnimation())
			{
				DestoryZombie();
			}
			break;
		case 1:
		{
			GameAPP.PlaySound(Random.Range(0, 3));
			Vector2 vector = base.transform.Find("Shadow").transform.position;
			Object.Instantiate(GameAPP.particlePrefab[11], new Vector3(vector.x, vector.y + 1f, 0f), Quaternion.identity).transform.SetParent(GameAPP.board.transform);
			Object.Destroy(base.gameObject);
			break;
		}
		case 2:
			Object.Destroy(base.gameObject);
			break;
		}
	}

	protected virtual void DieEvent()
	{
	}

	private bool TryPlayDeathAnimation()
	{
		if (anim == null || anim.runtimeAnimatorController == null)
			return false;
		string trigger = null;
		foreach (var parameter in anim.parameters)
		{
			if (parameter.type != AnimatorControllerParameterType.Trigger) continue;
			if (parameter.name == "GoDie")
			{
				trigger = parameter.name;
				break;
			}
			if (parameter.name == "crash") trigger = parameter.name;
		}
		if (trigger == null) return false;
		anim.SetTrigger(trigger);
		return true;
	}

	internal bool AwaitVisibleEntrance { private get; set; }

	internal bool IsAwaitingVisibleEntrance
	{
		get
		{
			if (!AwaitVisibleEntrance) return false;
			var view = Camera.main;
			if (view == null || shadow == null)
			{
				AwaitVisibleEntrance = false;
				return false;
			}
			Vector3 point = view.WorldToViewportPoint(shadow.transform.position);
			if (point.z > 0 && point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1)
				AwaitVisibleEntrance = false;
			return AwaitVisibleEntrance;
		}
	}

	public virtual void TakeDamage(int theDamageType, int theDamage)
	{
		TakeDamageCore(theDamageType, theDamage, damageAlreadyAdjusted: false);
	}

	protected void TakeDamageCore(int theDamageType, int theDamage, bool damageAlreadyAdjusted)
	{
		var reportSource = damageReportSource;
		bool fix = damageIsFixed;
		damageReportSource = (MixData.PlantType)(-1);
		damageIsFixed = false;
		if (IsAwaitingVisibleEntrance) return;
		if (damageCalculator != null && damageCalculator.Calculators.Count > 0 && theDamage > 0)
		{
			var dmgCtx = new Game.Damage.DamageContext
			{
				damage = theDamage,
				damageType = (DamageType)theDamageType,
			};
			damageCalculator.CalculateDamage(ref dmgCtx);
			theDamage = (int)System.Math.Min(int.MaxValue, System.Math.Max(0L, dmgCtx.Damage));
		}
		if (!damageAlreadyAdjusted)
		{
			if (theDamage > 0 && theDamageType != (int)DamageType.RealDamage)
			{
				theDamage = Mathf.Max(1, Lawnf.ToInt(GetDamage(theDamage, (DamageType)theDamageType, fix, reportSource)));
			}
			theDamage = AdjustIncomingDamage((DamageType)theDamageType, theDamage, reportSource);
		}
		bool publishDamage = theDamage > 0 && !isDying;
		if (publishDamage && reportSource != (MixData.PlantType)(-1))
			sourcedDamageForEvent = theDamage;
		else if (publishDamage)
		{
			EventManager.TriggerEventOnZombieTakeDamage(new DamageInfo
			{
				zombie = this,
				thePlantType = reportSource,
				damage = theDamage
			});
		}
		ApplyDamage((DamageType)theDamageType, theDamage);
	}

	protected virtual void OnDodge() { }

	protected virtual int AdjustIncomingDamage(DamageType type, int damage) => damage;
	protected virtual int AdjustIncomingDamage(DamageType type, int damage, MixData.PlantType source) =>
		AdjustIncomingDamage(type, damage);

	public virtual void ApplyDamage(DamageType type, int theDamage, MixData.PlantType reportType = (MixData.PlantType)(-1))
	{
		ApplyDamageCore(type, theDamage, reportType, bigDoomNutRollDamage.HasValue);
	}

	private long ApplyDamageCore(DamageType type, int theDamage, MixData.PlantType reportType, bool countRollDamage)
	{
		if (IsAwaitingVisibleEntrance) return 0L;
		long healthBefore = CurrentAllHealth;
		long bodyBefore = countRollDamage ? System.Math.Max(0L, (long)theHealth) : 0L;
		int armor1Before = countRollDamage ? System.Math.Max(0, theFirstArmorHealth) : 0;
		int armor2Before = countRollDamage ? System.Math.Max(0, theSecondArmorHealth) : 0;
		int theDamageType = (int)type;
		flashTime = 0.3f;
		int num = theDamage;
		if (board != null && board.boardStatistics != null && theDamage > 0)
			board.boardStatistics.totalZombieDamage += theDamage;
		if (board != null && reportType != (MixData.PlantType)(-1) && theDamage > 0)
		{
			board.EnsureDamageReporter().Report(reportType, theDamage, new Vector2(transform.position.x, transform.position.y));
			if (TravelRogueManager.IsLevel && !isMindControlled) TravelRogueManager.Run?.RecordDamage(reportType, theDamage);
			if (!isDying)
			{
				EventManager.TriggerEventOnZombieTakeDamage(new DamageInfo
				{
					zombie = this,
					thePlantType = reportType,
					damage = theDamage
				});
			}
		}
		switch (theDamageType)
		{
		case 0:
			if (theSecondArmor != null)
			{
				num = SecondArmorTakeDamage(theDamage);
				if (num == 0)
				{
					goto FinishDamage;
				}
			}
			if (theFirstArmor != null)
			{
				num = FirstArmorTakeDamage(num);
				if (num == 0)
				{
					goto FinishDamage;
				}
			}
			BodyTakeDamage(num);
			break;
		case 1:
		case (int)DamageType.MaxDamage:
			if (theSecondArmor != null)
			{
				SecondArmorTakeDamage(num);
			}
			if (theFirstArmor != null)
			{
				num = FirstArmorTakeDamage(num);
				if (num == 0)
				{
					goto FinishDamage;
				}
			}
			BodyTakeDamage(num);
			break;
		case 2:
			if (theSecondArmor != null)
			{
				num = SecondArmorTakeDamage(theDamage);
				if (num == 0)
				{
					goto FinishDamage;
				}
			}
			SetCold(10f);
			if (theFirstArmor != null)
			{
				num = FirstArmorTakeDamage(num);
				if (num == 0)
				{
					goto FinishDamage;
				}
			}
			BodyTakeDamage(num);
			break;
		case 3:
			if (theSecondArmor != null)
			{
				SecondArmorTakeDamage(num);
			}
			SetCold(10f);
			if (theFirstArmor != null)
			{
				num = FirstArmorTakeDamage(num);
				if (num == 0)
				{
					goto FinishDamage;
				}
			}
			BodyTakeDamage(num);
			break;
		case 4:
			if (theFirstArmor != null)
			{
				num = FirstArmorTakeDamage(num);
				if (num == 0)
				{
					goto FinishDamage;
				}
			}
			BodyTakeDamage(num);
			break;
		case 5:
			SetCold(10f);
			if (theFirstArmor != null)
			{
				num = FirstArmorTakeDamage(num);
				if (num == 0)
				{
					goto FinishDamage;
				}
			}
			BodyTakeDamage(num);
			break;
		case 6:
			BodyTakeDamage(num);
			break;
		case (int)DamageType.Carred:
		case 10:
			if (theSecondArmor != null)
			{
				SecondArmorTakeDamage(theDamage);
			}
			if (theFirstArmor != null)
			{
				// Balloon armour normally consumes the hit to land. A lethal blast
				// can already cover both the remaining armour and body health.
				int lethalOverflow = this is BalloonZombie && num - theFirstArmorHealth >= theHealth
					? num - theFirstArmorHealth : 0;
				num = FirstArmorTakeDamage(num);
				if (num == 0)
				{
					if (lethalOverflow == 0) goto FinishDamage;
					num = lethalOverflow;
				}
			}
			BodyTakeDamage(num);
			break;
		case 11:
			if (theSecondArmor != null)
			{
				SecondArmorTakeDamage(theDamage);
			}
			if (theFirstArmor != null)
			{
				num = FirstArmorTakeDamage(num);
				if (num == 0)
				{
					goto FinishDamage;
				}
			}
			if (theHealth <= (float)num)
			{
				Die(2);
			}
			else
			{
				BodyTakeDamage(num);
			}
			break;
		default:
			if (theSecondArmor != null)
			{
				num = SecondArmorTakeDamage(theDamage);
				if (num == 0) goto FinishDamage;
			}
			if (theFirstArmor != null)
			{
				num = FirstArmorTakeDamage(num);
				if (num == 0) goto FinishDamage;
			}
			BodyTakeDamage(num);
			break;
		}
	FinishDamage:
		if (theHealth < 0f)
		{
			theHealth = 0f;
		}
		if (countRollDamage)
		{
			long bodyLost = System.Math.Max(0L, bodyBefore - System.Math.Max(0L, (long)theHealth));
			long a1Lost = System.Math.Max(0L, armor1Before - System.Math.Max(0, theFirstArmorHealth));
			long a2Lost = System.Math.Max(0L, armor2Before - System.Math.Max(0, theSecondArmorHealth));
			bigDoomNutRollDamage = (bigDoomNutRollDamage ?? 0L) + bodyLost + a1Lost + a2Lost;
		}
		return System.Math.Max(0L, healthBefore - CurrentAllHealth);
	}

	protected virtual int FirstArmorTakeDamage(int theDamage)
	{
		if (theDamage <= 0) return 0;
		if (theDamage < theFirstArmorHealth)
		{
			theFirstArmorHealth -= theDamage;
			return 0;
		}

		int surplus = theDamage - Mathf.Max(0, theFirstArmorHealth);
		Object.Destroy(theFirstArmor);
		FirstArmorFall();
		theFirstArmorHealth = 0;
		theFirstArmorType = 0;
		theFirstArmor = null;
		return surplus;
	}

	protected virtual int SecondArmorTakeDamage(int theDamage)
	{
		if (theDamage <= 0) return 0;
		if (theDamage < theSecondArmorHealth)
		{
			theSecondArmorHealth -= theDamage;
			return 0;
		}

		int surplus = theDamage - Mathf.Max(0, theSecondArmorHealth);
		Object.Destroy(theSecondArmor);
		SecondArmorFall();
		theSecondArmorHealth = 0;
		theSecondArmorType = 0;
		theSecondArmor = null;
		return surplus;
	}

	protected virtual void BodyTakeDamage(int theDamage)
	{
		theHealth -= theDamage;
		if (!isLoseHand && theHealth < (float)(theMaxHealth * 2 / 3))
		{
			isLoseHand = true;
			GameAPP.PlaySound(7);
			for (int i = 0; i < base.transform.childCount; i++)
			{
				Transform child = base.transform.GetChild(i);
				if (child.CompareTag("ZombieHand"))
				{
					Object.Destroy(child.gameObject);
				}
				if (child.CompareTag("ZombieArmUpper"))
				{
					child.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[0];
					child.transform.localScale = new Vector3(4f, 4f, 4f);
				}
				if (child.name == "LoseArm")
				{
					child.gameObject.SetActive(value: true);
					child.gameObject.GetComponent<ParticleSystemRenderer>().sortingLayerName = $"zombie{board?.VisualRow(theZombieRow) ?? theZombieRow}";
					child.gameObject.GetComponent<ParticleSystemRenderer>().sortingOrder += baseLayer + 29;
					AddBodyPartCollisionPlane(child.GetComponent<ParticleSystem>());
					child.AddComponent<ZombieHead>();
				}
			}
		}
		if (!(theHealth < (float)(theMaxHealth / 3)) || theStatus == 1)
		{
			return;
		}
		theStatus = 1;
		GameAPP.PlaySound(7);
		for (int j = 0; j < base.transform.childCount; j++)
		{
			Transform child2 = base.transform.GetChild(j);
			if (child2.CompareTag("ZombieHead"))
			{
				Object.Destroy(child2.gameObject);
			}
			if (child2.name == "LoseHead")
			{
				child2.gameObject.SetActive(value: true);
					AddBodyPartCollisionPlane(child2.GetComponent<ParticleSystem>());
				child2.gameObject.GetComponent<ParticleSystemRenderer>().sortingLayerName = $"zombie{board?.VisualRow(theZombieRow) ?? theZombieRow}";
				child2.gameObject.GetComponent<ParticleSystemRenderer>().sortingOrder += baseLayer + 29;
				child2.AddComponent<ZombieHead>();
				Vector3 localScale = child2.transform.localScale;
				child2.transform.SetParent(board.transform);
				child2.transform.localScale = localScale;
			}
		}
	}

	protected void AddBodyPartCollisionPlane(ParticleSystem part)
	{
		if (part != null && board != null && theZombieRow >= 0 && theZombieRow < board.transform.childCount - 2)
			part.collision.AddPlane(board.transform.GetChild(theZombieRow + 2));
	}

	private void FlashUpdate()
	{
		if (flashTime > 0f)
		{
			if (flashTime > 0.2f)
			{
				SetBrightness(-30f * flashTime + 10f, base.gameObject);
			}
			else if (flashTime > 0f)
			{
				SetBrightness(15f * flashTime + 1f, base.gameObject);
			}
			flashTime = Mathf.Max(0f, flashTime - 0.02f);
			if (flashTime == 0f)
			{
				SetBrightness(1f, base.gameObject);
			}
		}
	}

	protected void SetBrightness(float b, GameObject obj)
	{
		UnitVisualEffectBridge.GetOrAdd(obj).SetBrightness(b);
	}

	protected virtual void OnTriggerStay2D(Collider2D collision)
	{
		if (!isMindControlled && board != null && collision.TryGetComponent<Plant>(out var barrier)
			&& barrier.thePlantRow == theZombieRow && board.HasClimbingLadder(barrier))
		{
			if (theAttackTarget == collision.gameObject)
			{
				theAttackTarget = null;
				isAttacking = false;
				anim?.SetBool("isAttacking", false);
			}
			return;
		}
		if (theStatus != 1 && theAttackTarget == null)
		{
			if (!isMindControlled && collision.TryGetComponent<Plant>(out var component))
			{
				if (board.isTowerDefense && board.boxType[component.thePlantColumn, component.thePlantRow] != 2)
				{
					return;
				}
				if (component.thePlantRow == theZombieRow)
				{
					if (!TypeMgr.IsCaltrop(component.thePlantType))
					{
						theAttackTarget = collision.gameObject;
						anim?.SetBool("isAttacking", value: true);
						isAttacking = true;
					}
					return;
				}
			}
			if (collision.TryGetComponent<Zombie>(out var component2) && component2.isMindControlled == !isMindControlled && component2.theZombieRow == theZombieRow)
			{
				theAttackTarget = collision.gameObject;
				anim?.SetBool("isAttacking", value: true);
				isAttacking = true;
				return;
			}
			if (board.isIZ && collision.TryGetComponent<IZEBrains>(out var component3) && component3.theRow == theZombieRow && !isMindControlled)
			{
				theAttackTarget = component3.gameObject;
				anim?.SetBool("isAttacking", value: true);
				isAttacking = true;
				return;
			}
		}
		if (theStatus != 1)
		{
			if (collision.gameObject == theAttackTarget)
			{
				Zombie component5;
				if (theAttackTarget.TryGetComponent<Plant>(out var component4) && component4.thePlantRow != theZombieRow)
				{
					theAttackTarget = null;
					isAttacking = false;
					anim?.SetBool("isAttacking", value: false);
				}
				else if (theAttackTarget.TryGetComponent<Zombie>(out component5) && component5.theZombieRow != theZombieRow)
				{
					theAttackTarget = null;
					isAttacking = false;
					anim?.SetBool("isAttacking", value: false);
				}
			}
		}
		else if (theStatus == 1)
		{
			theAttackTarget = null;
			isAttacking = false;
		}
	}

	protected virtual void OnTriggerExit2D(Collider2D collision)
	{
		if (theStatus != 1)
		{
			if (collision.gameObject == theAttackTarget)
			{
				theAttackTarget = null;
				isAttacking = false;
				anim?.SetBool("isAttacking", value: false);
			}
		}
		else
		{
			theAttackTarget = null;
			isAttacking = false;
		}
	}

	public void PlayFallSound()
	{
		GameAPP.PlaySound(Random.Range(5, 7));
	}

	public virtual void DestoryZombie()
	{
		StartCoroutine(DecreaseTransparent(UnitVisualEffectBridge.GetOrAdd(gameObject)));
		Object.Destroy(base.gameObject, 0.1f);
	}

	private IEnumerator DecreaseTransparent(UnitVisualEffectBridge visuals)
	{
		float alpha = 1f;
		while ((double)alpha > -0.2)
		{
			visuals.SetTransparency(alpha);
			yield return new WaitForFixedUpdate();
			alpha -= 0.2f;
		}
		visuals.SetTransparency(0f);
	}

	public virtual void PlayEatSound()
	{
		if (theStatus == 1)
		{
			return;
		}
		GameObject gameObject = theAttackTarget;
		if (gameObject != null)
		{
			if (gameObject.TryGetComponent<Plant>(out var component))
			{
				if (isMindControlled)
				{
					isAttacking = false;
					anim?.SetBool("isAttacking", value: false);
					return;
				}
				AttackPlant(component);
			}
			if (gameObject.TryGetComponent<Zombie>(out var component2))
			{
				if (component2.isMindControlled != isMindControlled)
				{
					AttackZombie(component2);
				}
				else
				{
					isAttacking = false;
					anim?.SetBool("isAttacking", value: false);
				}
			}
			if (gameObject.TryGetComponent<IZEBrains>(out var component3))
			{
				if (!isMindControlled)
				{
					AttackBrain(component3);
					return;
				}
				isAttacking = false;
				anim?.SetBool("isAttacking", value: false);
			}
		}
		else
		{
			isAttacking = false;
			anim?.SetBool("isAttacking", value: false);
		}
	}

	private void AttackBrain(IZEBrains brain)
	{
		brain.theHealth -= theAttackDamage;
		GameAPP.PlaySound(Random.Range(8, 10), 0.3f);
		brain.FlashOnce();
	}

	protected virtual void AttackPlant(Plant plant)
	{
		if (plant.OnEat(this)) return;
		if (plant is Garlic)
		{
			EatGarlic(plant);
			return;
		}
		if (plant is ObsidianWallNut obsidian)
		{
			obsidian.RetaliateAgainstBite(this);
		}

		switch (plant.thePlantType)
		{
		case (int)MixData.PlantType.HypnoChomper:
            SetMindControl();
            plant.Die();
            CreatePlant.Instance?.SetPlant(plant.thePlantColumn, plant.thePlantRow, (int)MixData.PlantType.Chomper);
            return;
        case 8:
		case 1023:
		case 1024:
		case 1026:
			SetMindControl(mustControl: true);
			plant.Die();
			return;
		case 900:
			SetMindControl(mustControl: true);
			plant.GetComponent<HyponoEmperor>().restHealth--;
			return;
		case 1041:
		{
			board.CreateFreeze(plant.shadow.transform.position);
			Vector2 vector2 = shadow.transform.position;
			plant.Die();
			Die(2);
			if (board.roadType[theZombieRow] == 1)
			{
				CreateZombie.Instance.SetZombieWithMindControl(0, theZombieRow, 13, vector2.x);
			}
			else
			{
				CreateZombie.Instance.SetZombieWithMindControl(0, theZombieRow, 111, vector2.x);
			}
			return;
		}
		case 1045:
			isDoom = true;
			SetMindControl(mustControl: true);
			plant.Die();
			return;
		case 1022:
		{
			SetMindControl(mustControl: true);
			plant.Die();
			if (theSecondArmorMaxHealth > 0)
			{
				theSecondArmorMaxHealth /= 2;
				theSecondArmorHealth /= 2;
			}
			if (theFirstArmorMaxHealth > 0)
			{
				theFirstArmorMaxHealth /= 2;
				theFirstArmorHealth /= 2;
			}
			if (theHealth > 0f)
			{
				theMaxHealth /= 2;
				theHealth /= 2f;
			}
			Vector2 vector = shadow.transform.position;
			Vector3 localScale = base.transform.localScale;
			base.transform.localScale = new Vector3(0.5f * localScale.x, 0.5f * localScale.y, 0.5f * localScale.z);
			foreach (Transform item in base.transform)
			{
				if (item.TryGetComponent<ParticleSystem>(out var component))
				{
					Vector3 localScale2 = component.transform.localScale;
					component.transform.localScale = new Vector3(0.5f * localScale2.x, 0.5f * localScale2.y, 0.5f * localScale2.z);
				}
			}
			AdjustPosition(base.gameObject, vector);
			base.transform.Translate(0f, 0f, -1f);
			return;
		}
		case 1039:
			SetCold(10f);
			AddfreezeLevel(5);
			break;
		case 1073:
			TakeDamage(4, 20);
			SetJalaed();
			break;
		}
		if (plant.isNut)
		{
			GameAPP.PlaySound(10, 0.3f);
			GameObject gameObject = GameAPP.particlePrefab[5];
			if (plant.thePlantType == 1003)
			{
				gameObject = GameAPP.particlePrefab[6];
			}
			Transform transform = base.transform.Find("Zombie_jaw");
			if (transform != null)
			{
				GameObject obj = Object.Instantiate(gameObject, board.transform);
				obj.name = gameObject.name;
				obj.transform.position = transform.position;
			}
		}
		else
		{
			GameAPP.PlaySound(Random.Range(8, 10), 0.3f);
		}
		plant.FlashOnce();
		if (!plant.isAshy)
		{
			plant.TakeDamage(theAttackDamage);
			if (plant.thePlantHealth <= 0)
			{
				GameAPP.PlaySound(11);
			}
		}
	}

	private void AttackZombie(Zombie zombie)
	{
		zombie.TakeDamage(4, theAttackDamage);
		GameAPP.PlaySound(Random.Range(8, 10));
	}

	protected void DropItem()
	{
		if (board == null) return;
		if (board.isTowerDefense && !droppedSun && CreateCoin.Instance != null && shadow != null)
		{
			switch (theZombieType)
			{
			case 109:
				CreateCoin.Instance.SetCoin(0, 0, 0, 0, shadow.transform.position + new Vector3(0f, 0.5f, 0f));
				CreateCoin.Instance.SetCoin(0, 0, 0, 0, shadow.transform.position + new Vector3(0f, 0.5f, 0f));
				break;
			case 18:
			case 106:
			case 111:
				CreateCoin.Instance.SetCoin(0, 0, 0, 0, shadow.transform.position + new Vector3(0f, 0.5f, 0f));
				CreateCoin.Instance.SetCoin(0, 0, 2, 0, shadow.transform.position + new Vector3(0f, 0.5f, 0f));
				break;
			case 4:
			case 5:
			case 9:
			case 15:
			case 16:
			case 107:
				CreateCoin.Instance.SetCoin(0, 0, 0, 0, shadow.transform.position + new Vector3(0f, 0.5f, 0f));
				break;
			default:
				CreateCoin.Instance.SetCoin(0, 0, 2, 0, shadow.transform.position + new Vector3(0f, 0.5f, 0f));
				break;
			}
			droppedSun = true;
		}
		if (board.isIZ || board.droppedAwardOrOver)
		{
			return;
		}
		if (board.boardTag.isEndless && board.theCurrentSurvivalRound > 0)
		{
			DropWheat();
		}
		if (board.boardTag.randomTravel) DropCard();
		if (board.boardTag.isTreasure && Random.Range(0, 10) == 0)
			TreasureData.DropCard(Position + Vector2.up * 0.5f);
		var tag = board.boardTag;
		if (!droppedSun && !tag.rogueShooting
			&& (tag.zombieDropSun || tag.isSingle || tag.isShooting || tag.isHammerZombie || tag.isHappyRandom))
			ShootingDropSun();
		// Standard Scary Pot finishes only after the last vase and hostile zombie.
		if (ScaryPotLevel.TryHandleVictory(board)) return;
		if (board.boardTag.billiardBall || board.boardTag.isBrick) return;
		if (board.theWave < board.theMaxWave || board.theCurrentNumOfZombieUncontroled > 0) return;
		if (TravelRogueManager.IsLevel && TravelRogueManager.Instance != null)
		{
			board.droppedAwardOrOver = true;
			TravelRogueManager.Instance.CompleteRound();
			return;
		}
		board.droppedAwardOrOver = true;
		if ((GameAPP.theBoardType == (int)LevelType.Survival || PoolEndlessStrategy.IsActive)
			&& board.theCurrentSurvivalRound < board.theSurvivalMaxRound)
		{
			board.EnterNextRound();
			return;
		}
		var trophyPrefab = Resources.Load<GameObject>("board/award/TrophyPrefab");
		var trophy = Object.Instantiate(trophyPrefab, board.transform);
		trophy.name = trophyPrefab.name;
		var position = transform.position + Vector3.up;
		var camera = Camera.main;
		if (camera != null)
		{
			Vector3 viewport = camera.WorldToViewportPoint(position);
			viewport.x = Mathf.Clamp(viewport.x, 0.2f, 0.8f);
			viewport.y = Mathf.Clamp(viewport.y, 0.2f, 0.8f);
			position = camera.ViewportToWorldPoint(viewport);
		}
		position.z = 0f;
		trophy.transform.position = position;
	}

	public virtual void Charred() => Charred(1800);

	public virtual void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
		bool fix = false, DamageType damageType = DamageType.Carred)
	{
		if (!Alive || IsAwaitingVisibleEntrance) return;
		if (AdvantureData.GetResult(6, 1)) damage = Lawnf.ToInt((long)(damage * 1.1f));
		bool survives = GameAPP.difficulty switch
		{
			4 => CurrentFirstHealth > damage * 0.7f,
			5 => CurrentFirstHealth > damage * 0.4f,
			_ => theHealth > damage
		};
		if (survives)
		{
			TakeSourcedDamage(damageType, damage, reportType, fix);
			return;
		}
		if (reportType != (MixData.PlantType)(-1) && board != null)
			board.EnsureDamageReporter().Report(reportType, (long)CurrentFirstHealth, Position);
		if (shadow != null && !inWater && ExistAnim())
		{
			var prefab = Resources.Load<GameObject>("zombies/charred/Zombie_Charred");
			if (prefab != null)
			{
				var charred = Object.Instantiate(prefab, Vector2.zero, Quaternion.identity, board != null ? board.transform : null);
				var foot = charred.transform.Find("Shadow");
				charred.transform.position += shadow.transform.position - (foot != null ? foot.position : charred.transform.position);
				SetLayer(theZombieRow, charred);
			}
		}
		Die(2);
		AdvantureMission.TryAddCount((AdvantureLevel)18);
	}

	protected void TakeCharredDamage(int damage, MixData.PlantType reportType, bool fix, DamageType damageType) =>
		TakeSourcedDamage(damageType == DamageType.MaxDamage ? DamageType.MaxDamage : DamageType.Explode, damage, reportType, fix);

	private bool ExistAnim()
	{
		int num = theZombieType;
		if (num == 16 || num == 18 || num == 201)
		{
			return false;
		}
		return true;
	}

	protected void SetLayer(int theRow, GameObject charred)
	{
		foreach (Transform item in charred.transform)
		{
			Renderer component = item.GetComponent<Renderer>();
			item.GetComponent<Renderer>().sortingOrder += baseLayer;
			component.sortingLayerName = $"zombie{board?.VisualRow(theRow) ?? theRow}";
		}
	}

	public virtual void SetMindControl(bool mustControl = false)
	{
		if (CanBeMindControlled)
		{
			SetLayerMask();
			isJalaed = false;
			RemoveBuff((int)EffectType.Jala);
			RemoveBuff((int)EffectType.Ember);
			ultiEmbered = false;
			ResetArmorBonuses();
			var data = ZombieDataManager.GetZombieData((ZombieType)theZombieType);
			if (data != null && data.theAttackDamage > 0)
			{
				theAttackDamage = data.theAttackDamage;
			}
			if (board != null)
			{
				board.theCurrentNumOfZombieUncontroled--;
			}
			AdvantureMission.TryAddCount((AdvantureLevel)15);
			Vector2 vector = Position;
			isMindControlled = true;
			base.transform.Rotate(0f, 180f, 0f);
			AdjustPosition(base.gameObject, vector);
			base.transform.Translate(0f, 0f, -1f);
			if (isDoom)
			{
				SetColor(base.gameObject, 4);
			}
			else
			{
				SetColor(base.gameObject, 2);
			}
			theAttackTarget = null;
			isAttacking = false;
			if (anim != null && anim.parameters.Any((AnimatorControllerParameter param) => param.name == "isAttacking"))
			{
				anim?.SetBool("isAttacking", value: false);
			}
			DropItem();
			GameAPP.PlaySound(62);
			GameAPP.PlaySound(63);
			GameObject effect = GameAPP.particlePrefab[20];
			if (effect != null && board != null)
			{
				Object.Instantiate(effect, new Vector3(vector.x, vector.y + 1.5f), Quaternion.identity, board.transform);
			}
		}
	}

	private void SetLayerMask()
	{
		base.gameObject.layer = LayerMask.NameToLayer("MindControlledZombie");
		if (TryGetComponent<Collider2D>(out var collider))
			collider.excludeLayers = LayerMask.GetMask("MindControlledZombie");
	}

	public void AdjustPosition(GameObject zombie, Vector3 position)
	{
		if (shadow != null)
		{
			Vector3 position2 = shadow.transform.position;
			Vector3 vector = position - position2;
			zombie.transform.position += vector;
		}
	}

	public void SetColor(GameObject obj, int colorType)
	{
		Color color = default(Color);
		color.a = 1f;
		Color color2 = color;
		if (isJalaed)
		{
			colorType = 3;
		}
		switch (colorType)
		{
		case 1:
			color2.r = 0.3529412f;
			color2.g = 20f / 51f;
			color2.b = 1f;
			break;
		case 2:
			color2.r = 0.8235294f;
			color2.g = 0.47058824f;
			color2.b = 1f;
			break;
		case 3:
			color2.r = 1f;
			color2.g = 32f / 51f;
			color2.b = 32f / 51f;
			break;
		case 4:
			color2.r = 0.8235294f;
			color2.g = 4f / 51f;
			color2.b = 4f / 51f;
			break;
		default:
			color2 = Color.white;
			break;
		}
		if (HasBuff(EffectType.Ember))
		{
			color2 = new Color(0.9302821f, 0.5473478f, 0.9433962f, 1f);
			int colors = 1;
			if (isJalaed)
			{
				color2 += new Color(1f, 32f / 51f, 32f / 51f, 1f);
				colors++;
			}
			if (freezeSpeed == 0f || coldSpeed < 1f || colorType == 1)
			{
				color2 += new Color(0.3529412f, 20f / 51f, 1f, 1f);
				colors++;
			}
			if (PoisonTime > 0f)
			{
				color2 += new Color(0.58f, 1f, 0.56f, 1f);
				colors++;
			}
			if (isGold)
			{
				color2 += new Color(0.9867097f, 1f, 0.6179246f, 1f);
				colors++;
			}
			if (isDoom)
			{
				color2 += new Color(0.8235294f, 4f / 51f, 4f / 51f, 1f);
				colors++;
			}
			if (isMindControlled)
			{
				color2 += new Color(0.8235294f, 0.47058824f, 1f, 1f);
				colors++;
			}
			color2 /= colors;
		}
		UnitVisualEffectBridge.GetOrAdd(obj).SetTintColor(color2);
	}

	public void AddfreezeLevel(int level, int force = 0)
	{
		if (level > 0 && Lawnf.TravelAdvanced(AdvBuff.三尺之寒))
		{
			freezeLevel2 += level;
			int procs = freezeLevel2 / 20;
			freezeLevel2 %= 20;
			if (procs > 0)
			{
				int iceDamage = Mathf.FloorToInt(TotalAllHealth * 0.001f * procs);
				if (iceDamage > 0)
				{
					TakeDamage((int)DamageType.Shieldless, iceDamage);
				}
			}
		}
		else if (!Lawnf.TravelAdvanced(AdvBuff.三尺之寒))
		{
			freezeLevel2 = 0;
		}
		freezeLevel += level;
		if (freezeLevel >= freezeMaxLevel && freezeSpeed != 0f)
		{
			freezeLevel = 0;
			if (freezeMaxLevel < 1000)
			{
				freezeMaxLevel += 100;
			}
			SetFreeze(4f, force);
		}
	}

	public virtual void SetJalaed()
	{
		if (theStatus == 1 || isJalaed) return;
		isJalaed = true;
		Warm();
	}

	// Keep the single-argument virtual entry point used by the port's existing zombie overrides.
	public virtual void SetFreeze(float time, int theFreezeLevel) => SetFreeze(time);

	public virtual void SetFreeze(float time)
	{
		if (!Alive || time <= 0f || HasBuff(EffectType.Immune) || HasNearbyColdProtection())
		{
			return;
		}
		switch ((ZombieStatus)theStatus)
		{
		case ZombieStatus.Pol_jump:
		case ZombieStatus.Dolphinrider_jump:
		case ZombieStatus.Flying:
		case ZombieStatus.Imp_fly:
			SetCold(10f);
			return;
		case ZombieStatus.Miner_digging:
		case ZombieStatus.Miner_rising:
			return;
		}
		if (Lawnf.TravelAdvanced(AdvBuff.极致之冰)) time *= 1.25f;
		if (ultiEmbered) time *= 1.25f;
		if (AdvantureData.GetResult(17, 1)) time *= 1.1f;

		bool wasFrozen = isFrozen;
		theFreezeCountDown = Mathf.Max(theFreezeCountDown, time);
		freezeSpeed = 0f;
		ApplyColdState(10f + time, ColdMovementMultiplier);
		if (!wasFrozen && Alive && !inWater && theZombieType is not (44 or 46) && shadow != null)
		{
			GameObject original = Resources.Load<GameObject>("image/ice/icetrap");
			if (original != null)
			{
				iceTrap = Object.Instantiate(original, shadow.transform.position, Quaternion.identity, transform);
				if (iceTrap.TryGetComponent<SpriteRenderer>(out var renderer))
				{
					renderer.sortingLayerName = $"particle{board?.VisualRow(theZombieRow) ?? theZombieRow}";
				}
			}
		}
	}

	internal void ClearFreeze()
	{
		bool wasFrozen = isFrozen;
		if (!wasFrozen && iceTrap == null)
		{
			return;
		}
		theFreezeCountDown = 0f;
		freezeSpeed = 1f;
		freezeLevel = 0;
		RemoveBuff((int)EffectType.Freeze);
		if (iceTrap != null)
		{
			Object.Destroy(iceTrap);
			iceTrap = null;
		}
		RefreshControlTint();
		if (wasFrozen && Alive && Lawnf.TravelAdvanced(AdvBuff.三尺之寒))
		{
			int damage = Lawnf.ToInt((long)(TotalAllHealth * 0.1f));
			if (damage > 0) TakeDamage((int)DamageType.Shieldless, damage);
		}
		if (shadow == null)
		{
			return;
		}
		GameObject prefab = Resources.Load<GameObject>("particle/prefabs/IceTrap");
		if (prefab == null)
		{
			return;
		}
		Vector2 position = (Vector2)shadow.transform.position + Vector2.up;
		GameObject effect = Object.Instantiate(prefab, position, Quaternion.identity, board != null ? board.transform : null);
		if (effect.TryGetComponent<ParticleSystemRenderer>(out var renderer))
		{
			renderer.sortingLayerName = $"particle{board?.VisualRow(theZombieRow) ?? theZombieRow}";
		}
	}

	private float ColdMovementMultiplier
	{
		get
		{
			float speed = Lawnf.TravelAdvanced(AdvBuff.极致之冰) ? 0.4f : 0.5f;
			return HasBuff(EffectType.Ember) ? speed * 0.9f : speed;
		}
	}

	public virtual void SetCold(float time) => ApplyCold(time, ColdMovementMultiplier);

	internal void ApplyCold(float time, float speed)
	{
		if (!Alive || time <= 0f || HasBuff(EffectType.Immune) || HasNearbyColdProtection()) return;
		ApplyColdState(time, speed);
	}

	private void ApplyColdState(float time, float speed)
	{
		bool removedWarmth = HasBuff(EffectType.Jala);
		isJalaed = false;
		RemoveBuff((int)EffectType.Jala);
		if (removedWarmth && Lawnf.TravelAdvanced(3009)) AdvBuffData.元素反应.Explode(this);
		if (!Alive) return;
		if (theSlowCountDown <= 0f || removedWarmth) GameAPP.PlaySound((int)SoundType.Frozen, 0.5f, 1f);
		theSlowCountDown = Mathf.Max(theSlowCountDown, time);
		coldSpeed = Mathf.Min(coldSpeed, speed);
		RefreshControlTint();
	}

	internal void ClearCold()
	{
		theSlowCountDown = 0f;
		coldSpeed = 1f;
		RefreshControlTint();
	}

	private bool HasNearbyColdProtection()
	{
		if (board?.zombieArray == null) return false;
		foreach (var unit in board.zombieArray)
		{
			if (unit != null && unit.TryGetComponent<Zombie>(out var zombie) && zombie.Alive
				&& zombie.theZombieType == (int)ZombieType.UltimateJacksonDriver && Mathf.Abs(zombie.theZombieRow - theZombieRow) <= 2
				&& Vector2.Distance(zombie.Position, Position) < 4f)
				return true;
		}
		return false;
	}

	public void SetGrap(float time)
	{
		if (grap == null)
		{
			GameObject original = Resources.Load<GameObject>("bullet/other/Grap");
			Vector2 vector = shadow.transform.position;
			vector = new Vector2(vector.x, vector.y + 0.25f);
			GameObject gameObject = Object.Instantiate(original, vector, Quaternion.identity);
			gameObject.transform.SetParent(base.transform);
			gameObject.GetComponent<SpriteRenderer>().sortingLayerName = $"zombie{board?.VisualRow(theZombieRow) ?? theZombieRow}";
			gameObject.GetComponent<SpriteRenderer>().sortingOrder = baseLayer + 29;
			grap = gameObject;
			GameAPP.PlaySound(71);
		}
		theSlowCountDown += time;
		int num = theMaxHealth + theFirstArmorMaxHealth;
		if (grapTimes > 5)
		{
			TakeDamage(1, (int)(0.01f * (float)num));
		}
		else if (grapTimes > 10)
		{
			TakeDamage(1, (int)(0.03f * (float)num));
		}
		else if (grapTimes > 15)
		{
			TakeDamage(1, (int)(0.05f * (float)num));
		}
		if (grapTimes >= 30)
		{
			TakeDamage(1, num);
		}
		grapTimes++;
		grapSpeed = 0.5f;
	}

	public void Warm(int warmType = 0)
	{
		freezeLevel = 0;
		ClearFreeze();
		RemoveBuff((int)EffectType.Freeze);
		ClearIceDoomFreezeState();
		RemoveBuff((int)EffectType.Cold);
		RemoveBuff((int)EffectType.Poison);
		if (warmType == 0 && grap == null)
		{
			theSlowCountDown = 0f;
			RestoreSpeed();
			return;
		}
		coldSpeed = 1f;
		RefreshControlTint();
	}

	private void RestoreSpeed()
	{
		coldSpeed = 1f;
		grapSpeed = 1f;
		if (grap != null)
		{
			Object.Destroy(grap);
			grap = null;
		}
		RefreshControlTint();
	}

	private void RefreshControlTint()
	{
		if (freezeSpeed == 0f || coldSpeed < 1f)
		{
			SetColor(gameObject, 1);
		}
		else if (_kelpedTimer > 0f && !isJalaed && !HasBuff(EffectType.Ember))
		{
			UpdateColor(ZombieColor.Cold);
		}
		else
		{
			SetColor(gameObject, isMindControlled ? (isDoom ? 4 : 2) : 0);
		}
	}

	protected void MoveUpdate() => MoveUpdate(Time.deltaTime);

	protected virtual void MoveUpdate(float deltaTime)
	{
		PositionUpdate(deltaTime);
		UpdatePoison(deltaTime);
		UpdateControlImmunity(deltaTime);
		UpdatePortal(deltaTime);
		if (theSlowCountDown > 0f)
		{
			theSlowCountDown = Mathf.Max(0f, theSlowCountDown - deltaTime);
			if (theSlowCountDown == 0f)
			{
				RestoreSpeed();
			}
		}
		else if (coldSpeed < 1f || grapSpeed < 1f)
		{
			RestoreSpeed();
		}
		if (theFreezeCountDown > deltaTime)
		{
			theFreezeCountDown -= deltaTime;
		}
		else
		{
			ClearFreeze();
		}
		if (theButterCountDown > 0f)
		{
			theButterCountDown = Mathf.Max(0f, theButterCountDown - deltaTime);
		}
		if (_kelpedTimer > deltaTime)
		{
			_kelpedTimer -= deltaTime;
		}
		else if (_kelpedTimer > 0f)
		{
			ClearKelp();
		}
		float butterSpeed = theButterCountDown > 0f ? 0f : 1f;
		float baseSpeed = theOriginSpeed * EffectiveFreezeSpeed * coldSpeed * grapSpeed * butterSpeed * maLiangSpeed * garlicSpeed * this.GetExtraState().uniqueSpeed;
		theSpeed = HasBuff(EffectType.Immune) ? Mathf.Max(0.35f, baseSpeed) : baseSpeed;
		if (isChangingRow) AdvanceRowChange(deltaTime);
		UnitVisualEffectBridge.GetOrAdd(gameObject).SetPlaybackSpeed(theSpeed);
	}

	protected void SetMaskLayer()
	{
		GameObject obj = base.transform.GetChild(0).gameObject;
		obj.GetComponent<SpriteMask>().frontSortingOrder = baseLayer + 39;
		obj.GetComponent<SpriteMask>().frontSortingLayerID = SortingLayer.NameToID($"zombie{board?.VisualRow(theZombieRow) ?? theZombieRow}");
		obj.GetComponent<SpriteMask>().backSortingOrder = baseLayer;
		obj.GetComponent<SpriteMask>().backSortingLayerID = SortingLayer.NameToID($"zombie{board?.VisualRow(theZombieRow) ?? theZombieRow}");
	}
}
