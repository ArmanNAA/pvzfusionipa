using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UltimateHolyStar : StarFruit
{
    public GameObject starWeapon;
    private int hitCount;

    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 3f;
    }

    protected override void Start()
    {
        base.Start();
        thePlantAttackCountDown += 2f;
    }

    protected override int GetBulletType() => 249;
    protected override bool Shootable() => true;

    public override void AttributeEvent()
    {
        this.SetAttributeCountdown(6f);
        anim?.SetTrigger("skill");
        this.SetPlantStatus(PlantStatus.Raised);
        hitCount = 0;
    }

    protected override void OnFixedUpdate()
    {
        if (this.GetPlantStatus() != PlantStatus.Raised || starWeapon == null) return;
        Vector2 pos = starWeapon.transform.position;
        int damage = (int)(attackDamage * .3f);
        var targets = Strike(pos, 1f, damage, true);
        if (targets == 0) return;
        HitAward(pos);
        hitCount++;
    }

    public void AnimExplode()
    {
        if (starWeapon == null || board == null) return;
        Vector2 pos = starWeapon.transform.position;
        ParticleManager.Instance?.SetParticle(131, pos, thePlantRow);
        GameAPP.PlaySound(40);
        Strike(pos, 2f, (int)(attackDamage * .3f) * hitCount, false);
        this.SetPlantStatus(PlantStatus.Default);
    }

    private int Strike(Vector2 pos, float radius, int damage, bool push)
    {
        var targets = new HashSet<Zombie>();
        foreach (var hit in Physics2D.OverlapCircleAll(pos, radius, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target) || target.isMindControlled
                || !Lawnf.InPcLandStatus(target.theStatus) || !targets.Add(target)) continue;
            target.TakeSourcedDamage(DamageType.MaxDamage, damage, (MixData.PlantType)thePlantType);
            if (push) target.KnockBack(Time.fixedDeltaTime, 1);
        }
        return targets.Count;
    }

    public void HitAward(Vector2 pos) => StartCoroutine(Scatter(pos));

    private IEnumerator Scatter(Vector2 pos)
    {
        yield return null;
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0) yield break;
        for (int i = 0; i < 5; i++)
        {
            Quaternion angle = Quaternion.Euler(0f, 0f, 72f * i);
            Vector2 direction = angle * Vector3.right;
            GameObject shot = SetBullet(pos, direction, GetBulletType(), attackDamage);
            if (shot != null) shot.transform.rotation = angle;
        }
    }
}
