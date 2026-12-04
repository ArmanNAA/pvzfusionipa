using UnityEngine;

public class ObsidianPotatoNut : UltimateTallNut
{
    private float storedDamage;

    public override void TakeDamage(int damage)
    {
        if (damage > 0) Storge(damage);
        base.TakeDamage(damage);
    }

    public void Storge(int damage)
    {
        storedDamage += damage;
        if (storedDamage < 1000f) return;
        storedDamage = 0f;
        Vector3 position = shadow.transform.position;
        AoeDamage.SmallBombPotato(position, 1f, zombieLayer, thePlantRow, 500, thePlantType);
        ParticleManager.Instance?.SetParticle(8, position, 11);
        GameAPP.PlaySound(47);
    }
}
