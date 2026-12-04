using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Swordshroom : Shooter
{
    public SortingGroup p1;
    public SortingGroup p2;

    private const float ColumnWidth = 1.35f;
    private const float SwingHeight = 3f;

    public virtual float AttackRange { get; set; } = 2f;

    protected override void Awake()
    {
        if (transform.Find("Shadow") == null)
        {
            var anchor = new GameObject("Shadow");
            anchor.transform.SetParent(transform, false);
        }
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        if (thePlantAttackInterval <= 0f)
            thePlantAttackInterval = 1.5f;

        string layer = $"particle{board?.VisualRow(thePlantRow) ?? thePlantRow}";
        if (p1 != null) p1.sortingLayerName = layer;
        if (p2 != null) p2.sortingLayerName = layer;
        anim?.SetTrigger("shoot2");
    }

    protected bool CanSwing => board != null && GameAPP.theGameStatus == 0 && this.IsPlantActive();

    protected override GameObject FireShot()
    {
        Shoot1();
        return null;
    }

    public virtual void AttackZombie()
    {
        Shoot1();
    }

    public virtual void BigAttackZombie()
    {
        Shoot2();
    }

    public virtual void AttackZombie(Zombie zombie)
    {
        if (zombie != null)
            zombie.TakeSourcedDamage(DamageType.NormalAll, attackDamage, (MixData.PlantType)thePlantType);
    }

    public virtual void BigAttackZombie(Zombie zombie)
    {
        if (CanSwing && zombie != null)
            zombie.TakeSourcedDamage(DamageType.NormalAll, attackDamage * 15, (MixData.PlantType)thePlantType);
    }

    public new virtual void Shoot1()
    {
        if (!CanSwing) return;
        Swing(AttackRange, zombie =>
        {
            float armor = zombie.theArmor;
            zombie.theArmor = armor * .5f;
            try
            {
                AttackZombie(zombie);
            }
            finally
            {
                zombie.theArmor = armor;
            }
        });
    }

    public new virtual void Shoot2()
    {
        if (!CanSwing) return;
        Swing(AttackRange + 1f, BigAttackZombie);
        anim?.ResetTrigger("shoot");
    }

    protected override GameObject SearchZombie()
    {
        if (board == null) return null;
        foreach (var zombie in QueryTargets(AttackRange))
            return zombie.gameObject;
        return null;
    }

    private void Swing(float range, System.Action<Zombie> strike)
    {
        bool hit = false;
        foreach (var zombie in QueryTargets(range))
        {
            strike(zombie);
            hit = true;
        }
        if (hit)
            GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }

    private IEnumerable<Zombie> QueryTargets(float range)
    {
        Vector2 origin = shadow != null ? shadow.transform.position : transform.position;
        float length = range * ColumnWidth;
        var hits = Lawnf.GetBoxCollidersFromOrigin(origin + Vector2.right * (length * 0.5f),
            new Vector2(length, SwingHeight), zombieLayer);
        var seen = new HashSet<Zombie>();
        foreach (Collider2D hit in hits)
        {
            if (BulletHitFilter.TryResolveZombie(hit, out var zombie)
                && zombie.board == board && zombie.theZombieRow == thePlantRow && zombie.theHealth > 0
                && !zombie.isMindControlled && !zombie.IsAwaitingVisibleEntrance
                && Lawnf.InPcLandStatus(zombie.theStatus) && seen.Add(zombie))
                yield return zombie;
        }
    }
}
