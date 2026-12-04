using UnityEngine;

public class SniperScaredy : SniperPea
{
    protected override void OnFixedUpdate()
    {
        bool scared = false;
        if (GetProtectingPumpkin()?.thePlantType != 1200)
        {
            Vector2 center = (Vector2)shadow.transform.position + Vector2.up * .5f;
            foreach (var hit in Physics2D.OverlapBoxAll(center, new Vector2(2.5f, 2.5f), 0f, zombieLayer))
            {
                if (!BulletHitFilter.TryResolveZombie(hit, out var z) || z.isMindControlled || z.beforeDying
                    || z.theHealth <= 0 || z.IsAwaitingVisibleEntrance) continue;
                scared = true;
                break;
            }
        }
        anim.SetBool("NearZombie", scared);
        if (scared) thePlantAttackInterval = 3f;
    }

    protected override Bullet Shoot1()
    {
        thePlantAttackInterval = Mathf.Max(.5f, thePlantAttackInterval - .1f);
        return base.Shoot1();
    }
}
