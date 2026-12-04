using UnityEngine;

public class CactusFume : FumeShroom
{
    private const float FumeRange = 7f;

    private bool airOnly;

    protected override void Start()
    {
        base.Start();
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override GameObject SearchZombie()
    {
        if (board == null) return null;

        float origin = shadow != null ? shadow.transform.position.x : transform.position.x;
        float entrance = IOSDisplayAdapter.UsesLetterbox
            ? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f)
            : 9.2f;
        foreach (var target in Lawnf.GetAllZombies(board))
        {
            if (!CanFumeTarget(target)) continue;
            float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
            if (x > origin && x < origin + FumeRange && x < entrance && !target.IsAwaitingVisibleEntrance)
                return target.gameObject;
        }
        return null;
    }

    protected override GameObject FireShot()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;

        Transform nozzle = transform.Find("Shoot") ?? transform;
        var smoke = CreateParticle.SetParticle(ParticleType.Fume_cactus, nozzle.position, board.VisualRow(thePlantRow));
        if (smoke != null && smoke.transform.parent != board.transform)
            smoke.transform.SetParent(board.transform, true);

        GameAPP.PlaySound(SoundType.Fume);
        AttackZombie();
        return null;
    }

    protected virtual void Attack(Zombie zombie)
    {
        if (!CanFumeTarget(zombie)) return;
        int damage = airOnly ? attackDamage * 4 : attackDamage;
        zombie.TakeSourcedDamage(DamageType.NormalAll, damage, (MixData.PlantType)thePlantType);
    }

    protected override void AttackZombie()
    {
        if (board == null) return;

        float origin = shadow != null ? shadow.transform.position.x : transform.position.x;
        bool hit = false;
        foreach (var target in Lawnf.GetAllZombies(board))
        {
            if (!CanFumeTarget(target)) continue;
            float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
            if (x < origin || x > origin + FumeRange) continue;

            Attack(target);
            hit = true;
        }

        if (hit) GameAPP.PlaySound(Random.Range(0, 3));
    }

    public virtual void Attack() => AttackZombie();

    public override bool OnClicked(Mouse mouse)
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return false;

        airOnly = !airOnly;
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger(airOnly ? "rise" : "unrise");
        return true;
    }


    public new virtual void Shoot1() => AnimShoot();

    private bool CanFumeTarget(Zombie target)
    {
        if (target == null || target.board != board || !target.gameObject.activeInHierarchy
            || target.theZombieRow != thePlantRow || target.isMindControlled || target.theHealth <= 0f
            || target.theStatus == (int)ZombieStatus.Dying)
            return false;

        if (target.theStatus == (int)ZombieStatus.Flying) return true;
        return !airOnly && Lawnf.InPcLandStatus(target.theStatus);
    }
}
