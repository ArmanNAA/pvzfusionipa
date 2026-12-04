using System.Collections.Generic;
using UnityEngine;

public class ElephantZombie_c : ElephantZombie_a
{
    [UnityEngine.Scripting.Preserve]
    protected override void PlayEatSound2()
    {
        base.PlayEatSound2();
        if (theStatus != 1)
            AdvanceSpecialBite();
    }

    public override void KnockOthers()
    {
        if (InOrdinaryBite) return;
        base.KnockOthers();
        var hitZombies = new HashSet<Zombie>();
        var hitPlants = new HashSet<Plant>();
        int mask = LayerMask.GetMask("Zombie") | plantLayer.value;
        Vector2 origin = shoot != null ? (Vector2)shoot.position : Position;
        foreach (var contact in Physics2D.OverlapCircleAll(origin, 2f, mask))
        {
            if (BulletHitFilter.TryResolveZombie(contact, out var target) && target != this &&
                Mathf.Abs(target.theZombieRow - theZombieRow) <= 1 &&
                Lawnf.InPcLandStatus(target.theStatus) && hitZombies.Add(target))
            {
                target.TakeDamage((int)DamageType.NormalAll, theAttackDamage);
                continue;
            }

            if (contact.TryGetComponent<Plant>(out var plant) &&
                Mathf.Abs(plant.thePlantRow - theZombieRow) <= 1 &&
                !plant.isFly && (plant.isPumpkin || plant.GetProtectingPumpkin() == null) && hitPlants.Add(plant))
            {
                plant.TakeDamage(theAttackDamage / 3);
                plant.FlashOnce();
            }
        }
    }
}
