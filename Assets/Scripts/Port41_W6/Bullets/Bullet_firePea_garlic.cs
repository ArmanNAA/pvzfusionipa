using UnityEngine;

public class Bullet_firePea_garlic : Bullet_firePea
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z)) { base.HitZombie(zombie); return; }
        GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
        CreateParticle.SetParticle(33, transform.position, z.board?.VisualRow(z.theZombieRow) ?? z.theZombieRow);
        FireZombie(zombie);
        z.SetPoison(10f);
        Miasma.SetMiasma(z.Position, z.theZombieRow, z.board ?? Board.Instance);
        Die();
    }
}
