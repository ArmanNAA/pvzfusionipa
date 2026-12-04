using System.Collections.Generic;
using UnityEngine;

public class PotatoFume : FumeShroom
{
    private const float RechargeTime = 15f;


    private float flashTimer;

    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = RechargeTime;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        flashTimer -= Time.fixedDeltaTime;
        if (flashTimer > 0f) return;

        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("flash");
        flashTimer = Mathf.Max(0.5f, attributeCountdown / 5f);
    }

    protected virtual void Attack() => AttackZombie();

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;

        Transform nozzle = shoot != null ? shoot : (transform.Find("Shoot") ?? transform);
        var fumes = CreateParticle.SetParticle(ParticleType.Fume_potato, nozzle.position, board.VisualRow(thePlantRow));
        if (fumes != null && fumes.transform.parent != board.transform)
            fumes.transform.SetParent(board.transform, true);

        Attack();
        if (attributeCountdown <= 0f)
            attributeCountdown = RechargeTime;

        GameAPP.PlaySound(SoundType.Fume);
        return null;
    }

    protected override void DamageFumeTarget(Zombie target)
    {
        if (attributeCountdown > 0f)
        {
            base.DamageFumeTarget(target);
            return;
        }

        GameAPP.PlaySound(SoundType.PotatoMine);
        Vector3 position = target.shadow != null ? target.shadow.transform.position : target.transform.position;
        position.y += 0.5f;
        int row = target.theZombieRow;
        var blast = CreateParticle.SetParticle(ParticleType.PotaoExplode, position, board.VisualRow(row));
        if (blast != null && blast.transform.parent != board.transform)
            blast.transform.SetParent(board.transform, true);

        var hit = new HashSet<Zombie>();
        foreach (Collider2D contact in Physics2D.OverlapCircleAll(position, 0f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(contact, out var zombie) || zombie.board != board
                || zombie.theZombieRow != row || zombie.isMindControlled || zombie.theHealth <= 0f
                || zombie.theStatus == (int)ZombieStatus.Dying || zombie.theStatus == (int)ZombieStatus.Flying
                || zombie.theStatus == (int)ZombieStatus.Imp_fly || !hit.Add(zombie))
                continue;

            zombie.TakeSourcedDamage(DamageType.Explode, attackDamage * 10, (MixData.PlantType)thePlantType);
        }
    }
}
