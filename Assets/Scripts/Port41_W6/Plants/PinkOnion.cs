using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PinkOnion : Prismflower
{
    public GameObject electric;

    private PinkOnion leader;
    private readonly HashSet<Zombie> struckByBeam = new HashSet<Zombie>();

    protected override void Awake()
    {
        if (transform.Find("Shadow") == null)
        {
            var anchor = new GameObject("Shadow");
            anchor.transform.SetParent(transform, false);
        }
        base.Awake();
        this.SetAttributeCountdown(1.5f);
    }

    protected override void Start()
    {
        base.Start();
        SetMain();
    }

    protected override void Update() => Tick(Time.deltaTime);

    public virtual void SetMain()
    {
        if (board == null) return;
        foreach (var plant in Lawnf.GetPlants(thePlantType, board))
        {
            if (plant is not PinkOnion peer || peer.thePlantHealth <= 0) continue;
            peer.leader = this;
            if (peer.electric != null) peer.electric.SetActive(peer == this);
        }
        leader = this;
        if (electric != null) electric.SetActive(true);
    }

    public override void AttributeEvent()
    {
        this.SetAttributeCountdown(1.5f);
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (leader == null || leader.thePlantHealth <= 0) SetMain();
        if (leader == this) SearchZombieUpdate();
    }

    public override void SearchZombieUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0 || leader != this ||
            this.GetPlantStatus() == PlantStatus.Prism_shoot) return;

        Vector2 origin = (shoot != null ? shoot : transform).position;
        Zombie closest = null;
        float closestDistance = float.PositiveInfinity;
        foreach (var hit in Physics2D.OverlapCircleAll(origin, 4f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var candidate) || !CanStrike(candidate) ||
                Mathf.Abs(candidate.theZombieRow - thePlantRow) > 2) continue;
            float distance = ((Vector2)hit.bounds.center - origin).sqrMagnitude;
            if (distance >= closestDistance) continue;
            closest = candidate;
            closestDistance = distance;
        }
        if (closest == null) return;

        int damage = 0;
        int strikes = 0;
        foreach (var plant in Lawnf.GetPlants(thePlantType, board))
        {
            if (plant is not PinkOnion peer || peer.thePlantHealth <= 0 || !peer.IsPlantActive()) continue;
            peer.anim?.SetTrigger("shoot");
            peer.SetAttributeCountdown(1.4f);
            damage += peer.attackDamage;
            strikes++;
        }
        if (strikes == 0) return;

        this.SetPlantStatus(PlantStatus.Prism_shoot);
        GameAPP.PlaySound(128, .4f, 1f);
        StartCoroutine(Attacking(closest, origin, damage / strikes, strikes));
    }

    public override void AnimShoot() => SearchZombieUpdate();

    public override void AttackOtherZombie(Zombie basicZombie, Vector2 center, int damage)
    {
        if (CanStrike(basicZombie) && isActiveAndEnabled)
            StartCoroutine(Attacking(basicZombie, center, damage, 1));
    }

    private bool CanStrike(Zombie zombie) =>
        zombie != null && zombie.board == board && zombie.Alive && !zombie.isMindControlled
        && !zombie.IsAwaitingVisibleEntrance && Lawnf.InPcLandStatus(zombie.theStatus);

    private IEnumerator Attacking(Zombie target, Vector2 center, int damage, int remaining)
    {
        var hitCount = new Dictionary<Zombie, int>();
        var targets = new HashSet<Zombie>();
        yield return new WaitForSeconds(.02f);
        while (remaining-- > 0 && board != null && thePlantHealth > 0)
        {
            if (GameAPP.theGameStatus != 0)
            {
                yield return null;
                remaining++;
                continue;
            }

            if (!CanStrike(target)) break;
            Vector2 position = target.TryGetComponent(out Collider2D collider)
                ? collider.bounds.center : target.transform.position;
            Vector2 beam = position - center;
            CreateLine(center, position, .14f, board.VisualRow(target.theZombieRow));
            struckByBeam.Clear();
            foreach (var hit in Physics2D.RaycastAll(center, beam.normalized, beam.magnitude, zombieLayer))
            {
                if (!BulletHitFilter.TryResolveZombie(hit.collider, out var crossed) || crossed == target ||
                    !CanStrike(crossed) || !struckByBeam.Add(crossed)) continue;
                ApplyDamage(crossed, damage);
            }
            ApplyDamage(target, damage);
            GameAPP.PlaySound(128, .1f, 1f);
            hitCount.TryGetValue(target, out int count);
            hitCount[target] = count + 1;

            Zombie next = null;
            int fewestHits = int.MaxValue;
            targets.Clear();
            foreach (var hit in Physics2D.OverlapCircleAll(position, 3f, zombieLayer))
            {
                if (!BulletHitFilter.TryResolveZombie(hit, out var other) || other == target ||
                    !CanStrike(other) || !targets.Add(other)) continue;
                hitCount.TryGetValue(other, out int hits);
                if (hits >= fewestHits) continue;
                next = other;
                fewestHits = hits;
            }
            center = position;
            target = next;
            yield return new WaitForSeconds(.02f);
        }
        struckByBeam.Clear();
        this.SetPlantStatus(PlantStatus.Default);
    }

    private void ApplyDamage(Zombie zombie, int damage)
    {
        bool wasAlive = zombie.Alive;
        int armorHealth = zombie.theFirstArmorHealth;
        zombie.TakeSourcedDamage(DamageType.Normal, damage, (MixData.PlantType)thePlantType);
        if (wasAlive && (!zombie.Alive || (armorHealth > 0 && zombie.theFirstArmorHealth <= 0)))
        {
            var candidates = Lawnf.GetPlants(MixData.PlantType.CattailLour, board);
            if (candidates.Count > 0 && candidates[Random.Range(0, candidates.Count)] is CattailLour lour)
                lour.Supply(!Lawnf.TravelAdvanced(AdvBuff.特制弹药));
        }
        float reduction = TypeMgr.IsLeaderZombie((ZombieType)zombie.theZombieType) ? 1f : 3f;
        zombie.ModifyArmor(ArmorBonus.Self, -reduction, add: true);
    }
}
