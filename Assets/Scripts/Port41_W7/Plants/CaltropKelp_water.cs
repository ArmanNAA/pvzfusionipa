using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class CaltropKelp_water : Attacker
{
    private readonly HashSet<Zombie> seen = new HashSet<Zombie>();

    protected override void Update()
    {
        base.Update();
        if (board != null && GameAPP.theGameStatus == 0 && this.IsPlantActive()) PlantShootUpdate();
    }

    protected override void PlantShootUpdate()
    {
        UpdateAttackCountDown();
        if (thePlantAttackCountDown > 0f) return;
        thePlantAttackCountDown = thePlantAttackInterval * Random.Range(0.95f, 1.05f);
        SearchZombieUpdate();
    }

    public virtual void SearchZombieUpdate()
    {
        if (anim != null) SearchZombieUpdate(zombie => anim.SetTrigger("attack"));
    }

    public virtual void AnimAttack() => SearchZombieUpdate(ApplyAttack);

    public virtual void Grab() => AnimAttack();

    private void SearchZombieUpdate(Action<Zombie> action)
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;
        seen.Clear();
        foreach (var hit in Physics2D.OverlapCircleAll(transform.position, 0.5f, zombieLayer))
        {
            if (!hit.TryGetComponent<Zombie>(out var zombie) || zombie.board != board || zombie.isMindControlled
                || zombie.theZombieRow != thePlantRow || zombie.theHealth <= 0f || zombie.IsAwaitingVisibleEntrance
                || zombie.theStatus == (int)ZombieStatus.Flying || zombie.theStatus == (int)ZombieStatus.Miner_digging
                || zombie.theStatus == (int)ZombieStatus.Imp_fly || !seen.Add(zombie))
                continue;

            action(zombie);
        }
    }

    private void ApplyAttack(Zombie zombie)
    {
        zombie.TakeSourcedDamage(DamageType.Shieldless, attackDamage, (MixData.PlantType)thePlantType);
        if (!TypeMgr.IsBossZombie(zombie.theZombieType)) zombie.SetKelped(2f);
        if (TypeMgr.IsDriverZombie(zombie.theZombieType)) TakeDamage(10);
    }
}
