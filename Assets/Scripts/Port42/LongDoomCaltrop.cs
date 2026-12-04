using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public sealed class LongDoomCaltrop : Caltrop
{
	internal const int MaxStacks = 200;
	internal const int GrowthShield = 8000;
	private const float VehicleGraceDuration = 3f;
	internal const float InitialSizeMultiplier = 1.33f;
	private const int MaxHitDamage = 4000;
	private const string SavedBallsPrefix = "LongDoomSavedBalls:";

	private static readonly HashSet<BigWallNut> weakenedBalls = new HashSet<BigWallNut>();

	private readonly List<LongDoomNutTrap> traps = new List<LongDoomNutTrap>();
	private int appliedStacks = -1;
	private bool appliedTrait;
	private int shownStorage = -1;
	private LongDoomCaltropArt art;
	private readonly HashSet<BigWallNut> releasedBalls = new HashSet<BigWallNut>();
	private readonly HashSet<BigWallNut> restoringBalls = new HashSet<BigWallNut>();
	private Collider2D[] contactColliders;
	private bool[] contactEnabled;
	private BoxCollider2D clickArea;
	private float releaseTime = -1f;
	private bool releasedAtPeak;
	private int forwardedDamageDepth;
	private bool resolvingBallDeath;
	private bool wasCovered;
	private float vehicleGraceRemaining;
	private readonly Dictionary<object, int> hammerFrames = new Dictionary<object, int>();
	private string pendingBallSave;

	public int LimDamage => MaxHitDamage;

	internal bool HasCaughtBalls
	{
		get
		{
			for (int i = 0; i < traps.Count; i++)
			{
				LongDoomNutTrap trap = traps[i];
				if (trap != null && trap.Held)
					return true;
			}
			return false;
		}
	}

	internal bool BlocksDirectDamage => HasCaughtBalls && forwardedDamageDepth == 0;

	internal float SpikeCompression =>
		releaseTime < 0f ? 0f : Mathf.Sin(Mathf.Clamp01(releaseTime / 0.32f) * Mathf.PI);

	internal float ReleaseTime => releaseTime;

	internal int Stacks => Mathf.Clamp(this.GetAttributeCount(), 0, MaxStacks);

	internal int StorageCapacity => Stacks + 100;

	internal int UsedStorage
	{
		get
		{
			int used = 0;
			for (int i = 0; i < traps.Count; i++)
			{
				LongDoomNutTrap trap = traps[i];
				if (trap != null && trap.Held)
					used += trap.StorageCost;
			}
			return used;
		}
	}

	internal float CellWidth
	{
		get
		{
			if (Mouse.Instance != null)
				return Mathf.Abs(Mouse.Instance.GetBoxXFromColumn(1) - Mouse.Instance.GetBoxXFromColumn(0));
			return Mathf.Abs(Lawnf.GetBoxXFromColumn(1) - Lawnf.GetBoxXFromColumn(0));
		}
	}

	internal float GroundWidth => (Mathf.Clamp01(Stacks / 200f) * 1.67f + InitialSizeMultiplier) * CellWidth;

	internal static void MarkDoomSpikeWeakened(BigWallNut ball, bool weakened)
	{
		if (ball == null) return;
		if (weakened) weakenedBalls.Add(ball);
		else weakenedBalls.Remove(ball);
	}

	internal static bool IsDoomSpikeWeakened(BigWallNut ball)
	{
		if (ball == null) return false;
		if (ball is BigDoomNutBall doom) return doom.doomSpikeWeakened;
		return weakenedBalls.Contains(ball);
	}

	protected override Collider2D[] GetContactColliders()
	{
		Vector3 pos = shadow != null ? shadow.transform.position : transform.position;
		Vector2 center = new Vector2(pos.x, pos.y + Vector3.up.y * 0.665f);
		Vector2 size = new Vector2(GroundWidth, 2.66f);
		return Physics2D.OverlapBoxAll(center, size, 0f, zombieLayer);
	}

	internal static int StorageCost(BigWallNut ball)
	{
		int cost = 0;
		if (ball != null)
		{
			if (ball is BigDoomNutBall doomBall)
				cost = doomBall.TrappedGrowthStacks;
			else if (ball is BigSunNut)
				cost = EquivalentDoomStacks(ball);
		}
		return Math.Max(1, Math.Min(int.MaxValue, cost + 100));
	}

	private static int EquivalentDoomStacks(BigWallNut ball)
	{
		if (ball == null || GameAPP.plantPrefab == null) return 0;

		GameObject doomPrefabObj = GameAPP.plantPrefab[(int)PlantType.BigDoomNut];
		BigDoomNut doomPrefab = doomPrefabObj != null ? doomPrefabObj.GetComponent<BigDoomNut>() : null;
		BigDoomNutBall ballPrefab = doomPrefab != null ? doomPrefab.bowlingPrefab : null;
		BoxCollider2D refCol = ballPrefab != null ? ballPrefab.GetComponent<BoxCollider2D>() : null;
		BoxCollider2D curCol = ball.GetComponent<BoxCollider2D>();
		if (refCol == null || curCol == null) return 0;

		float refWidth = Mathf.Abs(ballPrefab.transform.localScale.x) * refCol.size.x;
		float safeRef = Mathf.Max(0.001f, refWidth);

		float boardScaleX = ball.board != null && Mathf.Abs(ball.board.transform.lossyScale.x) > 0.001f
			? ball.board.transform.lossyScale.x
			: 1f;
		float ratio = Mathf.Abs(ball.transform.lossyScale.x / boardScaleX) * curCol.size.x / safeRef;

		float raw = ratio <= 1.4f
			? (ratio - 1f) / 0.02f
			: (ratio - 1.4f) / 0.01f + 20f;

		if (raw >= int.MaxValue - 100f)
			return int.MaxValue - 100;

		return Math.Max(-100, (int)Math.Ceiling(raw - 0.0001f));
	}

	private void OnEnable()
	{
		EventManager.AddListener_obj(GameEvent.ZombieDeath, OnZombieDeath, false);
	}

	private void OnDisable()
	{
		EventManager.RemoveListener(GameEvent.ZombieDeath, OnZombieDeath);
		ReleaseBalls();
	}

	public override void OnCreate(int column, int row)
	{
		base.OnCreate(column, row);
		EnsureService();
	}

	protected override void Start()
	{
		base.Start();
		EnsureService();
		RefreshGrowth();

		art = GetComponent<LongDoomCaltropArt>() ?? gameObject.AddComponent<LongDoomCaltropArt>();
		art.Initialize(this);

		Collider2D[] cols = GetComponents<Collider2D>();
		contactColliders = cols;
		contactEnabled = new bool[cols.Length];
		for (int i = 0; i < cols.Length; i++)
			contactEnabled[i] = cols[i] != null && cols[i].enabled;

		GameObject clickObj = new GameObject("LongDoomReleaseClick");
		clickObj.layer = LayerMask.NameToLayer("UI");
		clickObj.transform.SetParent(transform, false);
		LongDoomReleaseClick clicker = clickObj.AddComponent<LongDoomReleaseClick>();
		clicker.owner = this;
		clickArea = clickObj.AddComponent<BoxCollider2D>();
		clickArea.isTrigger = true;

		RefreshProtection();

		if (!string.IsNullOrEmpty(pendingBallSave))
		{
			RestoreBalls(pendingBallSave);
			pendingBallSave = null;
		}
	}

	private void EnsureService()
	{
		if (board != null && board.GetComponent<LongDoomCaltropPits>() == null)
			board.gameObject.AddComponent<LongDoomCaltropPits>().Initialize(board);
	}

	protected override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		TickLongDoom(dt);
	}

	public override void Tick(float dt)
	{
		RefreshGrowth();
		base.Tick(dt);
		TickLongDoom(dt);
	}

	private void TickLongDoom(float dt)
	{
		RefreshGrowth();
		if (thePlantHealth <= 0 || !gameObject.activeInHierarchy || !this.IsPlantActive())
			return;

		vehicleGraceRemaining = Mathf.Max(0f, vehicleGraceRemaining - dt);
		traps.RemoveAll(t => t == null || !t.Held);
		ValidateStorage();

		releasedBalls.RemoveWhere(b =>
		{
			if (b == null || b.thePlantHealth <= 0) return true;
			Collider2D col = b.GetComponent<Collider2D>();
			float bw = col != null ? col.bounds.extents.x * 2f : 0.65f;
			return Mathf.Abs(b.transform.position.x - transform.position.x) > bw + GroundWidth * 0.5f;
		});

		if (releaseTime >= 0f)
		{
			releaseTime += dt;
			if (!releasedAtPeak && releaseTime >= 0.12f)
			{
				releasedAtPeak = true;
				ReleaseBalls();
			}
			if (releaseTime >= 0.32f)
				releaseTime = -1f;
		}

		RefreshProtection();

		if (releaseTime < 0f && UsedStorage < StorageCapacity)
		{
			Vector3 pos = transform.position;
			Vector2 center = new Vector2(pos.x, pos.y + Vector3.up.y * 0.5985f);
			Vector2 size = new Vector2(GroundWidth, 1.862f);
			int plantLayer = LayerMask.GetMask("Plant");
			Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, plantLayer);
			for (int i = 0; i < hits.Length; i++)
			{
				if (UsedStorage >= StorageCapacity) break;
				if (hits[i] != null && hits[i].TryGetComponent<BigWallNut>(out var roller))
					Catch(roller, false);
			}
		}

		int used = UsedStorage;
		if (shownStorage != used)
		{
			shownStorage = used;
			UpdateText();
		}
	}

	internal bool TryCatch(BigWallNut ball) => Catch(ball, false);

	private bool Catch(BigWallNut ball, bool restored)
	{
		if (releaseTime >= 0f || ball == null) return false;
		if (releasedBalls.Contains(ball)) return false;
		if (!restored && restoringBalls.Contains(ball)) return false;
		if (ball.board != board || ball.thePlantHealth <= 0 || !ball.gameObject.activeInHierarchy) return false;
		if (ball.thePlantRow != thePlantRow) return false;
		if ((PlantStatus)ball.GetPlantStatus() != PlantStatus.BigSunNut_round) return false;

		if (ball is BigDoomNutBall dBall && dBall.doomCaltropTrap != null)
			return false;
		if (ball.GetComponent<LongDoomNutTrap>() != null)
			return false;

		bool isKnownBall = ball.thePlantType == (int)PlantType.BigWallNut
			|| ball.thePlantType == (int)PlantType.BigSunNut
			|| ball is BigDoomNutBall;
		if (!isKnownBall) return false;

		if (ball is BigDoomNutBall doomRoller && doomRoller.TrappedGrowthStacks > Stacks)
			return false;

		int cost = StorageCost(ball);
		if (cost > StorageCapacity - UsedStorage)
			return false;

		float margin = restored ? 0f : CellWidth * 0.17f;
		float halfGround = GroundWidth * 0.5f;
		float bx = ball.transform.position.x;
		float cx = transform.position.x;
		if (bx < cx - halfGround - margin || bx > cx + halfGround + margin)
			return false;

		float targetX = Mathf.Min(bx + margin, cx + halfGround);
		Vector3 stopPos = new Vector3(targetX, ball.transform.position.y, ball.transform.position.z);

		Collider2D bCol = ball.GetComponent<Collider2D>();
		float footprint = bCol != null ? bCol.bounds.extents.x * 2f : 0.65f;
		for (int i = 0; i < traps.Count; i++)
		{
			LongDoomNutTrap existing = traps[i];
			if (existing == null || !existing.Held) continue;
			float minDist = (existing.Footprint + footprint) * 0.5f + 0.12f - 0.001f;
			if (Mathf.Abs(targetX - existing.Anchor.x) < minDist)
				return false;
		}

		LongDoomNutTrap trap = ball.gameObject.AddComponent<LongDoomNutTrap>();
		trap.Initialize(this, ball, stopPos, restored);
		traps.Add(trap);

		RefreshProtection();
		UpdateText();
		return true;
	}

	private void ValidateStorage()
	{
		int cap = StorageCapacity;
		List<LongDoomNutTrap> snapshot = new List<LongDoomNutTrap>(traps);
		List<LongDoomNutTrap> accepted = new List<LongDoomNutTrap>();

		for (int i = 0; i < snapshot.Count; i++)
		{
			LongDoomNutTrap trap = snapshot[i];
			if (trap == null || !trap.Held) continue;

			bool overlap = false;
			for (int j = 0; j < accepted.Count; j++)
			{
				LongDoomNutTrap other = accepted[j];
				float minDist = (other.Footprint + trap.Footprint) * 0.5f + 0.12f - 0.001f;
				if (Mathf.Abs(other.Anchor.x - trap.Anchor.x) < minDist)
				{
					overlap = true;
					break;
				}
			}

			int cost = trap.StorageCost;
			if (overlap || !trap.FitsGrowth(Stacks) || cost > cap)
			{
				trap.Release();
				continue;
			}

			cap -= cost;
			accepted.Add(trap);
		}
	}

	public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
	{
		ReleaseBalls();
		releasedBalls.Clear();
		base.OnMove(originalColumn, originalRow, newColumn, newRow);
	}

	internal void Forget(LongDoomNutTrap trap)
	{
		traps.Remove(trap);
		RefreshProtection();
		if (thePlantHealth > 0)
			UpdateText();
	}

	internal void RememberReleased(BigWallNut ball)
	{
		if (ball != null)
			releasedBalls.Add(ball);
	}

	private void RefreshProtection()
	{
		bool caught = HasCaughtBalls;
		if (caught)
		{
			wasCovered = true;
			vehicleGraceRemaining = 0f;
		}
		else if (wasCovered)
		{
			wasCovered = false;
			vehicleGraceRemaining = VehicleGraceDuration;
		}

		bool alive = thePlantHealth > 0 && gameObject.activeInHierarchy;
		if (contactColliders != null && contactEnabled != null)
		{
			for (int i = 0; i < contactColliders.Length; i++)
			{
				if (contactColliders[i] == null) continue;
				contactColliders[i].enabled = contactEnabled[i] && !caught && alive;
			}
		}

		if (clickArea != null)
		{
			clickArea.enabled = caught && alive;
			float lossyX = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
			float lossyY = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.y));
			float width = (Mathf.Clamp01(Stacks / 200f) * 1.67f + InitialSizeMultiplier) * CellWidth;
			clickArea.size = new Vector2(width / lossyX, 1.3f / lossyY);

			Vector3 worldCenter = transform.position + Vector3.up * 0.5f;
			Vector3 localCenter = transform.InverseTransformPoint(worldCenter);
			clickArea.offset = new Vector2(localCenter.x, localCenter.y);
		}
	}

	public override bool OnClicked(Mouse mouse)
	{
		if (thePlantHealth <= 0 || !gameObject.activeInHierarchy) return false;
		if (!HasCaughtBalls || releaseTime >= 0f) return false;

		releaseTime = 0f;
		releasedAtPeak = false;
		return true;
	}

	public override void TakeDamage(int damage)
	{
		TakeDamage(damage, 0);
	}

	public override void TakeDamage(int damage, int damageType)
	{
		if (HasCaughtBalls && forwardedDamageDepth == 0)
			return;

		damage = Math.Min(damage, MaxHitDamage);
		damage = ModifyDamageBeforeRedirect(damage);
		base.TakeDamage(damage, damageType);
	}

	internal void TakeDamage(int damage, object source, DamageType type = DamageType.Normal, PlantType reportType = (PlantType)(-1), bool fix = false)
	{
		if (!HasCaughtBalls)
		{
			TakeDamage(damage, (int)type);
			return;
		}

		if (source is Gargantuar)
			TakeHammerDamage(damage, source);
	}

	internal void TakeBallDamage(int damage, object source, DamageType type = DamageType.Normal, PlantType reportType = (PlantType)(-1), bool fix = false)
	{
		if (thePlantHealth <= 0 || resolvingBallDeath || damage <= 0)
			return;

		forwardedDamageDepth++;
		try
		{
			TakeDamage(damage, (int)type);
			if (thePlantHealth <= 0)
			{
				resolvingBallDeath = true;
				try
				{
					ResolveZeroHealth();
				}
				finally
				{
					resolvingBallDeath = false;
				}
			}
		}
		finally
		{
			forwardedDamageDepth--;
		}
	}

	public override void Crashed()
	{
		HandleCrashed(0, 0, currentCrashAttacker);
	}

	private void HandleCrashed(int level, int soundID, Zombie zombie)
	{
		RefreshProtection();
		if (!HasCaughtBalls)
		{
			if (vehicleGraceRemaining > 0f && zombie is Gargantuar)
				return;
			base.Crashed();
			return;
		}

		if (zombie is Gargantuar garg)
			TakeHammerDamage(Math.Max(1, garg.level) * 500, garg);
	}

	internal void TakeHammerDamage(int damage, object source)
	{
		if (source != null)
		{
			int frame = Time.frameCount;
			if (hammerFrames.TryGetValue(source, out int prev) && prev == frame)
				return;
			hammerFrames[source] = frame;
		}

		TakeBallDamage(damage, source, DamageType.Crash, (PlantType)(-1), false);
	}

	internal void PrepareWheel(SavePlantData snapshot)
	{
		ReleaseBalls();
		if (snapshot != null)
		{
			snapshot.attachedFlyJson = null;
			snapshot.uncrashable = true;
		}
	}

	protected override void ReadyToAttack()
	{
		if (!HasCaughtBalls && releaseTime < 0f)
			base.ReadyToAttack();
	}

	protected override void AnimAttack()
	{
		if (HasCaughtBalls || releaseTime >= 0f)
			return;
		if (art != null)
			art.Stab();
		base.AnimAttack();
	}

	private void ReleaseBalls()
	{
		List<LongDoomNutTrap> snapshot = new List<LongDoomNutTrap>(traps);
		for (int i = 0; i < snapshot.Count; i++)
		{
			if (snapshot[i] != null)
				snapshot[i].Release();
		}
		traps.Clear();
	}

	public override void DieEvent(DieReason reason = DieReason.Default)
	{
		ReleaseBalls();
		base.DieEvent(reason);
	}

	internal void Grow()
	{
		if (thePlantHealth <= 0 || !gameObject.activeInHierarchy || board == null)
			return;

		int next = Math.Min(MaxStacks, Stacks + 1);
		this.SetAttributeCount(next);
		GetShield(GrowthShield);
		RefreshGrowth();
		UpdateText();
	}

	public void GetShield(float value)
	{
		if (TravelRogueManager.IsLevel)
		{
			float mult = TravelRogueManager.Instance != null ? TravelRogueManager.Instance.InvestmentShieldMultiplier() : 1f;
			value *= mult;
		}
		if (Lawnf.TravelDebuff(TravelDebuff.荆枝易折))
			value *= 0.5f;

		int current = Math.Max(0, shieldHealth);
		double added = Math.Max(0.0, (double)value);
		shieldHealth = (int)Math.Min(int.MaxValue, current + added);
		UpdateText();
	}

	private void RefreshGrowth()
	{
		bool trait = BigDoomNut.HasChargedStrike;
		int stacks = Stacks;
		if (appliedStacks == stacks && appliedTrait == trait)
			return;

		appliedStacks = stacks;
		appliedTrait = trait;

		this.ModifyDamage(PlantDamageAdder.LongDoomCaltropGrowth, stacks * 0.15f, false);
		this.ModifyDamage(PlantDamageAdder.LongDoomCaltropTrait, trait ? 1f : 0f, false);
	}

	protected int ModifyDamageBeforeRedirect(int damage)
	{
		return BigDoomNut.ApplyChargedStrikeReduction(damage);
	}

	protected override void OnAfterInitText()
	{
		HealthSlider slider = GetComponentInChildren<HealthSlider>(true);
		if (slider != null)
			slider.RegisterText(Color.white, () => $"{UsedStorage}/{Stacks + 100}");
	}

	protected override void HitContactTarget(Zombie zombie)
	{
		if (thePlantHealth > 0 && !HasCaughtBalls && releaseTime < 0f && zombie != null)
		{
			zombie.SetDoom();
			base.HitContactTarget(zombie);
		}
	}

	protected override void KillCar()
	{
		RefreshProtection();
		if (thePlantHealth <= 0 || HasCaughtBalls || releaseTime >= 0f || vehicleGraceRemaining > 0f)
			return;

		int dmg = (int)Math.Min(int.MaxValue, (long)attackDamage * 60L);
		base.KillCar();
		if (thePlantHealth <= 0 && board != null && board.boardEntity != null)
		{
			new BoardAction(board).SetDoom(thePlantColumn, thePlantRow, true, damage: dmg, fromType: thePlantType);
		}
	}

	private void OnZombieDeath(object value)
	{
		if (thePlantHealth <= 0 || !gameObject.activeInHierarchy || !this.IsPlantActive())
			return;
		if (!Lawnf.TravelAdvanced(AdvBuff.越滚越大))
			return;
		if (value is not Zombie z || z.board != board || z.theZombieRow != thePlantRow || z.isMindControlled)
			return;
		if (!z.isDoom)
			return;

		if (UnityEngine.Random.value < 0.05f)
			Grow();
	}

	public void BeforeSerialized(SavePlantData data)
	{
		if (data == null) return;
		data.travelRogueShieldHealth = shieldHealth;
		data.theAttributeCount = Stacks;

		List<LongDoomSavedBall> list = new List<LongDoomSavedBall>();
		for (int i = 0; i < traps.Count; i++)
		{
			LongDoomNutTrap trap = traps[i];
			if (trap != null && trap.Held)
			{
				LongDoomSavedBall saved = trap.Save();
				if (saved != null) list.Add(saved);
			}
		}

		string json = JsonUtility.ToJson(new LongDoomSavedBalls { balls = list });
		if (data.objects == null)
			data.objects = new List<object>();
		data.objects.RemoveAll(o => o is string s && s.StartsWith(SavedBallsPrefix, StringComparison.Ordinal));
		if (list.Count > 0)
			data.objects.Add(SavedBallsPrefix + json);
	}

	public void AfterDeserialized(SavePlantData data)
	{
		if (data == null) return;
		this.SetAttributeCount(Mathf.Clamp(data.theAttributeCount, 0, MaxStacks));
		shieldHealth = Mathf.Max(0, data.travelRogueShieldHealth);
		RefreshGrowth();

		string foundJson = null;
		if (data.objects != null)
		{
			for (int i = 0; i < data.objects.Count; i++)
			{
				if (data.objects[i] is string s && s.StartsWith(SavedBallsPrefix, StringComparison.Ordinal))
				{
					foundJson = s.Substring(SavedBallsPrefix.Length);
					break;
				}
			}
		}

		pendingBallSave = foundJson;
		UpdateText();
	}

	private void RestoreBalls(string json)
	{
		LongDoomSavedBalls wrapper = JsonUtility.FromJson<LongDoomSavedBalls>(json);
		if (wrapper == null || wrapper.balls == null)
			return;

		float totalWidth = 0f;
		for (int i = 0; i < wrapper.balls.Count; i++)
			totalWidth += SavedBallWidth(wrapper.balls[i]) + 0.12f;

		float cursor = -totalWidth * 0.5f;
		for (int i = 0; i < wrapper.balls.Count; i++)
		{
			LongDoomSavedBall entry = wrapper.balls[i];
			if (entry == null) continue;

			float bw = SavedBallWidth(entry);
			cursor += bw * 0.5f + 0.06f;
			if (!entry.hasAnchor)
			{
				entry.anchorOffset = new Vector3(cursor, 0f, 0f);
				entry.hasAnchor = true;
			}
			cursor += bw * 0.5f + 0.06f;

			GameObject createdGo = null;
			if (entry.type == PlantType.BigDoomNut)
			{
				GameObject doomPrefabObj = GameAPP.plantPrefab != null ? GameAPP.plantPrefab[(int)PlantType.BigDoomNut] : null;
				BigDoomNut doomPrefab = doomPrefabObj != null ? doomPrefabObj.GetComponent<BigDoomNut>() : null;
				BigDoomNutBall ballPrefab = doomPrefab != null ? doomPrefab.bowlingPrefab : null;
				if (ballPrefab != null)
				{
					BigDoomNutBall spawnedBall = Instantiate(ballPrefab, transform.position, Quaternion.identity, board.transform);
					createdGo = spawnedBall.gameObject;
					if (CreatePlant.Instance != null)
					{
						createdGo = CreatePlant.Instance.SetPlant(
							thePlantColumn,
							thePlantRow,
							(int)entry.type,
							glovePlant: createdGo,
							isFreeSet: true);
					}
				}
			}
			else if (CreatePlant.Instance != null)
			{
				createdGo = CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, (int)entry.type, isFreeSet: true);
			}

			BigWallNut nut = createdGo != null ? createdGo.GetComponent<BigWallNut>() : null;
			if (nut == null) continue;

			nut.ulti = entry.ulti;
			nut.jala = entry.jala;
			nut.dmg = entry.damage;
			nut.thePlantHealth = entry.health;
			nut.thePlantMaxHealth = entry.maxHealth;
			nut.SetAttributeCount(entry.attributeCount);
			MarkDoomSpikeWeakened(nut, true);
			nut.transform.localScale = entry.scale;

			if (nut is BigDoomNutBall doomBall)
			{
				doomBall.doomSpikeWeakened = true;
				doomBall.RestoreGrowthForTrap(entry.doomStacks);
				doomBall.InitText();
				board?.boardEntity?.TrackDetachedPlant(doomBall);
			}

			restoringBalls.Add(nut);
			nut.AdjustPosition(transform.position + entry.anchorOffset);
			StartCoroutine(CatchRestored(nut, entry.anchorOffset));
		}
	}

	private static float SavedBallWidth(LongDoomSavedBall entry)
	{
		if (entry == null || GameAPP.plantPrefab == null) return 0.65f;
		if (entry.type == PlantType.BigDoomNut)
		{
			GameObject doomObj = GameAPP.plantPrefab[(int)PlantType.BigDoomNut];
			BigDoomNut doom = doomObj != null ? doomObj.GetComponent<BigDoomNut>() : null;
			BigDoomNutBall ballPrefab = doom != null ? doom.bowlingPrefab : null;
			BoxCollider2D col = ballPrefab != null ? ballPrefab.GetComponent<BoxCollider2D>() : null;
			if (col != null)
				return Mathf.Max(0.65f, Mathf.Abs(entry.scale.x) * col.size.x);
		}
		else
		{
			GameObject obj = GameAPP.plantPrefab[(int)entry.type];
			BoxCollider2D col = obj != null ? obj.GetComponent<BoxCollider2D>() : null;
			if (col != null)
				return Mathf.Max(0.65f, Mathf.Abs(entry.scale.x) * col.size.x);
		}
		return 0.65f;
	}

	private IEnumerator CatchRestored(BigWallNut ball, Vector3 offset)
	{
		yield return null;
		restoringBalls.Remove(ball);
		if (this != null && thePlantHealth > 0 && ball != null && ball.thePlantHealth > 0)
		{
			ball.AdjustPosition(transform.position + offset);
			Catch(ball, true);
		}
	}

	internal static bool TrySwitch(CreatePlant creator, Board board, int column, int row, PlantType seed, TravelRoguePlantData materialData, out Plant result)
	{
		result = null;
		if (seed != PlantType.Caltrop && seed != PlantType.WallNut)
			return false;
		if (board == null)
			return false;

		Plant target = null;
		foreach (Plant p in Lawnf.Get1x1Plants(column, row))
		{
			if (p == null || p.thePlantHealth <= 0 || !p.gameObject.activeInHierarchy) continue;
			if (seed == PlantType.Caltrop && p is BigDoomNut)
			{
				target = p;
				break;
			}
			if (seed == PlantType.WallNut && p is LongDoomCaltrop)
			{
				target = p;
				break;
			}
		}

		BigDoomNutBall foundRoller = null;
		if (target == null && seed == PlantType.Caltrop)
		{
			BigWallNut[] nuts = UnityEngine.Object.FindObjectsOfType<BigWallNut>();
			for (int i = 0; i < nuts.Length; i++)
			{
				BigWallNut candidate = nuts[i];
				if (candidate == null || candidate.board != board || candidate.thePlantHealth <= 0 || !candidate.gameObject.activeInHierarchy)
					continue;
				if (candidate is BigDoomNutBall roller && !IsDoomSpikeWeakened(roller) && roller.thePlantRow == row &&
					Lawnf.GetColumnFromX(roller.transform.position.x) == column)
				{
					foundRoller = roller;
					target = roller;
					break;
				}
			}
		}

		if (target == null)
			return false;

		PlantType nextType = seed == PlantType.Caltrop ? PlantType.LongDoomCaltrop : PlantType.BigDoomNut;
		if (seed == PlantType.Caltrop && creator.LimTravel((int)nextType))
			return true;

		if (seed == PlantType.Caltrop && board.GetBoxType(column, row) == BoxType.Water)
			return false;

		TravelRoguePlantData fusedData = null;
		if (TravelRogueManager.IsLevel)
		{
			TravelRoguePlantData matCopy = (materialData ?? new TravelRoguePlantData()).Copy();
			matCopy.RecordType(seed);
			TravelRoguePlant trTarget = target.GetComponent<TravelRoguePlant>();
			TravelRoguePlantData targetData = trTarget != null && trTarget.data != null ? trTarget.data : new TravelRoguePlantData();
			fusedData = TravelRogueRunData.Fuse(new[] { targetData, matCopy }, out _, out _);
		}

		int targetStacks = target.GetAttributeCount();
		int targetType = target.thePlantType;
		float customX = target.transform.position.x;
		Vector3 dropPos = target.transform.position;
		target.Die((int)DieReason.ByMix);

		if (foundRoller != null)
		{
			Lawnf.SetDroppedCard(dropPos, nextType, 0);
			result = foundRoller;
			return true;
		}

		GameObject createdGo = creator.SetPlant(column, row, (int)nextType, isFreeSet: true, customX: customX, allowSpecialSeed: true);
		Plant created = createdGo != null ? createdGo.GetComponent<Plant>() : null;
		if (created != null)
		{
			if (fusedData != null)
				TravelRoguePlant.Apply(created, fusedData);
			created.firstFusionParent = targetType;
			created.secondFusionParent = (int)seed;
			created.SetAttributeCount(targetStacks);
			if (created is LongDoomCaltrop ldc)
				ldc.pendingBallSave = null;
			result = created;
			EventManager.TriggerEvent(GameEvent.OnPlantPlace, created);
		}

		return true;
	}
}
