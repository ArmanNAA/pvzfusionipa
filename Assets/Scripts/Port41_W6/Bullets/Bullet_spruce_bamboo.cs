using UnityEngine;

public class Bullet_spruce_bamboo : Bullet_spruce
{
    protected override void HitZombie(GameObject zombie)
    {
        base.HitZombie(zombie);
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target)
            && parentPlant != null && parentPlant.TryGetComponent<BambooSpruce>(out var bamboo))
        {
            bamboo.CrashWithZombie(target);
        }
    }
}
