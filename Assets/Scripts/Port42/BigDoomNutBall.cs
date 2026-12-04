using System;
using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class BigDoomNutBall : BigWallNut
{
	private const int maxGrowthStacks = 200;
	private const int earlyGrowthStackLimit = 20;
	private const float baseRollSpeed = 2f / 3f;
	private const float rollSlowdownPerStack = 0.001f;
	private const int growthDamagePercent = 15;
	private const double growthInterval = 0.01;
	private const int crushContactDamage = 500;
	private const double crushContactInterval = 0.5;
	private const int maxHitDamage = 4000;

	[SerializeField]
	private BigDoomNutDamageArt damageArt;

	private readonly HashSet<Zombie> growthTargets = new HashSet<Zombie>();
	private readonly Dictionary<Zombie, double> nextCrushContactHits = new Dictionary<Zombie, double>();
	private readonly Dictionary<Zombie, float> lastRollTicks = new Dictionary<Zombie, float>();

	public Vector3 launchScale;
	public int growthStacks;
	private double nextGrowthTime;
	private long recoilPercentRemainder;
	private long recoilHalfRemainder;
	public bool resolvingDeath;
	public bool restoredTrapGrowth;
	private bool isDead;

	internal LongDoomNutTrap doomCaltropTrap;

	protected bool IsDoomCaltropTrapped => doomCaltropTrap != null && doomCaltropTrap.Held;

	protected bool CanRollHit => !isDead && thePlantHealth > 0 && !IsDoomCaltropTrapped;

	internal bool doomSpikeWeakened;

	internal int TrappedGrowthStacks => growthStacks;

	internal int GetRollDamageInternal() => GetRollDamage();

	internal void TriggerRound() => Round();

	internal void ApplyTrappedRollHit(Zombie zombie) => OnRollHit(zombie);

	protected override void Start()
	{
		if (launchScale == Vector3.zero)
			Round();
	}

	internal void RestoreGrowthForTrap(int stacks)
	{
		restoredTrapGrowth = true;
		growthStacks = stacks < 0 ? 0 : Math.Min(stacks, maxGrowthStacks);
	}

	public void TakeCrushContactDamage(Zombie source)
	{
		if (isDead || thePlantHealth <= 0 || source == null) return;
		if (!source.Alive || source.isMindControlled) return;

		double now = Time.fixedTimeAsDouble;
		if (nextCrushContactHits.TryGetValue(source, out double allowedAt) && allowedAt > now + 1e-6)
			return;

		nextCrushContactHits[source] = now + crushContactInterval;
		FlashOnce();
		GameAPP.PlaySound(UnityEngine.Random.Range(72, 74), 0.5f, 1f);
		TakeDamage(crushContactDamage, (int)DamageType.Crash);
	}

	public void Initialize(BigDoomNut owner, bool departing)
	{
		if (owner == null) return;

		board = owner.board;
		thePlantColumn = owner.thePlantColumn;
		thePlantRow = owner.thePlantRow;
		thePlantType = owner.thePlantType;
		firstFusionParent = owner.firstFusionParent;
		secondFusionParent = owner.secondFusionParent;
		dmg = owner.attackDamage;

		if (departing)
		{
			thePlantHealth = owner.thePlantHealth;
			thePlantMaxHealth = owner.thePlantMaxHealth;
		}
		else
		{
			int baseHp = (int)PlantDataManager.GetPlantData(thePlantType).plantHealth;
			thePlantHealth = baseHp > 0 ? baseHp : owner.thePlantMaxHealth;
			thePlantMaxHealth = thePlantHealth;
		}

		TypeMgr.GetPlantTag(this);

		Vector3 pos = owner.shadow != null ? owner.shadow.transform.position : owner.transform.position;
		AdjustPosition(pos);
		startPos = transform.position;

		if (board != null)
		{
			int targetOrder = owner.baseLayer + 30;
			int delta = targetOrder - baseLayer;
			baseLayer = targetOrder;
			UnitVisualEffectBridge.GetOrAdd(gameObject)
				.SetSortingLayerAndOrder($"plant{board.VisualRow(thePlantRow)}", delta);
			board.boardEntity?.TrackDetachedPlant(this);
		}

		InitText();
		ReplaceSprite();
		Round();
	}

	public override void TryBeDisable(float timer = 0f, bool force = false) { }

	protected void Round()
	{
		Vector3 scale = transform.localScale;
		if (restoredTrapGrowth)
		{
			int early = Math.Min(growthStacks, earlyGrowthStackLimit);
			int late = growthStacks - early;
			float factor = 1f + early * 0.02f + late * 0.01f;
			launchScale = factor > 0f ? scale / factor : scale;
			restoredTrapGrowth = false;
		}
		else
		{
			launchScale = scale;
		}

		GameAPP.PlaySound(53, 0.5f, 1f);
		if (anim != null)
		{
			anim.Play("Round");
			anim.SetFloat("Speed", (1f - growthStacks * rollSlowdownPerStack) * baseRollSpeed);
		}
		ReplaceSprite();
	}

	protected int GetRollDamage()
	{
		int buffMult = BigDoomNut.HasChargedStrike ? 2 : 1;
		long value = (long)dmg * (100L + (long)growthStacks * growthDamagePercent) * buffMult / 100L;
		return (int)Math.Min(value, int.MaxValue);
	}

	protected int ModifyDamageBeforeRedirect(int damage)
	{
		return BigDoomNut.ApplyChargedStrikeReduction(damage);
	}

	protected override bool Instead(int damage)
	{
		return TryRedirectDamage(damage, Lawnf.GetColumnFromX(transform.position.x));
	}

	public override void TakeDamage(int damage, int damageType = 0)
	{
		if (IsDoomCaltropTrapped && doomCaltropTrap != null &&
			doomCaltropTrap.RedirectDamage(damage, null, (DamageType)damageType, (PlantType)thePlantType, false))
		{
			return;
		}

		if (isDead || resolvingDeath || BigDoomNut.IgnoresExplosion((DamageType)damageType))
			return;

		if (damage > maxHitDamage) damage = maxHitDamage;
		damage = ModifyDamageBeforeRedirect(damage);
		if (damage > 0 && Instead(damage)) return;

		ApplyDirectHealthDamage(damage);
		ReplaceSprite();
		ResolveRollingDeath();
	}

	public override void TakeDamage(int damage)
	{
		TakeDamage(damage, (int)DamageType.Normal);
	}

	public override void Crashed()
	{
		if (IsDoomCaltropTrapped && doomCaltropTrap != null)
		{
			if (!TravelRoguePlant.HasCrushProtection(this))
				doomCaltropTrap.Crashed(0, 0, currentCrashAttacker);
			return;
		}
		base.Crashed();
	}

	private void ApplyDirectHealthDamage(int damage)
	{
		if (damage > 0)
		{
			var tm = TravelMgr.Instance;
			if (tm != null)
			{
				if (Lawnf.TravelInvest(2000) && tm.LuckyStrike > 0f && UnityEngine.Random.value < tm.LuckyStrike * 0.3f)
					damage = 1;
				else if (tm.damageReduction > 0f)
					damage = Mathf.Max(1, Mathf.RoundToInt(damage * Mathf.Max(0.01f, 1f - tm.damageReduction)));
			}

			if (shieldHealth > 0)
			{
				int absorbed = Mathf.Min(shieldHealth, damage);
				shieldHealth -= absorbed;
				damage -= absorbed;
			}
		}

		thePlantHealth -= damage;
		if (damage > 0)
			EventManager.TriggerEvent(GameEvent.OnPlantInjured, this);
	}

	protected virtual void ReplaceSprite()
	{
		damageArt.UpdateSprite(thePlantHealth, thePlantMaxHealth);
	}

	protected override void FixedUpdate()
	{
		if (IsDoomCaltropTrapped) return;
		base.FixedUpdate();
	}

	protected override void Update()
	{
		if (GameAPP.theGameStatus == 0)
			Tick(Time.deltaTime);
	}

	public override void Tick(float dt)
	{
		if (isDead) return;
		ResolveRollingDeath();
		if (isDead) return;
		UpdateAttributeCountdown(dt);
	}

	private void ResolveRollingDeath()
	{
		if (isDead || resolvingDeath || thePlantHealth > 0) return;

		resolvingDeath = true;
		try
		{
			ResolveZeroHealth();
		}
		finally
		{
			resolvingDeath = false;
		}
	}

	public override void DieEvent(DieReason reason = DieReason.Default)
	{
		isDead = true;
		if (board == null) return;

		int lastCol = Mathf.Max(0, board.columnNum - 1);
		float maxX = board.SceneLayout?.WorldX(lastCol) ?? Lawnf.GetBoxXFromColumn(lastCol);
		if (transform.position.x <= maxX + 1f)
			BigDoomNut.ExplodeOnDeath(this, reason);
	}

	private void OnTriggerEnter2D(Collider2D hit)
	{
		if (!CanRollHit || !TryCanRollOver(hit, out var target) || lastRollTicks.ContainsKey(target))
			return;

		lastRollTicks[target] = float.NegativeInfinity;
		GameAPP.PlaySound(UnityEngine.Random.Range(54, 56));
		ScreenShake.TriggerShake(0.02f);
	}

	private void OnTriggerStay2D(Collider2D hit)
	{
		if (GameAPP.theGameStatus != 0 || !CanRollHit || !TryCanRollOver(hit, out var target))
			return;

		if (lastRollTicks.TryGetValue(target, out float tick) && tick == Time.fixedTime)
			return;

		lastRollTicks[target] = Time.fixedTime;
		OnRollHit(target);
		DamageRollTarget(target, GetRollDamage());
	}

	private bool TryCanRollOver(Collider2D hit, out Zombie target)
	{
		if (!BulletHitFilter.TryResolveZombie(hit, out target) || target.theZombieRow != thePlantRow ||
			target.isMindControlled || target.beforeDying || target.IsAwaitingVisibleEntrance ||
			this.GetPlantStatus() != PlantStatus.BigSunNut_round)
			return false;

		if (target.theStatus is 1 or 10 or 12 or 20 or 21 or 22 or 23 or 24 or 44) return false;
		if (target.theZombieType is 44 or 46 or 231 or 260 or 261 or 339) return false;
		return target is not UltimateSnowZombie snow || !snow.boss;
	}

	protected void DamageRollTarget(Zombie zombie, int damage)
	{
		if (zombie == null) return;

		bool isLeader = TypeMgr.IsLeaderZombie(zombie.theZombieType);
		long dealt = zombie.TakeBigDoomNutRollDamage(damage, this);
		if (dealt <= 0L || !CanRollHit) return;

		long recoil;
		if (!isLeader)
		{
			long sum = recoilPercentRemainder + dealt;
			recoilPercentRemainder = sum % 20L;
			recoil = sum / 20L;
		}
		else
		{
			recoil = dealt;
		}

		recoil = Math.Min(recoil, GetRollDamage());
		if (BigDoomNut.HasChargedStrike)
		{
			long halfSum = recoilHalfRemainder + recoil;
			recoil = halfSum / 2L;
			recoilHalfRemainder = halfSum % 2L;
		}

		if (recoil == 0L) return;

		int recoilInt = (int)Math.Min(recoil, int.MaxValue);
		if (Instead(recoilInt)) return;

		this.RealTakeDamage((int)Math.Min(recoil, Math.Max(0, thePlantHealth)));
		ReplaceSprite();
		ResolveRollingDeath();
	}

	protected void OnRollHit(Zombie zombie)
	{
		if (isDead || growthStacks >= maxGrowthStacks || zombie == null) return;
		if (!zombie.Alive) return;
		if (!zombie.isDoom) return;

		double now = Time.fixedTimeAsDouble;
		double minAllowed = Math.Max(nextGrowthTime, now - Math.Max(0.0, Time.fixedDeltaTime - growthInterval));
		if (minAllowed > now + 1e-6) return;

		if (!growthTargets.Add(zombie)) return;

		growthStacks++;
		nextGrowthTime = minAllowed + growthInterval;

		int early = Math.Min(growthStacks, earlyGrowthStackLimit);
		int late = growthStacks - early;
		float scaleFactor = 1f + early * 0.02f + late * 0.01f;

		Vector3 groundPos = shadow != null ? shadow.transform.position : transform.position;
		transform.localScale = launchScale * scaleFactor;
		AdjustPosition(groundPos);

		if (anim != null)
			anim.SetFloat("Speed", (1f - growthStacks * rollSlowdownPerStack) * baseRollSpeed);
	}
}
