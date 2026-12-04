using System.Collections.Generic;
using UnityEngine;

public class DeathMine : PotatoMine
{
    protected override void Start()
    {
        base.Start();
        this.SetAttributeCountdown(30f);
        anim?.Play("in");
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (!isAready || board == null) return;
        board.boardAction.SetDoom(thePlantColumn, thePlantRow, false, damage: attackDamage, fromType: thePlantType);
        board.boardAction.CreateFireLine(thePlantRow, damage: attackDamage, fromType: thePlantType);
        var plants = Lawnf.Get3x3Plants(thePlantColumn, thePlantRow);
        plants.RemoveAll(p => p == null || p.isFly || p.isPot || p.isLily || TypeMgr.DoubleBoxPlants(p.thePlantType)
            || p.thePlantType is 254 or 956 or 983);
        DeathChomper.KillPlants(plants);
        SetVo(this, (transform.Find("Shoot") ?? shadow.transform).position);
    }

    protected override void Explode()
    {
        if (exploded || board == null) return;
        exploded = true;
        Die();
        ParticleManager.Instance?.SetParticle(141, shadow.transform.position);
        GameAPP.PlaySound(47);
        ScreenShake.TriggerShake(0.15f);
    }

    internal static void SetVo(Plant plant, Vector2 center)
    {
        if (plant == null || plant.board == null || plant.board.createZombie == null) return;

        Zombie source = null;
        foreach (Collider2D contact in Physics2D.OverlapCircleAll(center, 1f, plant.zombieLayer))
        {
            if (contact == null || !contact.TryGetComponent<Zombie>(out var candidate)
                || candidate.theZombieType == (int)ZombieType.VoodooDollZombie
                || candidate.theZombieRow != plant.thePlantRow)
                continue;

            if (source == null || candidate.CurrentAllHealth > source.CurrentAllHealth)
                source = candidate;
        }
        if (source == null) return;

        var spawned = plant.board.createZombie.SpawnCombatZombie(plant.thePlantRow,
            (int)ZombieType.VoodooDollZombie, plant.transform.position.x, false);
        if (spawned != null && spawned.TryGetComponent<VoodooDollZombie>(out var doll))
            doll.BindTarget(source);
    }
}
