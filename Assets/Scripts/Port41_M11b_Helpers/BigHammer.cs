using GameLevel.RogueShooting;
using UnityEngine;

public class BigHammer : MonoBehaviour
{
    public Transform shoot;
    private LayerMask zombieLayer;
    private int count;

    private void Awake()
    {
        zombieLayer = LayerMask.GetMask("Zombie");
    }

    public void AnimAttack()
    {
        if (count >= 3) return;
        int damage = Lawnf.Multiply(1500, ShootingManager.Damage);
        GameAPP.PlaySound(SoundType.GargantuarThump);
        ScreenShake.TriggerShake(0.05f);

        Vector3 pos = shoot != null ? shoot.position : transform.position;
        var cols = Physics2D.OverlapCircleAll(pos, 4f, zombieLayer);
        foreach (var c in cols)
        {
            if (c.TryGetComponent<Zombie>(out var zombie) && IsGroundTarget((ZombieStatus)zombie.theStatus))
                zombie.TakeSourcedDamage(DamageType.NormalAll, damage, MixData.PlantType.Synergy_锤子);
        }

        if (++count == 3) Destroy(gameObject, 0.5f);
    }

    private static bool IsGroundTarget(ZombieStatus status) => status switch
    {
        ZombieStatus.Pol_jump or ZombieStatus.Snokle_inWater or ZombieStatus.Dolphinrider_jump or ZombieStatus.Flying
            or ZombieStatus.Miner_digging or ZombieStatus.Miner_rising or ZombieStatus.Imp_fly
            or ZombieStatus.Polo_bigJump or ZombieStatus.Boss
            or ZombieStatus.Bungi_down or ZombieStatus.Bungi_up or ZombieStatus.Bungi_awake => false,
        _ => true
    };
}
