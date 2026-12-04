using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public partial class Plant : MonoBehaviour
{
	public Board board;

	public int thePlantColumn;

	public int thePlantRow;

	public int thePlantType;

	public int thePlantMaxHealth = 300;

	public int thePlantHealth = 300;

	public float thePlantSpeed = 1f;

	public float attackSpeedAdder
	{
		get => this.GetExtraState().attackSpeedAdder;
		set => this.GetExtraState().attackSpeedAdder = value;
	}

	internal float? SpeedBeforeSnow { get; set; }
	internal bool HasInitializedStats { get; set; }

	protected float theConstSpeed;

	public float thePlantAttackInterval;

	public float thePlantAttackCountDown;

	public float thePlantProduceInterval;

	public float thePlantProduceCountDown;

	public float attributeCountdown;

	public float flashCountDown;

	public Vector3 startPos;

	public bool isPot;

	public bool isLily;

	public bool isPumpkin;

	public bool isFly;

	public bool isAshy;

	public bool isNut;

	protected Animator anim;

	private bool alwaysLightUp;

	public GameObject shadow;

	public Transform shoot;
	public Transform shoot2;

	public int baseLayer;

	private float brightness = 1f;

	private bool isFlashing;

	public int place;

	public bool isShort;

	public bool isFromWheat;

	public float wheatTime;

	public bool adjustPosByLily;

	protected bool isCrashed;

	internal HoverGardenPlant hoverGardenPlant;
	public Plant targetPlant;
	public float[] Timers { get; } = new float[8];
	internal UltimateJalaPuff jalaPuffProtector;
	internal float damageProtectionUntil;
	private float WorkSpeed => hoverGardenPlant != null ? hoverGardenPlant.WorkRate : 1f;
	private bool retirementStarted;
	private bool attributeEventPending;
	private int attributeCountdownRevision;
	private float previousAttributeCountdown;
	private int lastPlantTick = -1;
	private float tickDeltaTime;
	private bool receivingRedirectedDamage;

	public bool uncrashable;

	public bool starUp;

	public int shieldHealth;
	protected int KillCount { get; private set; }

	public int attackDamage => this.TryGetBaseAttackDamage(out var overrideDamage)
		? this.CalculateAttackDamage(overrideDamage)
		: (thePlantType >= 0 && thePlantType < PlantData.plantData.Length
			? this.CalculateAttackDamage(PlantDataManager.GetPlantData(thePlantType).attackDamage)
			: 20);

	protected List<Zombie> zombieList = new List<Zombie>();

	protected Zombie targetZombie;

	public int zombieLayer;

	protected virtual void Awake()
	{
		if (base.transform.Find("Shadow") != null)
		{
			shadow = base.transform.Find("Shadow").gameObject;
		}
		else
		{
			Debug.LogError("Failed to find shadow." + base.gameObject);
		}
		if (shoot == null) shoot = transform.Find("Shoot") ?? transform.Find("shoot");
		if (shoot2 == null) shoot2 = transform.Find("Shoot2") ?? transform.Find("shoot2");
		anim = GetComponent<Animator>();
		theConstSpeed = Random.Range(0.9f, 1.1f);
		zombieLayer = LayerMask.GetMask("Zombie");
	}

	protected virtual void Start()
	{
		if (board == null) return;
		RefreshUltimateAttackBuff();
		InitText();
	}

	public virtual bool OnEat(Zombie eater) => false;
	public virtual void KillZombie(Zombie zombie) => KillCount++;
	public virtual void AttributeEvent() { }
	protected virtual void OnUpdate() { }
	protected virtual void OnUpdate(float dt) => OnUpdate();
	protected virtual void OnFixedUpdate() { }
	public virtual void OnCreate(int theColumn, int theRow) { }
	public virtual void OnMove(int originalColumn, int originalRow, int newColumn, int newRow) { }
	public virtual bool OnCrash() => false;
	public virtual bool OnClicked(Mouse mouse) => false;
	public virtual void DieEvent(DieReason reason = DieReason.Default) { }
	public virtual void DieEventMustExecute(DieReason reason = DieReason.Default) { }
	protected virtual void OnAfterInitText() { }

	protected virtual void Update()
	{
		TickPlant(Time.deltaTime, this.IsPlantActive());
	}

	public virtual void Tick(float dt) => TickPlant(dt, true);

	internal void TickInactive(float dt) => TickPlant(dt, false);

	private void TickPlant(float dt, bool active)
	{
		if (Application.isPlaying && lastPlantTick == Time.frameCount) return;
		lastPlantTick = Time.frameCount;
		tickDeltaTime = dt;
		PlantUpdate();
		if (GameAPP.theGameStatus != 0 || thePlantHealth <= 0) return;

		var effects = this.GetEffects();
		if (effects.TryGetValue(EffectType.Fragile_plant, out var fragile))
			fragile.OnUpdate();
		if (effects.TryGetValue(EffectType.CherryFastShoot, out var fastShoot))
			fastShoot.OnUpdate();
		if (effects.TryGetValue(EffectType.Curse, out var curse))
			curse.OnUpdate();
		if (active && !retirementStarted && board != null && this.IsPlantActive() && WorkSpeed > 0f)
			OnUpdate(dt);
	}

	protected virtual void FixedUpdate()
	{
		MouseFixedUpdate();
		FlashUpdate();
		if (!retirementStarted && board != null && GameAPP.theGameStatus == 0 && this.IsPlantActive()
			&& anim != null && anim.speed > 0f && WorkSpeed > 0f)
		{
			if (Timers[(int)PlantTimer.BloodTimer] > 0f) TakeDamage(1);
			OnFixedUpdate();
		}
	}

	private void FlashUpdate()
	{
		if (flashCountDown > 0f)
		{
			if (flashCountDown > 0.2f)
			{
				SetBrightness(base.gameObject, -30f * flashCountDown + 10f);
			}
			else if (flashCountDown > 0f)
			{
				SetBrightness(base.gameObject, 15f * flashCountDown + 1f);
			}
			flashCountDown = Mathf.Max(0f, flashCountDown - 0.02f);
			if (flashCountDown == 0f)
			{
				SetBrightness(base.gameObject, 1f);
			}
		}
	}

	private void MouseFixedUpdate()
	{
		if (!alwaysLightUp && !isFlashing && brightness != 1f)
		{
			SetBrightness(base.gameObject, 1f);
		}
		if (Mouse.Instance.theItemOnMouse == null)
		{
			alwaysLightUp = false;
			return;
		}
		RaycastHit2D[] array = Physics2D.RaycastAll(Camera.main.ScreenToWorldPoint(Input.mousePosition), Vector2.zero);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit2D raycastHit2D = array[i];
			if (!raycastHit2D.collider.CompareTag("Plant") || !(raycastHit2D.collider.gameObject == base.gameObject))
			{
				continue;
			}
			if (Mouse.Instance.theItemOnMouse.name == "Shovel")
			{
				if (brightness != 2.5f)
				{
					SetBrightness(base.gameObject, 2.5f);
				}
				alwaysLightUp = true;
				return;
			}
			if (Mouse.Instance.theItemOnMouse.name == "Glove")
			{
				if (brightness != 2.5f)
				{
					SetBrightness(base.gameObject, 2.5f);
				}
				alwaysLightUp = true;
				return;
			}
		}
		if (Mouse.Instance.theItemOnMouse.CompareTag("Preview") && !board.isIZ && MixData.data[thePlantType, Mouse.Instance.thePlantTypeOnMouse] != 0)
		{
			if (brightness != 2.5f)
			{
				SetBrightness(base.gameObject, 2.5f);
			}
			alwaysLightUp = true;
		}
		else
		{
			alwaysLightUp = false;
		}
	}

	protected virtual void PlantUpdate()
	{
		if (retirementStarted) return;
		if (thePlantHealth <= 0)
		{
			ResolveZeroHealth();
			if (retirementStarted) return;
		}
		if (board != null && GameAPP.theGameStatus == 0) RefreshUltimateAttackBuff();
		float playbackSpeed = this is Shooter && GameAPP.theGameStatus == 0
			? thePlantSpeed * EvolutionModeDirector.OdysseyAttackMultiplier : thePlantSpeed;
		UnitVisualEffectBridge.GetOrAdd(gameObject).SetPlaybackSpeed(playbackSpeed);
		if (isFromWheat && board != null && board.theCurrentNumOfZombieUncontroled > 0)
		{
			WheatUpdate();
		}
		if (!retirementStarted && board != null && GameAPP.theGameStatus == 0 && this.IsPlantActive())
		{
			UpdateAttributeCountdown(tickDeltaTime * WorkSpeed * this.GetAttributeSpeed());
			for (int i = 0; i < Timers.Length; i++)
			{
				if (Timers[i] > 0f)
				{
					Timers[i] -= tickDeltaTime;
					if (Timers[i] < 0f) Timers[i] = 0f;
				}
			}
		}
	}

	public void RefreshUltimateAttackBuff()
	{
		switch ((PlantType)thePlantType)
		{
			case PlantType.UltimateGatling:
			case PlantType.UltimateGatlingBlover:
				SetUltimateAttackBonus(PlantDamageAdder.樱击长空, UltiBuff.樱击长空);
				break;
			case PlantType.UltimatePumpkin:
				if (this.GetExtraState().damageAdders.TryGetValue((int)PlantDamageAdder.三位一体, out float oldBonus)
					&& oldBonus != 0f)
					ModifyDamage(PlantDamageAdder.三位一体, 0f);
				goto case PlantType.UltimateFly;
			case PlantType.UltimateFly:
				SetUltimateAttackBonus(PlantDamageAdder.镭射激光, UltiBuff.镭射激光);
				break;
		}
	}

	private void SetUltimateAttackBonus(PlantDamageAdder index, UltiBuff buff)
	{
		float value = Lawnf.TravelUltimate(buff) ? 2f : 0f;
		this.GetExtraState().damageAdders.TryGetValue((int)index, out float previous);
		if (value != previous) ModifyDamage(index, value);
	}

	public void SetAttributeCountdown(float remaining, float maximum = -1f)
	{
		var state = this.GetExtraState();
		if (maximum >= 0f)
			state.eventAttributeCountdownMaximum = Mathf.Max(remaining, maximum);
		attributeCountdown = Mathf.Max(0f, remaining);
		previousAttributeCountdown = attributeCountdown;
		attributeEventPending = attributeCountdown == 0f;
		attributeCountdownRevision++;
	}

	public void UpdateAttributeCountdown(float elapsed)
	{
		if (attributeCountdown <= 0f && !attributeEventPending) return;
		var state = this.GetExtraState();
		float maximum = state.eventAttributeCountdownMaximum;
		if (maximum >= 0f && previousAttributeCountdown <= 0f && attributeCountdown > 0f)
			attributeCountdown = Mathf.Max(0.0001f, maximum);
		attributeCountdown = Mathf.Max(0f, attributeCountdown - elapsed);
		if (attributeCountdown == 0f)
		{
			attributeEventPending = false;
			int revision = attributeCountdownRevision;
			AttributeEvent();
			if (attributeCountdown > 0f && maximum >= 0f && attributeCountdownRevision == revision)
				attributeCountdown = Mathf.Max(0.0001f, maximum);
		}
		previousAttributeCountdown = attributeCountdown;
	}

	internal void ResolveZeroHealth()
	{
		if (retirementStarted || thePlantHealth > 0) return;

		UltimateJalapeno rescuer = jalaPuffProtector;
		if (rescuer != null && rescuer.GetAttributeCount() == 0)
		{
			jalaPuffProtector.DontSet();
			rescuer = null;
		}
		if (rescuer == null && board != null && board.plantArray != null)
		{
			foreach (var entry in board.plantArray)
			{
				if (entry == null || !entry.TryGetComponent<UltimateJalapeno>(out var pepper)
					|| pepper.thePlantType != (int)MixData.PlantType.UltimateJalapeno || pepper.GetAttributeCount() <= 0) continue;
				rescuer = pepper;
				break;
			}
		}
		if (rescuer != null)
		{
			rescuer.RecoverAll(this);
			return;
		}

		EventManager.TriggerEvent(GameEvent.PlantZeroHealth, this);
		var eve = EveManager.Instance;
		if (board != null && board.isEveStarted && eve != null && eve.newEve
			&& eve.newEveData?.recoverTimes is List<int> remaining
			&& thePlantRow >= 0 && thePlantRow < remaining.Count && remaining[thePlantRow] > 0)
		{
			remaining[thePlantRow]--;
			thePlantHealth = thePlantMaxHealth;
			SendMessage("ReplaceSprite", SendMessageOptions.DontRequireReceiver);
			UpdateText();
			Vector3 position = shadow != null ? shadow.transform.position : transform.position;
			ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, position + Vector3.up * 0.5f, 11);
			return;
		}

		Die();
	}

	protected bool CanIgnoreOrRedirectIncomingDamage(int damage)
	{
		if (damage <= 0) return false;
		if (Timers[(int)PlantTimer.IronCurtain] > 0f) return true;
		return damageProtectionUntil > Time.time || TryRedirectDamage(damage, thePlantColumn);
	}

	protected int ComputeBaseIncomingDamage(int damage)
	{
		if (damage <= 0) return 0;
		var tm = TravelMgr.Instance;
		if (Lawnf.TravelInvest(2000) && tm != null && tm.LuckyStrike > 0f && Random.Range(0f, 1f) < tm.LuckyStrike * 0.3f)
			return 1;
		if (Lawnf.TravelAdvanced((AdvBuff)4006) && Random.Range(0f, 1f) < 0.5f)
			return 1;
		float num = damage;
		if (Lawnf.TravelAdvanced((AdvBuff)1015) && isShort)
			num = Mathf.Max(1f, num * 0.5f);
		if (Timers[(int)PlantTimer.Defence_miniGarg] > 0f)
			num *= 0.1f;
		num *= this.GetExtraState().defence;
		if (thePlantMaxHealth * 0.3f > thePlantHealth && AdvantureData.GetResult(29, 1))
			num *= 0.5f;
		if (shieldHealth > 0)
			num *= 0.8f;
		if (Timers[(int)PlantTimer.MoreDamage] > 0f)
			num *= 3f;
		if (Lawnf.TravelDebuff(1012))
			num *= 1.5f;
		if (this.GetEffects().TryGetValue(EffectType.Fragile_plant, out var fragile) && fragile != null)
			num *= 1f + fragile.Value;
		if (tm != null && tm.damageReduction > 0f)
			num -= num * tm.damageReduction;
		return Mathf.Max(1, (int)Mathf.Max(1f, num));
	}

	protected void ApplyPostMitigationDamage(int damage)
	{
		if (damage > 0)
		{
			if (shieldHealth > 0)
			{
				int absorbed = Mathf.Min(shieldHealth, damage);
				shieldHealth -= absorbed;
				damage -= absorbed;
			}
			if (damage > 0 && AutoChess.SynergyManager.Instance != null
				&& AutoChess.ShopManager.Instance?.FindPlant((PlantType)thePlantType) is AutoChess.PlantData chessPlant)
			{
				(_, _, float arm) = AutoChess.SynergyManager.Instance.ApplySynergyBonuses(chessPlant, 0f, 0f, 0f);
				if (arm > 0f) damage = Mathf.Max(1, damage - Mathf.RoundToInt(arm));
			}
		}
		if (TravelRogueManager.IsLevel && damage > 0)
		{
			var trPlant = GetComponent<TravelRoguePlant>();
			if (trPlant != null) damage = trPlant.FilterDamage(damage);
			if (damage <= 0) return;
		}
		int lostHealth = Mathf.Min(Mathf.Max(0, thePlantHealth), damage);
		thePlantHealth -= damage;
		if (damage > 0)
			EventManager.TriggerEvent(GameEvent.OnPlantInjured, this);
		if (lostHealth <= 0 || board == null || board != Board.Instance) return;
		var adventure = AdvantureData.Instance;
		if (adventure?.CheckTalent(TalentType.正当防卫III) == true)
		{
			Zombie leftmost = null;
			foreach (var target in Lawnf.GetZombiesByRow(thePlantRow))
				if (leftmost == null || target.transform.position.x < leftmost.transform.position.x)
					leftmost = target;
			int retaliation = Mathf.Min((int)(thePlantMaxHealth * .02f), lostHealth);
			if (retaliation > 0 && leftmost != null)
			{
				var target = leftmost;
				void Retaliate()
				{
					if (target != null && target.board == Board.Instance && target.theStatus != 1)
						target.TakeDamage((int)DamageType.Shieldless, retaliation);
				}
				if (GameAPP.delayAction != null) GameAPP.delayAction.SetAction(Retaliate, 0f);
				else Retaliate();
			}
		}
		if (adventure?.CheckTalent(TalentType.铜墙铁壁III) == true)
		{
			int healing = Mathf.Min(10 + (int)(thePlantMaxHealth * .01f), lostHealth / 2);
			if (healing <= 0) return;
			void RestoreHealth()
			{
				if (this != null && board == Board.Instance && thePlantHealth > 0) Recover(healing);
			}
			if (GameAPP.delayAction != null) GameAPP.delayAction.SetAction(RestoreHealth, 0f);
			else RestoreHealth();
		}
	}

	public virtual void TakeDamage(int damage)
	{
		if (damage > 0 && CanIgnoreOrRedirectIncomingDamage(damage)) return;
		if (damage > 0) damage = ComputeBaseIncomingDamage(damage);
		ApplyPostMitigationDamage(damage);
	}

	protected bool TryRedirectDamage(int damage, int column)
	{
		if (damage <= 0 || receivingRedirectedDamage || Timers[(int)PlantTimer.InsteadLess] > 0f
			|| board == null || TravelRoguePlant.HasEnergyShield(this)
			|| board.gridSystem?.GetGrid(column, thePlantRow)?.jigsaws.Contains(JigsawType.Instead) == true)
			return false;

		if (Lawnf.TravelUltimate(UltiBuff.两肋插刀))
		{
			for (int x = column - 1; x <= column + 1; x++)
				foreach (var protector in Lawnf.Get1x1Plants(x, thePlantRow))
					if (CanRedirectTo(protector) && (PlantType)protector.thePlantType is
						PlantType.UltimateTallNut or PlantType.UltimatePotatoNut)
						return RedirectTo(protector, damage, ParticleType.Shield_obsidian);
		}

		foreach (var protector in Lawnf.Get3x3Plants(column, thePlantRow))
		{
			if (!CanRedirectTo(protector)) continue;
			if (TravelRoguePlant.HasEnergyShield(protector))
			{
				protector.RealTakeDamage(damage);
				return RedirectFeedback(protector, ParticleType.Shield_machineNut);
			}
			var grid = board.gridSystem?.GetGrid(protector.thePlantColumn, protector.thePlantRow);
			if (!protector.isLily && !TypeMgr.IsPickaxeStar(protector.thePlantType)
				&& grid?.jigsaws.Contains(JigsawType.Instead) == true)
				return RedirectTo(protector, damage, ParticleType.Shield_obsidian);

			switch ((PlantType)protector.thePlantType)
			{
				case PlantType.MachineNut:
					return RedirectTo(protector, damage, ParticleType.Shield_dark);
				case PlantType.SuperMachineNut:
					if (this is SuperMachineNut) continue;
					return RedirectTo(protector, damage, ParticleType.Shield_machineNut);
				case PlantType.Apple when protector.GetAttributeCount() > 0:
					return RedirectTo(protector, damage, ParticleType.Shield);
				case PlantType.CherryUmbrella when protector.GetAttributeCount() > 1:
					protector.AddAttributeCount(-2);
					protector.UpdateText();
					return RedirectFeedback(protector, ParticleType.Shield);
				case PlantType.NutBlover when protector.thePlantColumn == column && protector.thePlantRow == thePlantRow:
					return RedirectTo(protector, damage);
			}
		}

		foreach (var protector in board.boardEntity.plantHead)
		{
			if (!CanRedirectTo(protector)) continue;
			if (protector.thePlantType == (int)PlantType.ObsidianJalapeno)
				return RedirectTo(protector, damage, ParticleType.Shield_obsidian);
			if (protector.thePlantType == (int)PlantType.UltimateMachineNut)
				return RedirectTo(protector, damage, ParticleType.Shield_machineNut);
		}

		foreach (var protector in Lawnf.Get1x1Plants(column, thePlantRow))
			if (CanRedirectTo(protector) && protector.thePlantType == (int)PlantType.PuffPumpkin
				&& Lawnf.GetCrackStatus(protector.thePlantHealth, protector.thePlantMaxHealth) == CrackStatus.Good)
				return RedirectTo(protector, damage);
		return false;
	}

	private bool CanRedirectTo(Plant protector) => protector != null && protector != this
		&& protector.board == board && protector.isActiveAndEnabled && protector.thePlantHealth > 0;

	private bool RedirectTo(Plant protector, int damage, ParticleType effect = ParticleType.External)
	{
		protector.receivingRedirectedDamage = true;
		try
		{
			protector.TakeDamage(damage, (int)DamageType.CherryExplode);
		}
		finally
		{
			protector.receivingRedirectedDamage = false;
		}
		return RedirectFeedback(protector, effect);
	}

	private bool RedirectFeedback(Plant protector, ParticleType effect)
	{
		if (protector != null && !protector.alwaysLightUp) protector.flashCountDown = 0.2f;
		if (effect != ParticleType.External)
		{
			Vector2 position = shadow != null ? shadow.transform.position : transform.position;
			ParticleManager.Instance?.SetParticle(effect, position + Vector2.up * 0.5f, board.VisualRow(thePlantRow));
		}
		return true;
	}

	private void WheatUpdate()
	{
		wheatTime += Time.deltaTime;
		if (wheatTime > 31f)
		{
			Die(1);
			int num = Random.Range(0, 20);
			if (board.isEveStarted && num == 10)
			{
				GameObject obj = board.createPlant.SetPlant(thePlantColumn, thePlantRow, Random.Range(901, 905));
				if (obj == null || !obj.TryGetComponent<Plant>(out var replacement)) return;
				replacement.wheatTime = 20f;
				replacement.isFromWheat = true;
				Vector2 vector = shadow.transform.position;
				Object.Instantiate(position: new Vector2(vector.x, vector.y + 0.5f), original: GameAPP.particlePrefab[11], rotation: Quaternion.identity, parent: board.transform);
			}
			else
			{
				var obj = board.SetEvePlants(thePlantColumn, thePlantRow, fromWheat: true);
				if (obj != null && obj.TryGetComponent<Plant>(out var replacement))
					replacement.isFromWheat = true;
			}
		}
	}

	public void FlashOnce()
	{
		if (!alwaysLightUp)
		{
			flashCountDown = 0.3f;
		}
	}

	public virtual void Die(int reason = 0)
	{
		if (retirementStarted) return;
		retirementStarted = true;
		if (Mouse.Instance != null && Mouse.Instance.thePlantOnGlove == base.gameObject)
		{
			Object.Destroy(Mouse.Instance.theItemOnMouse);
			Mouse.Instance.theItemOnMouse = null;
			Mouse.Instance.thePlantTypeOnMouse = -1;
			Mouse.Instance.thePlantOnGlove = null;
		}
		if (board != null && board.isIZ && !board.isEveStarted && reason == 0)
		{
			GiveSunInIZ();
		}
		DispatchDeath((DieReason)reason);
		Object.Destroy(base.gameObject);
	}

	private void DispatchDeath(DieReason reason)
	{
		TryRemoveFromList();
		if (reason != DieReason.ByFreeze && reason != DieReason.Hid && reason != DieReason.Wheel)
			DieEvent(reason);
		DieEventMustExecute(reason);
		EventManager.TriggerEvent(GameEvent.OnPlantDeath, this);
		GameLevel.EventNodes.EventNodeManager.ExistingInstance?.OnPlantDeathComplete(this, reason);
	}

	protected bool TryRemoveFromList()
	{
		if (board == null || board.plantArray == null) return false;
		board.boardEntity?.plantHead?.Remove(this);
		board.boardEntity?.plantArray.Remove(this);
		if (retirementStarted) board.boardEntity?.ForgetDetachedPlant(this);
		else board.boardEntity?.TrackDetachedPlant(this);
		for (int i = 0; i < board.plantArray.Length; i++)
		{
			if (board.plantArray[i] == base.gameObject)
			{
				board.plantArray[i] = null;
				return true;
			}
		}
		return false;
	}

	public void RemoveFromList()
	{
		TryRemoveFromList();
	}

	public virtual void UpdateText()
	{
	}

	protected virtual GameObject SearchZombie()
	{
		if (board == null || board.zombieArray == null) return null;
		float entrance = IOSDisplayAdapter.UsesLetterbox
			? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f) : 9.2f;
		float origin = shadow != null ? shadow.transform.position.x : transform.position.x;
		foreach (GameObject item in board.zombieArray)
		{
			if (item == null || !item.TryGetComponent<Zombie>(out var target) || target.theZombieRow != thePlantRow)
				continue;
			float targetX = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
			if (targetX < entrance && targetX > origin && SearchUniqueZombie(target))
				return item;
		}
		return null;
	}

	protected virtual void PlantShootUpdate()
	{
		UpdateAttackCountDown(Time.deltaTime);
		if (thePlantAttackCountDown < 0f)
		{
			thePlantAttackCountDown = thePlantAttackInterval * Random.Range(0.95f, 1.05f);
			if (SearchZombie() != null || (board.isScaredyDream && thePlantType == 9))
			{
				if (this is Shooter shooter && UnitVisualEffectBridge.GetOrAdd(gameObject).TryPlaySpineAttack())
					shooter.AnimShoot();
				else
					anim?.SetTrigger("shoot");
				EventManager.TriggerEvent(GameEvent.OnPlantShoot, this);
			}
		}
	}

	protected void UpdateAttackCountDown(float dt)
	{
		thePlantAttackCountDown -= dt * WorkSpeed * (1f + attackSpeedAdder);
	}

	public virtual void ProducerUpdate()
	{
	}

	protected void SetBrightness(GameObject obj, float b)
	{
		brightness = b;
		UnitVisualEffectBridge.GetOrAdd(obj).SetBrightness(b);
	}

	public virtual void Recover(int health)
	{
		if (health > 0 && Timers[(int)PlantTimer.RecoverLess] > 0f) return;
		if (TravelRogueManager.IsLevel && TravelRogueEquipmentRuntime.Instance != null && health > 0)
			health = Mathf.Max(0, Mathf.RoundToInt(health * TravelRogueEquipmentRuntime.Instance.HealingMultiplier(this)));
		thePlantHealth += health;
		if (TravelRogueManager.IsLevel && health > 0)
			EventManager.TriggerEvent(GameEvent.OnPlantRecover, this);
		if (thePlantHealth > thePlantMaxHealth)
		{
			thePlantHealth = thePlantMaxHealth;
		}
		if (shadow != null && board != null && GameAPP.particlePrefab != null && GameAPP.particlePrefab[16] != null)
		{
			Vector3 position = shadow.transform.position;
			position = new Vector3(position.x, position.y + 0.7f, 1f);
			Object.Instantiate(GameAPP.particlePrefab[16], board.transform).transform.position = position;
		}
	}

	public virtual void Crashed()
	{
		if (Timers[(int)PlantTimer.IronCurtain] > 0f || TravelRoguePlant.HasCrushProtection(this)
			|| this.TryProtectByCaltropPumpkin(currentCrashAttacker))
		{
			return;
		}
		if (isCrashed || retirementStarted)
		{
			return;
		}
		isCrashed = true;
		if (TypeMgr.IsPotatoMine(thePlantType) && isAshy && thePlantType != 1015 && thePlantType != 1010)
		{
			return;
		}
		switch (thePlantType)
		{
		case 2:
			GetComponent<CherryBomb>().Bomb();
			break;
		case 1002:
			GetComponent<SunBomb>().Bomb();
			break;
		case 10:
			board.CreateFreeze(shadow.transform.position);
			Die();
			break;
		case 11:
			GetComponent<DoomShroom>().AnimExplode();
			Die();
			break;
		case 1040:
			GetComponent<IceDoom>().AnimExplode();
			Die();
			break;
		case 16:
			GetComponent<Jalapeno>().AnimExplode();
			break;
		case 906:
		case 1060:
		case 1074:
		case 1075:
		case 1487:
			if (currentCrashAttacker != null && (currentCrashAttacker.theZombieType == 44 || currentCrashAttacker.theZombieType == 46))
			{
				break;
			}
			TakeDamage(50);
			if (thePlantHealth <= 0)
			{
				Die();
			}
			return;
		case 13:
		case 15:
		case 17:
		case 1049:
		case 1050:
		case 1051:
		case 1054:
		case 1057:
		case 1066:
			return;
		case 1003:
		case 1010:
		case 1015:
		case 1052:
		case 1053:
			Die();
			break;
		}
		if (retirementStarted) return;
		bool water = board.GetBoxType(thePlantColumn, thePlantRow) == BoxType.Water;
		if (OnCrash() || water)
		{
			Die((int)(water ? DieReason.CrashInWater : DieReason.Crash));
			return;
		}
		if (board.isIZ && !board.isEveStarted)
		{
			GiveSunInIZ();
		}
		Object.Destroy(anim);
		Vector3 position = shadow.transform.position;
		Vector3 originalScale = transform.localScale;
		transform.localScale = new Vector3(originalScale.x, 0.3f * originalScale.y, originalScale.z);
		Vector3 position2 = shadow.transform.position;
		Vector3 vector = position - position2;
		base.transform.position += vector;
		shadow.SetActive(value: false);
		if (Mouse.Instance.thePlantOnGlove == base.gameObject)
		{
			Object.Destroy(Mouse.Instance.theItemOnMouse);
			Mouse.Instance.theItemOnMouse = null;
			Mouse.Instance.thePlantTypeOnMouse = -1;
			Mouse.Instance.thePlantOnGlove = null;
		}
		retirementStarted = true;
		DispatchDeath(DieReason.Crash);
		Collider2D[] components = GetComponents<Collider2D>();
		for (int i = 0; i < components.Length; i++)
		{
			Object.Destroy(components[i]);
		}
		Object.Destroy(base.gameObject, 3f);
		Object.Destroy(this);
	}

	private void GiveSunInIZ()
	{
		if (CreateCoin.Instance == null) return;
		int count = (PlantType)thePlantType switch
		{
			PlantType.SunFlower => 8,
			PlantType.TwinFlower => 12,
			_ => board.config?.izDropCount ?? 0
		};
		for (int i = 0; i < count; i++)
			CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0);
	}

	protected virtual bool SearchUniqueZombie(Zombie zombie)
	{
		if (zombie == null || zombie.IsAwaitingVisibleEntrance)
		{
			return false;
		}
		if (zombie.isMindControlled)
		{
			return false;
		}
		int theStatus = zombie.theStatus;
		if (theStatus == 1 || theStatus == 3 || theStatus == 9)
		{
			return false;
		}
		if (thePlantType == 1004)
		{
			return true;
		}
		if (zombie.theStatus == 7)
		{
			return false;
		}
		return true;
	}

	protected bool AttackUniqueZombie(Zombie zombie)
	{
		if (zombie == null || zombie.IsAwaitingVisibleEntrance)
		{
			return false;
		}
		if (zombie.isMindControlled)
		{
			return false;
		}
		int theStatus = zombie.theStatus;
		if (theStatus == 3 || theStatus == 9)
		{
			return false;
		}
		return true;
	}

	public void SetColor(GameObject obj, Color color)
	{
		UnitVisualEffectBridge.GetOrAdd(obj).SetTintColor(color);
	}

	public virtual void TryBeDisable(float timer = 0f, bool force = false)
	{
		if (GameAPP.theGameStatus != 0 && !force) return;
		attributeCountdown = Mathf.Max(attributeCountdown, Mathf.Max(0.5f, timer));
	}

	public virtual void StarUp()
	{
		starUp = true;
		this.SetPlantStatus(PlantStatus.Solar_super);
	}
}
