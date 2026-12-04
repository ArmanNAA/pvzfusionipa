using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

public class UltimateGloom : IceGloom
{
    private const float RingRadius = 2.2f;
    private const int RingPoints = 8;
    private const PlantSpeedAdder ViolentPowerSpeed = (PlantSpeedAdder)10;
    private bool deathBlastStarted;
    private readonly Queue<float> violentPowerQueue = new Queue<float>();
    private float violentPowerTime;

    protected override void OnUpdate(float dt)
    {
        UpdateViolentPower(dt);
        base.OnUpdate(dt);
    }

    public virtual void UpdateViolentPower(float dt)
    {
        violentPowerTime += dt;
        if (!Lawnf.TravelUltimate(UltiBuff.以暴制暴))
        {
            violentPowerQueue.Clear();
        }
        else
        {
            while (violentPowerQueue.Count > 0 && violentPowerTime >= violentPowerQueue.Peek())
                violentPowerQueue.Dequeue();
        }
        this.ModifySpeed(ViolentPowerSpeed, violentPowerQueue.Count * 0.1f);
    }

    public virtual void OnDoomExplosion()
    {
        if (!Lawnf.TravelUltimate(UltiBuff.以暴制暴)) return;
        UpdateViolentPower(0f);
        if (violentPowerQueue.Count >= 30)
            violentPowerQueue.Dequeue();
        violentPowerQueue.Enqueue(violentPowerTime + 10f);
        this.ModifySpeed(ViolentPowerSpeed, violentPowerQueue.Count * 0.1f);
    }

    public override void TakeDamage(int damage, int damageType = 0)
    {
        if (damageType == (int)DamageType.DoomExplode && thePlantHealth > 0)
            OnDoomExplosion();
        base.TakeDamage(damage, damageType);
    }

    protected override void AttackZombie()
    {
        if (center == null)
        {
            return;
        }
        var targets = new HashSet<Zombie>();
        float radius = 4f + this.GetAttributeCount() * .5f;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center.transform.position, radius, zombieLayer))
        {
            if (TryFindTarget(hit, targets, out var target)) Hit(target, attackDamage);
        }
        if (targets.Count != 0) GameAPP.PlaySound(Random.Range(0, 3));
    }

    public override void StarUp() => OnStarUp();

    public void OnStarUp()
    {
        if (starUp) return;
        base.StarUp();
        anim?.SetBool("starUp", true);
        AddSpeed(0.5f);
    }

    public virtual void StarShoot(Vector2 center, int depth, bool spread = true)
        => StarShoot(center, depth, spread, new HashSet<Zombie>());

    private async void StarShoot(Vector2 center, int depth, bool spread, HashSet<Zombie> targets)
    {
        if (board == null || depth < 0) return;

        var spreadTargets = spread ? new HashSet<Zombie>() : null;
        bool hitAny = false;
        foreach (var hit in Physics2D.OverlapCircleAll(center, depth > 0 ? RingRadius : .5f, zombieLayer))
        {
            if (!TryFindTarget(hit, targets, out var target)) continue;

            Hit(target, attackDamage * 2);
            hitAny = true;
            if (spread)
                StarShoot(hit.bounds.center, 1, false, spreadTargets);
        }

        if (hitAny) GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        if (depth == 0) return;

        ParticleManager.Instance?.SetParticle(ParticleType.SuperGloom, center, thePlantRow)?.SetSpeed(1f);
        GameAPP.PlaySound(57, 0.5f, 1f);
        if (await UniTask.Delay(500, cancellationToken: this.GetCancellationTokenOnDestroy()).SuppressCancellationThrow())
            return;

        var ringTargets = new HashSet<Zombie>();
        foreach (var point in Lawnf.GetCirclePoints(center, RingRadius, RingPoints))
            StarShoot(point, depth - 1, spread, ringTargets);
    }

    protected override Bullet Shoot1()
    {
        if (board == null || center == null) return null;

        Vector2 origin = center.transform.position;
        if (starUp)
        {
            StarShoot(origin, 2);
        }
        else
        {
            ParticleManager.Instance?.SetParticle(ParticleType.SuperGloom, origin, thePlantRow);
            Vector2[] points = Lawnf.GetCirclePoints(origin, RingRadius, RingPoints)
                .ConvertAll(point => (Vector2)point).ToArray();
            AttackZombie();
            AttackZombie2(points, 1.5f + this.GetAttributeCount() * .5f);
        }
        return null;
    }

    public virtual void CheckDie()
    {
        if (thePlantHealth <= 0) Die();
    }

    public override void AttributeEvent()
    {
        Recover(Mathf.Max(20, thePlantMaxHealth / 20));
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (reason == DieReason.ByMix) return;
        if (board == null || deathBlastStarted) return;
        deathBlastStarted = true;

        if (Lawnf.TravelUltimate(UltiBuff.万籁俱寂))
        {
            board.boardAction.SetDoom(thePlantColumn, thePlantRow, false, iceDoom: true, damage: 1000000,
                effect: 3, fromType: thePlantType);
            NotifyDoomExplosion(board, transform.position, 5f, fullScreen: true);
        }

        int damage = Lawnf.TravelAdvanced(12005) ? 1000000 : 1800;
        board.boardAction.SetDoom(thePlantColumn, thePlantRow, false, iceDoom: true, damage: damage, fromType: thePlantType);
        NotifyDoomExplosion(board, transform.position, 5f, fullScreen: true);
    }

    internal static void NotifyDoomExplosion(Board board, Vector2 center, float radius, bool fullScreen = false)
    {
        if (board == null || !Lawnf.TravelUltimate(UltiBuff.以暴制暴)) return;
        foreach (var plant in Lawnf.GetPlants(MixData.PlantType.UltimateGloom, board))
            if (plant is UltimateGloom gloom && gloom.thePlantHealth > 0
                && (fullScreen || ((Vector2)(gloom.shadow != null ? gloom.shadow.transform.position : gloom.transform.position)
                    - center).sqrMagnitude <= radius * radius))
                gloom.OnDoomExplosion();
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }

    protected override GameObject FireShot()
    {
        Shoot1();
        return gameObject;
    }

    public virtual async void AttackZombie2(Vector2[] vectors, float range)
    {
        if (vectors == null || board == null) return;
        if (await UniTask.Delay(500, cancellationToken: this.GetCancellationTokenOnDestroy()).SuppressCancellationThrow())
            return;
        if (board == null) return;

        GameAPP.PlaySound(57, 0.5f, 1f);
        var targets = new HashSet<Zombie>();
        foreach (var point in vectors)
        {
            ParticleManager.Instance?.SetParticle(ParticleType.SuperGloom, point, thePlantRow, lim: false, scale: .5f);
            foreach (var hit in Physics2D.OverlapCircleAll(point, range, zombieLayer))
            {
                if (!TryFindTarget(hit, targets, out var target)) continue;

                Hit(target, attackDamage);
            }
        }
    }

    private bool TryFindTarget(Collider2D hit, HashSet<Zombie> targets, out Zombie target)
    {
        return BulletHitFilter.TryResolveZombie(hit, out target) && target.board == board &&
            SearchUniqueZombie(target) && Squash.IsThrowLandStatus(target) && targets.Add(target);
    }

    private void Hit(Zombie target, int damage)
    {
        target.TakeSourcedDamage(DamageType.IceAll, damage, (MixData.PlantType)thePlantType);
        if (target.Alive) target.AddfreezeLevel(5);
    }
}
