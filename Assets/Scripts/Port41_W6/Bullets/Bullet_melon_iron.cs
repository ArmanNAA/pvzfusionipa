using UnityEngine;

public class Bullet_melon_iron : Bullet_melon
{
    private bool? melonPotAtLaunch;

    protected override void Start()
    {
        base.Start();
        melonPotAtLaunch = MelonVariantSplash.HasMelonPot(this);
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        CreateParticle.SetParticle(124, transform.position, target.theZombieRow);
        MelonVariantSplash.DamageArmorTarget(this, target, theBulletDamage);
        AttackOtherZombie(target);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        CabbageFume.RelayLobImpact(this, target.board);
        Die();
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(124, transform.position, theBulletRow);
        AttackOtherZombie(null);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }

    protected override void AttackOtherZombie(Zombie primary)
    {
        MelonVariantSplash.Apply(this, primary, melonPotAtLaunch, (target, damage) =>
        {
            MelonVariantSplash.DamageArmorTarget(this, target, damage);
        });
    }
}

internal static class MelonVariantSplash
{
    private static readonly Collider2D[] contacts = new Collider2D[50];

    internal static void Apply(Bullet_melon bullet, Zombie primary, bool? melonPotAtLaunch, System.Action<Zombie, int> hit)
    {
        Vector2 center = (Vector2)bullet.transform.position + Vector2.down * 0.5f;
        int contactCount = Physics2D.OverlapCircleNonAlloc(center, 1.5f, contacts, bullet.zombieLayer);
        if (contactCount == 0)
            return;

        var targets = new System.Collections.Generic.List<Zombie>(contactCount);
        for (int i = 0; i < contactCount; i++)
        {
            if (BulletHitFilter.TryResolveZombie(contacts[i], out var target) && target != primary
                && target.theHealth > 0 && !target.isMindControlled && !target.IsAwaitingVisibleEntrance
                && IsSplashStatus(target.theStatus) && Mathf.Abs(target.theZombieRow - bullet.theBulletRow) <= 1
                && !targets.Contains(target))
                targets.Add(target);
        }
        System.Array.Clear(contacts, 0, contactCount);

        int damage = (melonPotAtLaunch ?? HasMelonPot(bullet))
            ? (int)(bullet.theBulletDamage * 0.67f)
            : (int)Mathf.Min(Mathf.Max(1, (bullet.theBulletDamage * 8) / contactCount), bullet.theBulletDamage * 0.33f);
        foreach (var target in targets)
        {
            if (target != null)
                hit(target, damage);
        }
    }

    private static bool IsSplashStatus(int status)
    {
        return status != 1 && status != 3 && status != 9 && status != 10 && status != 12 && status != 13
            && (status < 20 || status > 24) && status != 44;
    }

    internal static bool HasMelonPot(Bullet_melon bullet)
    {
        if (Board.Instance == null || Board.Instance.plantArray == null || bullet.parentPlant == null
            || !bullet.parentPlant.TryGetComponent<Plant>(out var source))
            return false;

        foreach (GameObject candidate in Board.Instance.plantArray)
        {
            if (candidate != null && candidate.TryGetComponent<Plant>(out var plant)
                && plant.thePlantType == (int)MixData.PlantType.MelonPot
                && plant.thePlantColumn == source.thePlantColumn && plant.thePlantRow == source.thePlantRow)
                return true;
        }
        return false;
    }

    internal static void DamageArmorTarget(Bullet_melon bullet, Zombie target, int damage)
    {
        target.TakeSourcedDamage(DamageType.NormalAll, target.theFirstArmor != null ? damage * 2 : damage, bullet.fromType);
    }

    internal static void TryHypnotize(Zombie target)
    {
        long currentHealth = (long)target.theHealth + target.theFirstArmorHealth;
        long totalHealth = (long)target.theMaxHealth + target.theFirstArmorMaxHealth;
        if (target.theStatus != 1 && !target.isMindControlled && currentHealth < totalHealth / 2
            && Random.Range(0, 4) == 0)
            target.SetMindControl(0);
    }
}
