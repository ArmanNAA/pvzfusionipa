using System.Collections.Generic;
using UnityEngine;

public class GoldIceShroom : IceShroom
{
    protected override void Explode() => board.boardAction.CreateFreeze(shadow.transform.position, 4f);

    public override bool SuperSkill()
    {
        if (board == null || attributeCountdown > 0f) return false;
        CreateParticle.SetParticle(69, shadow.transform.position + Vector3.up * 0.75f, thePlantRow);
        Recover(thePlantMaxHealth);
        GameAPP.PlaySound(66);
        anim.SetTrigger("super");
        this.SetAttributeCountdown(2f);
        return true;
    }

    public void AnimSuperShoot()
    {
        Vector2 position = shadow.transform.position + Vector3.up * 0.5f;
        ParticleManager.Instance?.SetParticle(85, position);
        GameAPP.PlaySound(67);
        var seen = new HashSet<Zombie>();
        foreach (var hit in Physics2D.OverlapCircleAll(position, 3f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target) || Mathf.Abs(target.theZombieRow - thePlantRow) > 2
                || !Lawnf.InPcLandStatus(target.theStatus) || target.isMindControlled || !seen.Add(target)) continue;
            target.ReduceFreezeResistance(100);
            target.TakeSourcedDamage(DamageType.MaxDamage, attackDamage, (MixData.PlantType)thePlantType);
            target.AddfreezeLevel(25);
            ParticleManager.Instance?.SetParticle(85, hit.bounds.center, target.theZombieRow);
        }
    }
}
