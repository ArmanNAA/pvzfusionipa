using UnityEngine;

public class Bullet_hypnoPea : Pea
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var z))
        {
            float healthBefore = z.theHealth;
            bool dyingBefore = z.beforeDying;
            z.TakeSourcedDamage(DamageType.Normal, Damage, fromType);
            ParticleManager.Instance?.SetParticle(ParticleType.HypnoPeaSplat, transform.position, z.theZombieRow);
            SummonOnDeath(z, healthBefore, dyingBefore);
            PlaySound(z);
        }
        Die();
    }

    internal static void SummonOnDeath(Zombie target, float healthBefore, bool dyingBefore)
    {
        bool startedDying = !dyingBefore && target.beforeDying;
        bool lostLastHealth = healthBefore > 0f && target.theHealth <= 0f && !target.beforeDying;
        if (!startedDying && !lostLastHealth) return;

        var board = target.board ?? Board.Instance;
        Vector2 position = target.Position;
        int row = target.theZombieRow;
        if (board == null || board.GetBoxType(target.Column, row) == BoxType.Water)
            return;

        (board.createZombie ?? CreateZombie.Instance)?.SetZombieWithMindControl(
            0, row, (int)ZombieType.PeaShooterZombie, position.x);
        ParticleManager.Instance?.SetParticle(ParticleType.HypnoEmperorSkinCloud, position + Vector2.up * 0.5f, row);
    }

    protected virtual void HitPlant(Plant plant)
    {
        if (plant == null) return;
        if (ParticleManager.Instance != null)
            ParticleManager.Instance.SetParticle(ParticleType.RandomCloud, transform.position, plant.thePlantRow);
        plant.Recover(Mathf.Max(20, theBulletDamage));
        plant.FlashOnce();
        GameAPP.PlaySound(57);
        Die();
    }
}
