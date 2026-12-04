using System.Collections.Generic;
using UnityEngine;

public class CaltropPot : Pot
{
    private readonly HashSet<Zombie> contacts = new HashSet<Zombie>();

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;
        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown > 0f) return;
        thePlantAttackCountDown = thePlantAttackInterval + Random.Range(-0.1f, 0.1f);
        GetContacts();
        if (contacts.Count != 0) anim.SetTrigger("attack");
    }

    private void GetContacts()
    {
        contacts.Clear();
        Vector2 center = shadow.transform.position + Vector3.up * 0.5f;
        foreach (var hit in Physics2D.OverlapBoxAll(center, Vector2.one, 0f, zombieLayer))
            if (BulletHitFilter.TryResolveZombie(hit, out var target) && target.theZombieRow == thePlantRow
                && SearchUniqueZombie(target)) contacts.Add(target);
    }

    private void OnTriggerEnter2D(Collider2D hit)
    {
        if (BulletHitFilter.TryResolveZombie(hit, out var target) && target.theZombieRow == thePlantRow
            && !target.isMindControlled && target.theStatus != 1 && TypeMgr.IsDriverZombie((ZombieType)target.theZombieType))
            anim.SetTrigger("attack");
    }

    private bool HasProtectingNut()
    {
        foreach (Plant plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
            if (plant != null && plant.thePlantType == 931) return true;
        return false;
    }

    public override void Crashed()
    {
        if (!HasProtectingNut()) base.Crashed();
    }

    public void AnimAttack()
    {
        GetContacts();
        bool hit = false;
        bool destroyed = false;
        foreach (Zombie target in contacts)
        {
            if (target == null) continue;
            if (TypeMgr.IsDriverZombie((ZombieType)target.theZombieType))
            {
                target.SendMessage("KillByCaltrop", SendMessageOptions.DontRequireReceiver);
                GameAPP.PlaySound(77);
                if (!destroyed && !HasProtectingNut() && !this.TryProtectByCaltropPumpkin(target))
                {
                    destroyed = true;
                    Die();
                }
            }
            if (target != null && target.theStatus != 1)
            {
                target.TakeSourcedDamage(DamageType.MaxDamage, attackDamage, (MixData.PlantType)thePlantType);
                hit = true;
            }
        }
        if (hit) GameAPP.PlaySound(Random.Range(0, 3));
    }
}
