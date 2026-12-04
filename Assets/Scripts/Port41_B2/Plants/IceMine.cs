using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IceMine : PotatoMine
{

    protected override void Awake()
    {
        base.Awake();
        this.SetPlantStatus(PlantStatus.Potato_waiting);
    }

    protected override void Start()
    {
        base.Start();
        anim.Play("Unearthed");
    }

    protected override void UpdateMine() { }

    public override void AttributeEvent()
    {
        if (board == null || this.GetPlantStatus() != PlantStatus.Potato_waiting) return;
        this.SetPlantStatus(PlantStatus.Potato_rising);
        isAshy = true;
        GameAPP.PlaySound(48);
        anim.SetTrigger("rise");
        StartCoroutine(Rise());
    }

    private IEnumerator Rise()
    {
        yield return new WaitForSeconds(0.5f);
        isAready = true;
        this.SetPlantStatus(PlantStatus.Default);
        StartCoroutine(Freeze());
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (exploded || this.GetPlantStatus() != PlantStatus.Default || !isAready || board == null
            || !BulletHitFilter.TryResolveZombie(collision, out var target) || target.theZombieRow != thePlantRow
            || !PotatoSearchZombie(target)) return;
        Explode();
    }

    public override void Crashed()
    {
        if (TravelRoguePlant.HasCrushProtection(this) || this.TryProtectByCaltropPumpkin(currentCrashAttacker)) return;
        if (!OnCrash()) base.Crashed();
    }

    public override bool OnCrash()
    {
        if (!isAready) return false;
        Explode();
        return true;
    }

    protected override void Explode()
    {
        if (exploded || board == null) return;
        exploded = true;
        Vector2 origin = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        board.StartCoroutine(FreezeRoutine(board, thePlantColumn, thePlantRow, origin + Vector2.up * 0.5f, zombieLayer, attackDamage, thePlantType));
        Die();
        AoeDamage.SmallBombPotato(origin, 1f, zombieLayer, thePlantRow, attackDamage, thePlantType);
        ParticleManager.Instance?.SetParticle(149, origin);
        GameAPP.PlaySound(47);
        ScreenShake.TriggerShake(0.15f);
    }

    private IEnumerator Freeze()
    {
        if (board == null) yield break;
        Vector2 origin = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        yield return FreezeRoutine(board, thePlantColumn, thePlantRow, origin + Vector2.up * 0.5f, zombieLayer, attackDamage, thePlantType);
    }

    private static IEnumerator FreezeRoutine(Board targetBoard, int startCol, int startRow, Vector2 startOrigin, LayerMask layer, int atkDmg, int plantType)
    {
        if (targetBoard == null) yield break;
        var seen = new HashSet<Zombie>();
        var queue = new Queue<Zombie>();
        FreezeNeighbors(startCol, startRow, startOrigin, seen, queue, layer, atkDmg, plantType);
        while (queue.Count > 0 && targetBoard != null)
        {
            yield return new WaitForSeconds(0.15f);
            if (targetBoard == null) yield break;
            int count = queue.Count;
            while (count-- > 0)
            {
                Zombie frozen = queue.Dequeue();
                if (frozen == null) continue;
                FreezeNeighbors(frozen.Column, frozen.theZombieRow, frozen.Position + Vector2.up * 0.5f, seen, queue, layer, atkDmg, plantType);
            }
        }
    }

    private static void FreezeNeighbors(int column, int row, Vector2 origin, HashSet<Zombie> seen, Queue<Zombie> queue, LayerMask layer, int atkDmg, int plantType)
    {
        ParticleManager.Instance?.SetParticle(85, origin, row);
        foreach (var hit in Physics2D.OverlapCircleAll(origin, 2f, layer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target) || !Lawnf.InPcLandStatus(target.theStatus)
                || target.isMindControlled || Mathf.Abs(target.Column - column) > 1 || Mathf.Abs(target.theZombieRow - row) > 1
                || !seen.Add(target)) continue;
            target.SetFreeze(4f);
            target.TakeSourcedDamage(DamageType.IceAll, atkDmg / 3, (MixData.PlantType)plantType);
            queue.Enqueue(target);
        }
    }
}
