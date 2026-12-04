using System.Collections.Generic;
using UnityEngine;

public class Bullet_doom_ulti : Bullet_doom
{
    internal DoomPaper FiringDoomPaper { get; set; }

    protected override bool IsBigDoom => theBulletType == 195;

    public static void ActionOnZombie(Zombie zombie, Bullet bullet)
    {
        if (zombie == null || bullet == null || zombie.theStatus == 1 || zombie.isMindControlled) return;

        int damage = bullet.theBulletDamage;
        bool ultimateEmber = bullet.fromType == MixData.PlantType.UltimateDoomScaredy;
        zombie.SetEmbered(ultimateEmber);

        if (!ultimateEmber)
        {
            if (zombie.HasBuff(EffectType.Cold))
            {
                if (!zombie.HasBuff(EffectType.Freeze))
                    zombie.SetFreeze(1f);
                damage *= 4;
            }

            if (zombie.HasBuff(EffectType.Jala))
                zombie.JalaedExplode(jala: true, damage: bullet.theBulletDamage);
            if (zombie.HasBuff(EffectType.Poison))
                zombie.DamagedByPoison((float)(bullet.theBulletDamage / 40));
        }

        zombie.TakeSourcedDamage(DamageType.Explode, damage, bullet.fromType);
    }

    public void AttackZombies()
    {
        Vector3 position = transform.position;
        AoeDamage.BigBomb(position, 4f, zombieLayer, theBulletRow, theBulletDamage, (int)fromType);
        var seen = new HashSet<Zombie>();
        foreach (var col in Physics2D.OverlapCircleAll(position, 4f, zombieLayer))
        {
            if (col.TryGetComponent<Zombie>(out var target) && seen.Add(target) && Lawnf.InPcLandStatus(target.theStatus))
                ActionOnZombie(target, this);
        }
    }

    protected override void HitPlant(Plant plant)
    {
        if (plant == null)
        {
            HitLand();
            return;
        }

        GameAPP.PlaySound(70, 0.5f, 1f);
        ShowImpact(plant.thePlantRow, false);
        Board owner = Board.Instance;
        int damage = theBulletDamage;
        DoomPaper source = FiringDoomPaper;
        var queue = GameAPP.delayAction;
        if (queue != null)
        {
            for (int second = 0; second < 5; second++)
            {
                queue.SetAction(() =>
                {
                    if (owner == null || Board.Instance != owner || plant == null || plant.thePlantHealth <= 0) return;
                    int previousHealth = plant.thePlantHealth;
                    plant.TakeDamage(damage, (int)DamageType.DoomExplode);
                    if (source != null && source.board == owner)
                        source.RecoverFromEmberHit(previousHealth - plant.thePlantHealth);
                }, second);
            }
        }
        Die();
    }

    protected override void HitZombie(Zombie zombie)
    {
        if (zombie == null)
        {
            HitLand();
            return;
        }

        ShowImpact(theBulletRow, IsBigDoom);
        if (IsBigDoom)
        {
            AttackZombies();
            GameAPP.PlaySound(41);
        }
        else
        {
            GameAPP.PlaySound(70, 0.5f, 1f);
            ActionOnZombie(zombie, this);
        }

        if (!TryTrueDoom(zombie)) TryDoomChain(zombie.board);
        Die();
    }
}
