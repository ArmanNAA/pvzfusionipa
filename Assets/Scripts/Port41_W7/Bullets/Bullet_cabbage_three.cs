using UnityEngine;

public class Bullet_cabbage_three : Bullet_cabbage
{
    private const int SecondaryCabbageType = 52;

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            base.HitZombie(zombie);
            return;
        }

        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        PlaySound(target);
        Vector3 position = transform.position;
        LaunchSecondary(position, target);
        ParticleManager.Instance?.SetParticle(ParticleType.PeaSplat, position, target.theZombieRow);
        CabbageFume.RelayLobImpact(this, target.board);
        Die();
    }

    private void LaunchSecondary(Vector3 position, Zombie hitTarget)
    {
        if (GameAPP.bulletPrefab[SecondaryCabbageType] == null) return;

        Zombie closest = null;
        float closestDistance = float.PositiveInfinity;
        foreach (var candidate in Lawnf.GetAllZombies())
        {
            if (candidate == null || candidate == hitTarget || Mathf.Abs(candidate.theZombieRow - theBulletRow) != 1
                || !BulletHitFilter.CanHitZombie(this, candidate, sameLane: false)
                || !Lawnf.InPcLandStatus(candidate.theStatus))
                continue;

            float distance = ((Vector2)(candidate.transform.position - position)).sqrMagnitude;
            if (distance < closestDistance)
            {
                closest = candidate;
                closestDistance = distance;
            }
        }
        if (closest == null) return;

        var shot = Port41BulletHelper.SpawnLobbedBullet(position.x, position.y, closest.theZombieRow,
            closest.gameObject, SecondaryCabbageType, theBulletDamage, flightTime: 0.75f);
        if (shot != null && shot.TryGetComponent<Bullet>(out var secondary))
        {
            secondary.Damage = Damage;
            secondary.parentPlant = parentPlant;
            secondary.fromType = fromType;
            secondary.isZombieBullet = isZombieBullet;
        }
    }
}
