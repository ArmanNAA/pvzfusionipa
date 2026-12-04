using UnityEngine;

public class UltimateHypnoPumpkin : HypnoPumpkin
{
    public GameObject c1;
    public GameObject c2;

    private float pulseTimer;
    private Plant boostedHypno;
    private bool lastPerpetualBuff;
    public int HypnoChargeLevel { get; private set; } = 1;

    protected override void Start()
    {
        base.Start();
        pulseTimer = Random.Range(6f, 15f);
        this.SetAttributeCountdown(1f);
        GetEnergy(0);
    }

    public static float GetHypnoInterval(int level) => level == 3 ? 6f : level == 2 ? 10f : 15f;

    public static void HypnoZombie(Plant pumpkin, int level)
    {
        if (level <= 0 || pumpkin == null || pumpkin.board == null || pumpkin.shadow == null) return;
        float bonus = 0.6f * level;
        Vector2 origin = pumpkin.shadow.transform.position;
        var hits = Physics2D.OverlapCircleAll(origin + Vector2.up * .5f, 2.25f, pumpkin.zombieLayer);
        foreach (var collider in hits)
        {
            if (!BulletHitFilter.TryResolveZombie(collider, out var target) || !pumpkin.CanHitUniqueZombie(target)
                || !Lawnf.InPcLandStatus(target.theStatus)) continue;
            target.SetMindControl();
            if (!target.isMindControlled) continue;
            ParticleManager.Instance?.SetParticle(99, origin, pumpkin.thePlantRow);
            foreach (var plant in Lawnf.Get1x1Plants(pumpkin.thePlantColumn, pumpkin.thePlantRow))
                if (plant != null && plant.thePlantType != 924)
                    plant.ModifyTempDamage(PlantDamageAdder.UltimateHypnoPumpkin, bonus, 1f, false);
            break;
        }
    }

    public override bool OnEat(Zombie eater)
    {
        if (eater == null || eater.isMindControlled) return false;
        eater.SetMindControl();
        return true;
    }

    protected override void OnUpdate(float dt)
    {
        bool perpetual = Lawnf.TravelUltimate(UltiBuff.永动机);
        if (lastPerpetualBuff != perpetual)
            GetEnergy(0);

        pulseTimer -= dt;
        if (pulseTimer > 0f) return;
        int charge = HypnoChargeLevel;
        pulseTimer = GetHypnoInterval(charge);
        HypnoZombie(this, charge);
    }

    public override void AttributeEvent()
    {
        this.SetAttributeCountdown(1f);
        if (m_zombie != null && m_zombie.isMindControlled && m_zombie.theStatus != 1)
        {
            float ratio = Lawnf.TravelUltimate(UltiBuff.普度众生) ? .05f : .1f;
            float maxHealth = m_zombie.theMaxHealth + m_zombie.theFirstArmorMaxHealth;
            m_zombie.TakeSourcedDamage(DamageType.Shieldless, Mathf.Max(1, (int)(maxHealth * ratio)),
                (MixData.PlantType)thePlantType);
            GetEnergy(4);
        }
        int charge = HypnoChargeLevel;
        GetEnergy(charge == 1 ? -1 : -2);

        Plant next = null;
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
            if (plant != null && plant.thePlantType == 924) { next = plant; break; }
        if (boostedHypno != null && boostedHypno != next)
            boostedHypno.ModifyDamage(PlantDamageAdder.UltimateHypnoPumpkin, 0f);
        boostedHypno = next;
        if (boostedHypno != null)
            boostedHypno.ModifyDamage(PlantDamageAdder.UltimateHypnoPumpkin, charge * .6f);
    }

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        ClearBoost();
        base.OnMove(originalColumn, originalRow, newColumn, newRow);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        ClearBoost();
        if (reason == DieReason.ByShovel)
            Lawnf.SetDroppedCard(shadow.transform.position, 924);
        base.DieEventMustExecute(reason);
    }

    private void ClearBoost()
    {
        if (boostedHypno != null) boostedHypno.ModifyDamage(PlantDamageAdder.UltimateHypnoPumpkin, 0f);
        boostedHypno = null;
    }

    private void GetEnergy(int value)
    {
        lastPerpetualBuff = Lawnf.TravelUltimate(UltiBuff.永动机);
        int minEnergy = lastPerpetualBuff ? 50 : 0;
        int energy = Mathf.Max(this.GetAttributeCount() + value, minEnergy);
        this.SetAttributeCount(energy);
        int previous = HypnoChargeLevel;
        HypnoChargeLevel = energy >= 100 && lastPerpetualBuff ? 3 : energy >= 50 ? 2 : 1;
        if (c1 != null) c1.SetActive(HypnoChargeLevel >= 2);
        if (c2 != null) c2.SetActive(HypnoChargeLevel >= 3);
        this.SetPlantStatus((PlantStatus)((int)PlantStatus.UltimateHypno_Charge1 + HypnoChargeLevel - 1));
        if (previous != HypnoChargeLevel)
            pulseTimer *= GetHypnoInterval(HypnoChargeLevel) / GetHypnoInterval(previous);
    }
}
