using UnityEngine;

public class Bullet_firePea_super : Bullet_pierce
{
    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = Lawnf.TravelAdvanced(8) || Lawnf.TravelAdvanced(12008) ? 1000000 : 3;
    }

    public override void OnFire(Plant torch)
    {
        const int ultimateFirePea = 107;
        var board = Board.Instance;
        if (torch == null || torch.thePlantType != 948 || board == null || !Lawnf.TravelAdvanced(3010)
            || ((int)fromType != 999 && (int)fromType != 5000)
            || !GameAPP.bulletPrefab.TryGetValue(ultimateFirePea, out _))
            return;

        Vector3 origin = transform.position;
        for (int row = 0; row < board.roadNum; row++)
        {
            if (row == theBulletRow) continue;

            GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, row, ultimateFirePea,
                (int)BulletMoveWay.MoveRight_threePeater, theBulletDamage * 2);
            if (shot != null && shot.TryGetComponent<Bullet>(out var projectile))
            {
                projectile.Damage = theBulletDamage * 2;
                projectile.fromType = fromType;
            }
        }
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        PlayFireImpact();
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        target.Warm();
        if (Lawnf.TravelAdvanced(8))
            target.JalaedExplode(jala: true, damage: theBulletDamage);
        PlayFireImpact();
    }

    private void PlayFireImpact()
    {
        GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(33, transform.position, theBulletRow);
    }
}
