using UnityEngine;

public class StarSniper : SniperPea
{
    protected override void AttackZombie(Zombie target, int damage, DamageType type = DamageType.Shieldless)
    {
        Vector2 center = target.GetComponent<Collider2D>().bounds.center;
        int row = target.theZombieRow;
        target.TakeSourcedDamage(type, damage, (MixData.PlantType)thePlantType);
        ParticleManager.Instance?.SetParticle(44, center, row);
        if (type == DamageType.MaxDamage)
        {
            var meteor = board.CreatePassiveMateorite();
            if (meteor == null) return;
            meteor.baseDamage = attackDamage * 18;
            meteor.bulletDamage = attackDamage;
            meteor.fromType = (MixData.PlantType)thePlantType;
            return;
        }

        for (int angle = -36; angle < 324; angle += 72)
        {
            var rotation = Quaternion.Euler(0f, 0f, angle);
            Vector2 position = center + (Vector2)(rotation * Vector3.right) * 3f;
            var go = CreateBullet.Instance.SetBullet(position.x, position.y, row, 39, -1);
            if (go == null || !go.TryGetComponent<Bullet_star>(out var star)) continue;
            star.Damage = attackDamage;
            star.zombie = target.gameObject;
            star.track = true;
            star.fromType = (MixData.PlantType)thePlantType;
            star.parentPlant = gameObject;
            star.transform.rotation = rotation;
        }
    }
}
