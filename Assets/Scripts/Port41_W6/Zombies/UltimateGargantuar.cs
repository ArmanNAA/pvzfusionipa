using System.Collections.Generic;
using UnityEngine;

public class UltimateGargantuar : SuperGargantuar
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public override void SetImps()
    {
        if (CreateZombie.Instance == null || Board.Instance == null) return;
        int impCount = Lawnf.TravelAdvanced(0x2EF9) ? 3 : 2;
        for (int i = 0; i < impCount; i++)
        {
            int r = Random.Range(0, Mathf.Max(1, Board.Instance.roadNum));
            int zType = Lawnf.TravelAdvanced(19) && Random.Range(0, 4) == 0 ? 44 : 213;
            Vector3 p = transform.position + new Vector3(Random.Range(-1f, 0.5f), 0f, 0f);
            if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, p, r);
            GameObject go = isMindControlled
                ? CreateZombie.Instance.SetZombieWithMindControl(0, r, zType, p.x, false)
                : CreateZombie.Instance.SetZombie(0, r, zType, p.x, false);
            if (go != null && go.TryGetComponent<Zombie>(out var iz))
            {
                Board.Instance.SetHealthInTravel(iz);
                Lawnf.SetZombieHealth(iz, 1.5f);
            }
        }
    }

    protected override void Start()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        base.Start();
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z != null && z.theStatus != 1 && !z.isMindControlled)
                z.ModifyArmor(ArmorBonus.UltimateGargantuar, 500f);
        }
    }

    public virtual Zombie AnimThrow()
    {
        if (this == null) return default;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        SetImps();
        return null;
    }

    protected override void DieEvent()
    {
        bool anotherAlive = false;
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z is UltimateGargantuar ug && ug != this && ug.theStatus != 1 && !ug.isMindControlled)
            {
                anotherAlive = true;
                break;
            }
        }
        if (!anotherAlive)
        {
            foreach (var z in Lawnf.GetAllZombies(board))
            {
                if (z != null && z.theStatus != 1)
                    z.ModifyArmor(ArmorBonus.UltimateGargantuar, 0f);
            }
        }
        if (!isMindControlled && Lawnf.TravelDebuff(3001) && CreateZombie.Instance != null && Board.Instance != null)
        {
            var bossGo = CreateZombie.Instance.SetZombie(0, 44, 0f, false);
            if (bossGo != null && bossGo.TryGetComponent<Zombie>(out var boss))
            {
                boss.theHealth = 450000;
                boss.theMaxHealth = 450000;
                boss.InitHealth();
            }
        }
    }

    public override void AnimCrash()
    {
        base.AnimCrash();
        if (!isMindControlled || board == null || !board.boardTag.isTowerDefense || theAttackDamage <= 0)
            return;

        Vector3 center = shoot != null ? shoot.position : transform.position;
        int damage = Mathf.Max(1, theAttackDamage * level / 5);
        foreach (var c in Physics2D.OverlapCircleAll(center, theAttackDamage * 0.5f))
        {
            if (c != null && c.TryGetComponent<Zombie>(out var z) && !z.isMindControlled && Lawnf.InLandStatus(z))
                z.TakeDamage(0, damage);
        }
    }
}
