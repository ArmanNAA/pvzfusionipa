using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public class UltimateFume : IceDoomFume
{
    public ParticleSystem particle;
    public ParticleSystem particle2;
    private const PlantSpeedAdder TidalPowerSpeed = (PlantSpeedAdder)9;
    private float tidalAttackTime;
    private float tidalIdleTime;
    private float tidalSpeedBonus;

    protected void EnableParticle()
    {
        SetParticleEmission(true);
    }

    protected void DisableParticle()
    {
        SetParticleEmission(false);
    }

    private void SetParticleEmission(bool enabled)
    {
        ParticleSystem selected = starUp && particle2 != null ? particle2 : particle;
        if (selected == null) return;
        var emission = selected.emission;
        emission.enabled = enabled;
    }

    protected override GameObject FireShot()
    {
        AttackZombie();
        return null;
    }

    protected override Bullet Shoot1()
    {
        AttackZombie();
        return null;
    }

    protected void AttackZombie2()
    {
        if (Lawnf.TravelUltimate(4))
            AttackZombie();
    }

    protected void AttackZombie()
    {
        if (board == null || CreateBullet.Instance == null) return;
        AdvBuffData.菌脉相生.OnPlantAttack(this);

        Vector3 p = transform.position + Vector3.right * 0.4f;
        int dmg = attackDamage;
        var source = (MixData.PlantType)thePlantType;
        for (int i = 0; i < 3; i++)
        {
            var go = CreateBullet.Instance.SetBullet(p.x + UnityEngine.Random.Range(-0.1f, 0.2f), p.y + (i - 1) * 0.15f, thePlantRow, 24, 0);
            if (go != null && go.TryGetComponent<Bullet>(out var b))
            {
                b.theBulletDamage = dmg;
                b.fromType = source;
            }
        }
        foreach (var z in Lawnf.GetZombiesByRow(thePlantRow))
        {
            if (z != null && Lawnf.InLandStatus(z) && !z.isMindControlled)
            {
                z.AddfreezeLevel(15);
                TrySetMindControl(z);
            }
        }
        GameAPP.PlaySound(UnityEngine.Random.Range(3, 5));

        foreach (var localPlant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (localPlant is FumePot fumePot)
                fumePot.GiveBuff(source);
        }
    }

    protected override void Awake()
    {
        base.Awake();
        foreach (var sg in GetComponentsInChildren<SortingGroup>(true))
        {
            sg.sortAtRoot = true;
            sg.sortingLayerName = $"plant{Mathf.Clamp(thePlantRow, 0, 5)}";
        }
    }

    protected override void PlantShootUpdate()
    {
        UpdateTidalPower(Time.deltaTime);
        thePlantAttackCountDown -= Time.deltaTime * Mathf.Max(0.1f, thePlantSpeed);
        if (thePlantAttackCountDown >= 0f) return;

        thePlantAttackCountDown = thePlantAttackInterval;
        if (anim != null)
            anim.SetBool("shooting", SearchZombie() != null || SearchBoss() != null);
    }

    private void UpdateTidalPower(float dt)
    {
        if (!Lawnf.TravelUltimate(UltiBuff.涌潮之力))
        {
            tidalAttackTime = tidalIdleTime = 0f;
        }
        else if (anim != null && anim.speed > 0f && anim.GetBool("shooting")
            && (hoverGardenPlant == null || hoverGardenPlant.WorkRate > 0f))
        {
            tidalIdleTime = 0f;
            tidalAttackTime = Mathf.Min(10f, tidalAttackTime + dt);
        }
        else if ((tidalIdleTime += dt) >= 5f)
        {
            tidalAttackTime = tidalIdleTime = 0f;
        }

        float bonus = Mathf.Floor(tidalAttackTime) * .2f;
        if (bonus == tidalSpeedBonus) return;
        tidalSpeedBonus = bonus;
        ModifySpeed(TidalPowerSpeed, bonus);
    }

    protected override GameObject SearchZombie()
    {
        if (!starUp || particle2 == null) return base.SearchZombie();
        if (board == null) return null;

        Vector2 origin = particle2.transform.position;
        float halfAngle = particle2.shape.angle;
        const int rayCount = 10;
        for (int ray = 0; ray < rayCount; ray++)
        {
            float angle = Mathf.Lerp(-halfAngle, halfAngle, (float)ray / (rayCount - 1)) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, direction, 50f, zombieLayer))
            {
                if (hit.collider != null && hit.collider.TryGetComponent<Zombie>(out var z) && Lawnf.InLandStatus(z))
                    return z.gameObject;
            }
        }
        return null;
    }

    private void SmallDoom(Zombie z)
    {
        if (z == null) return;
        var cols = Physics2D.OverlapCircleAll(z.transform.position, 2.2f);
        foreach (var c in cols)
        {
            if (c != null && c.TryGetComponent<Zombie>(out var target) && Lawnf.InLandStatus(target) && !target.isMindControlled)
                target.TakeDamage(0, 300);
        }
        CreateParticle.SetParticle((int)ParticleType.IceDoom, z.transform.position, z.theZombieRow);
    }

    private void TrySetMindControl(Zombie zombie)
    {
        if (zombie == null || zombie.isMindControlled) return;
        if (UnityEngine.Random.value < (Lawnf.TravelAdvanced(4) ? 0.2f : 0.08f))
        {
            SmallDoom(zombie);
            GameAPP.PlaySound(30);
            if (CreateZombie.Instance != null)
                CreateZombie.Instance.SetZombieWithMindControl(zombie.GetColumn(), zombie.theZombieRow, zombie.theZombieType, zombie.transform.position.x, false);
        }
    }

    private IEnumerator StarAttack()
    {
        for (int i = 0; i < 4; i++)
        {
            AttackZombie();
            yield return new WaitForSeconds(0.2f);
        }
        GameAPP.PlaySound(40);
    }
}
