using System.Collections.Generic;
using UnityEngine;

public class Bullet_melon : Bullet_cabbage
{
    private const int SplashContactLimit = 50;
    private static readonly Collider2D[] splashContacts = new Collider2D[SplashContactLimit];

    internal bool? MelonPotAtLaunch { get; set; }

    protected virtual float SplashRadius => 1.5f;

    public override void HitLand()
    {
        CreateParticle.SetParticle(55, transform.position, theBulletRow);
        AttackOtherZombie(null);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        CreateParticle.SetParticle(55, transform.position, theBulletRow);
        target.TakeSourcedDamage(DamageType.NormalAll, theBulletDamage, fromType);
        AttackOtherZombie(target);
        CabbageFume.RelayLobImpact(this, target.board);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }

    protected virtual void AttackEffect(Zombie direct)
    {
        GameAPP.PlaySound(Random.Range(3, 6));
    }

    protected virtual void SplashEffect(Zombie splashed, float splashDuration)
    {
        if (GameAPP.theGameStatus != 0) return;
    }

    protected virtual void AttackOtherZombie(Zombie primary)
    {
        int contactCount = Physics2D.OverlapCircleNonAlloc(transform.position, SplashRadius, splashContacts, zombieLayer);
        if (contactCount == 0)
            return;

        var targets = new List<Zombie>(contactCount);
        for (int i = 0; i < contactCount; i++)
        {
            if (BulletHitFilter.TryResolveZombie(splashContacts[i], out var target) && target != primary
                && !target.isMindControlled && !target.IsAwaitingVisibleEntrance && IsSplashTarget(target)
                && Mathf.Abs(target.theZombieRow - theBulletRow) <= 1 && !targets.Contains(target))
                targets.Add(target);
        }
        System.Array.Clear(splashContacts, 0, contactCount);

        int splashDamage = (MelonPotAtLaunch ?? HasMelonPotInLane())
            ? (int)(theBulletDamage * 0.67f)
            : (int)Mathf.Min(Mathf.Max(1, (theBulletDamage * 8) / contactCount), theBulletDamage * 0.33f);
        float splashDuration = Mathf.Max(0.5f, 4f / Mathf.Max(1, targets.Count));
        foreach (var target in targets)
        {
            if (target == null) continue;
            target.TakeSourcedDamage((DamageType)GetSplashDamageType(), splashDamage, fromType);
            SplashEffect(target, splashDuration);
        }
    }

    private static bool IsSplashTarget(Zombie target)
    {
        int status = target.theStatus;
        return target.theHealth > 0 && !TypeMgr.IsAirborneZombie(target)
            && status != 1 && status != 3 && status != 9 && status != 10 && status != 12
            && (status < 20 || status > 24) && status != 44;
    }

    protected virtual int GetSplashDamageType()
    {
        return (int)DamageType.NormalAll;
    }

    private bool HasMelonPotInLane()
    {
        if (Board.Instance == null || Board.Instance.plantArray == null || parentPlant == null || !parentPlant.TryGetComponent<Plant>(out var pp))
        {
            return false;
        }
        foreach (GameObject pGo in Board.Instance.plantArray)
        {
            if (pGo != null && pGo.TryGetComponent<Plant>(out var pot) && pot.thePlantType == (int)MixData.PlantType.MelonPot && pot.thePlantColumn == pp.thePlantColumn && pot.thePlantRow == pp.thePlantRow)
            {
                return true;
            }
        }
        return false;
    }
}
