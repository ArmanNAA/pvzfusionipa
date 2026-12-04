using System;
using System.Collections.Generic;
using UnityEngine;

public class Bullet_jackbox_black : Bullet
{
    internal const int ProjectileType = 233;
    private bool exploded;

    protected override void Update()
    {
        if (theMovingWay != (int)BulletMoveWay.Throw) base.Update();
    }

    protected override void FixedUpdate()
    {
        if (IsDestructionRequested || GameAPP.theGameStatus != 0) return;
        if (theMovingWay == (int)BulletMoveWay.Throw) JumpUpdate();
        base.FixedUpdate();
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (theMovingWay != (int)BulletMoveWay.Throw) base.OnTriggerEnter2D(collision);
    }

    protected override bool Blocked(Plant plant)
    {
        return FindBlockingUmbrella(plant) != null;
    }

    public void CursePlant(Plant plant)
    {
        if (plant != null)
            EffectManager.SetEffect(plant, EffectType.Curse, Lawnf.TravelDebuff(TravelDebuff.恶意过载) ? 20f : 10f);
    }

    protected override void HitPlant(GameObject plant)
    {
        if (exploded || IsDestructionRequested) return;
        Plant target = plant != null ? plant.GetComponent<Plant>() : null;
        Plant umbrella = FindBlockingUmbrella(target);
        if (umbrella != null)
        {
            CursePlant(umbrella);
            Die();
            return;
        }
        Detonate(target != null ? target.thePlantRow : theBulletRow, target);
    }

    protected override void HitZombie(GameObject zombie)
    {
        Zombie target = zombie != null ? zombie.GetComponent<Zombie>() : null;
        Detonate(target != null ? target.theZombieRow : theBulletRow);
    }

    public override void HitLand() => Detonate(theBulletRow);

    private Plant FindBlockingUmbrella(Plant target)
    {
        if (target == null || Lawnf.TravelDebuff(TravelDebuff.血肉戏法)) return null;
        foreach (Plant plant in Lawnf.Get3x3Plants(target.thePlantColumn, target.thePlantRow))
            if (plant != null && plant.thePlantHealth > 0 && TypeMgr.UmbrellaPlants((MixData.PlantType)plant.thePlantType)
                && plant.TryGetComponent<Animator>(out var animator) && animator.speed > 0f)
                return plant;
        return null;
    }

    private void Detonate(int row, Plant target = null)
    {
        if (exploded || IsDestructionRequested) return;
        exploded = true;

        Board owner = Board.Instance;
        Vector2 position = transform.position;
        if (target != null && owner != null && isZombieBullet && CreateZombie.Instance != null
            && Lawnf.TravelDebuff(TravelDebuff.血肉戏法))
        {
            GameObject replacement = CreateZombie.Instance.SpawnCombatZombie(row, 253, position.x, false);
            if (replacement != null && replacement.TryGetComponent<Zombie>(out var spawned))
                owner.SetHealthInTravel(spawned);
        }

        Explode(owner, position, row, !isZombieBullet, Damage, Damage, DamageType.Curse, CursePlant);
        Die();
    }

    internal static void Explode(Board owner, Vector2 position, int row, bool mindControlled,
        int plantDamage, int zombieDamage, DamageType damageType, Action<Plant> curse)
    {
        if (owner == null || owner != Board.Instance) return;
        GameAPP.PlaySound(43, 0.5f, 1f);
        ScreenShake.TriggerShake();
        ParticleManager.Instance?.SetParticle(ParticleType.BombJackbox, position, row);

        bool protectCoveredPlants = damageType == DamageType.JackboxExplode
            && AdvantureData.GetResult((int)AdvantureLevel.NightPool6, (int)MissionResult.First);
        if (protectCoveredPlants) plantDamage = Mathf.Min(plantDamage, 5000);
        if (Lawnf.TravelAdvanced(AdvBuff.Shooting_爆炸保护)) plantDamage = Mathf.Min(plantDamage, 1000);

        int mask = LayerMask.GetMask("Plant", "TorchWood", "Zombie", "MindControlledZombie");
        var hit = new HashSet<Component>();
        foreach (Collider2D contact in Physics2D.OverlapCircleAll(position, 2f, mask))
        {
            if (!mindControlled && contact.TryGetComponent<Plant>(out var plant) && plant.board == owner
                && plant.thePlantHealth > 0 && Mathf.Abs(plant.thePlantRow - row) <= 1
                && !TypeMgr.IsCaltrop(plant.thePlantType) && hit.Add(plant))
            {
                bool covered = HasPumpkin(owner, plant);
                if (protectCoveredPlants && covered) continue;
                if (!plant.isFly && !covered) curse(plant);
                plant.TakeDamage(plantDamage, (int)damageType);
                plant.FlashOnce();
            }

            if (BulletHitFilter.TryResolveZombie(contact, out var zombie) && zombie.board == owner
                && zombie.theHealth > 0f && zombie.theStatus != (int)ZombieStatus.Dying
                && zombie.isMindControlled != mindControlled && Mathf.Abs(zombie.theZombieRow - row) <= 1
                && hit.Add(zombie))
                zombie.TakeDamage((int)damageType, zombieDamage);
        }
    }

    private static bool HasPumpkin(Board owner, Plant plant)
    {
        BoardGrid tile = owner.gridSystem?.GetGrid(plant.thePlantColumn, plant.thePlantRow);
        if (tile == null || plant.isPumpkin) return false;
        foreach (Plant candidate in tile.plants)
            if (candidate != null && candidate.isPumpkin && candidate.thePlantHealth > 0) return true;
        return false;
    }
}
