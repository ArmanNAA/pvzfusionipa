using System.Collections.Generic;
using UnityEngine;

public class CactusSquash : Squash
{
    private int shootRound;
    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
    }

    protected override void AttackZombie()
    {
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 1800);
        var hit = new HashSet<Zombie>();
        foreach (var col in Physics2D.OverlapBoxAll(transform.position, new Vector2(1.5f, 3f), 0f))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && Lawnf.InLandStatus(z) && hit.Add(z))
                z.TakeDamage(11, dmg);
        }
        if (hit.Count >= 5) AdvantureMission.TryAddCount(AdvantureLevel.Pool2);
        AnimShoot();
        GameAPP.PlaySound(74, 0.5f, 1f);
        ScreenShake.TriggerShake(0.08f);
    }
    public virtual void UpdateZombieList()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        foreach (var col in Physics2D.OverlapBoxAll(transform.position, new Vector2(2.5f, 3f), 0f))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && Lawnf.ThrowLandStatus(z))
            {
                z.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 40));
            }
        }
    }

    public virtual void AnimShoot()
    {
        if (board == null) return;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 45);
        for (int i = 0; i < 8; i++)
        {
            float ang = i * 45f;
            Vector2 dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
            var go = Port41BulletHelper.SpawnDirectionalBullet(transform.position.x, transform.position.y + 0.3f, thePlantRow, dir, 37, dmg, 8f, false);
            if (go != null && go.TryGetComponent<Bullet>(out var b)) b.transform.rotation = Quaternion.Euler(0f, 0f, ang);
        }
        shootRound++;
    }
}
