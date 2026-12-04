using System.Collections.Generic;
using UnityEngine;

public class BlackElephantZombie : ElephantZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
    }

    public override void KnockOthers()
    {
        Vector2 origin = shadow != null ? shadow.transform.position : transform.position;
        var displaced = new HashSet<Zombie>();
        foreach (var contact in Physics2D.OverlapCircleAll(origin, 1.5f, LayerMask.GetMask("Zombie")))
        {
            if (BulletHitFilter.TryResolveZombie(contact, out var target) && target != this &&
                target.theZombieRow == theZombieRow && target.theHealth > 0 &&
                Lawnf.InPcLandStatus(target.theStatus) &&
                !TypeMgr.IsGargantuar(target.theZombieType) && displaced.Add(target))
                target.RealKnockBack(-1f);
        }
    }

    public override void SetMindControl(bool mustControl = false) { }

    public override void SetMindControl(int controlLevel) { }

    protected override void Start()
    {
        base.Start();
        if (Lawnf.TravelDebuff(30) && CreateZombie.Instance != null && Board.Instance != null)
        {
            var go = CreateZombie.Instance.SpawnCombatZombie(theZombieRow, 0, transform.position.x + 0.5f, isMindControlled);
            if (go != null && go.TryGetComponent<Zombie>(out var z)) Board.Instance.SetHealthInTravel(z);
        }
        if (Lawnf.TravelDebuff(31))
        {
            foreach (var z in Lawnf.GetAllZombies(board))
                if (z != null && TypeMgr.IsLeaderZombie(z.theZombieType)) z.Recover(500f);
        }
    }

    protected override void PlayEatSound2()
    {
        base.PlayEatSound2();
        if (attributeCount++ == 10)
        {
            anim?.SetTrigger("attack2");
            attributeCount = 0;
        }
    }

    protected override void DieEvent()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        GameAPP.PlaySound(43, 0.5f, 1f);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, theZombieRow);
    }
}
