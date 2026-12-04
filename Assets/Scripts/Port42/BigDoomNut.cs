using System;
using UnityEngine;
using PlantType = MixData.PlantType;

public class BigDoomNut : WallNut
{
	private const int summonEnergy = 50;
	private const float residentScale = 0.875f;
	private const float departureDuration = 0.45f;
	private const float summonDuration = 0.32f;
	private const float summonMoment = 0.12f;
	private const int maxHitDamage = 4000;

	public BigDoomNutBall bowlingPrefab;

	[SerializeField]
	private BigDoomNutDamageArt damageArt;

	public Vector3 restScale;
	public Vector3 departureStartScale;
	public float energyTime;
	public float departureTime = -1f;
	public float summonTime = -1f;

	private bool diedOrExploded;

	internal static bool HasChargedStrike => Lawnf.TravelAdvanced(AdvBuff.蓄势一击);

	internal static int ApplyChargedStrikeReduction(int damage)
	{
		if (damage > 0 && HasChargedStrike)
			return Math.Max(1, damage >> 1);
		return damage;
	}

	internal static bool IgnoresExplosion(DamageType damageType)
	{
		return damageType == DamageType.CherryExplode
			|| damageType == DamageType.JackboxExplode
			|| damageType == DamageType.DoomExplode;
	}

	private void OnEnable()
	{
		EventManager.AddListener_obj(GameEvent.ZombieDeath, OnZombieDeath, false);
	}

	private void OnDisable()
	{
		EventManager.RemoveListener(GameEvent.ZombieDeath, OnZombieDeath);
	}

	protected override void Start()
	{
		restScale = transform.localScale;
		base.Start();
	}

	protected override void OnAfterInitText()
	{
		GetComponentInChildren<HealthSlider>(true)?.RegisterText(Color.white, () => $"{this.GetAttributeCount()}");
	}

	protected override void ReplaceSprite()
	{
		damageArt.UpdateSprite(thePlantHealth, thePlantMaxHealth);
	}

	public override void TakeDamage(int damage, int damageType)
	{
		if (IgnoresExplosion((DamageType)damageType)) return;
		TakeDamage(damage);
	}

	public override void TakeDamage(int damage)
	{
		if (damage > maxHitDamage) damage = maxHitDamage;
		damage = ApplyChargedStrikeReduction(damage);
		base.TakeDamage(damage);
	}

	public override void Crashed() { }

	public override void DieEvent(DieReason reason = DieReason.Default)
	{
		diedOrExploded = true;
		ExplodeOnDeath(this, reason);
	}

	internal static void ExplodeOnDeath(Plant plant, DieReason reason)
	{
		int code = (int)reason;
		if (code < 0 || code > 12 || ((0x1981 >> code) & 1) == 0) return;
		if (plant == null || plant.board == null || plant.board.boardAction == null) return;

		Vector3 pos = plant.transform.position;
		int column = Lawnf.GetColumnFromX(pos.x);
		plant.board.boardAction.SetDoom(
			column,
			plant.thePlantRow,
			true,
			new Vector2(pos.x, pos.y),
			1800,
			null,
			true,
			(PlantType)plant.thePlantType,
			ParticleType.Doom);
	}

	protected override void OnUpdate(float dt)
	{
		if (board == null || !this.IsPlantActive() || diedOrExploded || isAshy || thePlantHealth <= 0)
			return;
		if (!Lawnf.TravelAdvanced(AdvBuff.越滚越大))
			return;

		if (departureTime < 0f)
		{
			energyTime += dt;
			if (energyTime >= 1f)
			{
				int ticks = (int)energyTime;
				energyTime -= ticks;
				this.AddAttributeCount(ticks * 2);
				InitText();
			}

			if (summonTime < 0f)
			{
				if (this.GetAttributeCount() < summonEnergy)
					return;
				summonTime = 0f;
			}

			float prevSummon = summonTime;
			float nextSummon = summonTime + dt;
			if (prevSummon < summonMoment && nextSummon > summonMoment)
				nextSummon = summonMoment;
			summonTime = nextSummon;

			float yFactor;
			if (nextSummon < summonMoment)
			{
				float t = Mathf.Clamp01(nextSummon / summonMoment);
				float smooth = 3f * t * t - 2f * t * t * t;
				yFactor = 1f - 0.3f * smooth;
			}
			else
			{
				float t = Mathf.Clamp01((nextSummon - summonMoment) / (summonDuration - summonMoment));
				float smooth = 3f * t * t - 2f * t * t * t;
				yFactor = 1f - 0.3f * (1f - smooth);
			}

			Resize(new Vector3(restScale.x, restScale.y * yFactor, restScale.z));

			if (prevSummon < summonMoment && nextSummon >= summonMoment)
			{
				this.AddAttributeCount(-summonEnergy);
				SpawnRoller(false);
				InitText();
			}

			if (nextSummon >= summonDuration)
				summonTime = -1f;
		}
		else
		{
			departureTime += dt;
			float t = Mathf.Clamp01(departureTime / departureDuration);
			float smooth = 3f * t * t - 2f * t * t * t;
			Vector3 targetScale = restScale / residentScale;
			Resize(Vector3.LerpUnclamped(departureStartScale, targetScale, smooth));

			if (departureTime >= departureDuration)
			{
				SpawnRoller(true);
				this.Die(DieReason.BySelf);
			}
		}
	}

	private void OnZombieDeath(object value)
	{
		if (board == null || diedOrExploded || isAshy || thePlantHealth <= 0 || departureTime >= 0f || !this.IsPlantActive())
			return;
		if (value is not Zombie z || z.board != board || z.theZombieRow != thePlantRow || z.isMindControlled)
			return;
		if (!z.isDoom)
			return;

		this.AddAttributeCount(1);
		InitText();
	}

	public override bool OnClicked(Mouse mouse)
	{
		if (diedOrExploded || isAshy || thePlantHealth <= 0 || !this.IsPlantActive() || departureTime >= 0f)
			return false;
		if (!Lawnf.TravelAdvanced(AdvBuff.越滚越大))
			return false;

		departureStartScale = transform.localScale;
		departureTime = 0f;
		return true;
	}

	private void Resize(Vector3 scale)
	{
		Vector3 groundPos = shadow != null ? shadow.transform.position : transform.position;
		transform.localScale = scale;
		AdjustPosition(groundPos);
	}

	private void SpawnRoller(bool departing = false)
	{
		if (bowlingPrefab == null || board == null) return;
		Vector3 spawnPos = shadow != null ? shadow.transform.position : transform.position;
		BigDoomNutBall ball = Instantiate(bowlingPrefab, spawnPos, Quaternion.identity, board.transform);
		if (ball != null)
			ball.Initialize(this, departing);
	}
}
