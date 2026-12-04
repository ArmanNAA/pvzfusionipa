using System.Collections.Generic;
using UnityEngine;

public class Bullet_magicTrack_hypno : Bullet_magicTrack
{
    public List<ParticleSystem> trails = new List<ParticleSystem>();

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || trails == null) return;

        float angle = -transform.eulerAngles.z * Mathf.Deg2Rad;
        foreach (var trail in trails)
        {
            if (trail == null) continue;
            var main = trail.main;
            main.startRotation = angle;
        }
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
        {
            target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
            GameAPP.PlaySound(80, 0.5f, 1f);
        }
        Die();
    }
}
