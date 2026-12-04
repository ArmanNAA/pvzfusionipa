using UnityEngine;

public class Bullet_iceBlock_big : Bullet_iceBlock
{
    protected override void HitZombie(GameObject contact)
    {
        if (IsDestructionRequested || contact == null || !contact.TryGetComponent<Zombie>(out var target)) return;

        ResolveIceBlockHit(target, DamageType.IceAll);
    }
}
