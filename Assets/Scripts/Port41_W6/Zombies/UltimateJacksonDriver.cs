using System.Collections.Generic;
using UnityEngine;

public class UltimateJacksonDriver : JacksonDriver
{
    public Animator jackson;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        if (jackson != null)
        {
            jackson.speed = Mathf.Max(0.1f, theSpeed);
        }
    }

    public override void AddPoisonLevel()
    {
        RemoveBuff(4);
    }

    public override void KnockBack(float distance = 1f, int reason = 0) { }

    public override void SetMindControl(bool mustControl = false) { }

    public override void SetMindControl(int controlLevel) { }

    public override void SetJalaed() { }
    public override void SetPoison(float time = 10f)
    {
        RemoveBuff(4);
    }

    public override void TakeDamage(int theDamageType, int theDamage)
    {
        if (theDamage > 0 && Lawnf.TravelDebuff(TravelDebuff.白车词条))
            theDamage = Mathf.Max(1, theDamage / 2);
        TakeDamageCore(theDamageType, theDamage, damageAlreadyAdjusted: false);
    }

    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        return theDamageType == DamageType.MaxDamage ? System.Math.Min(damage, 5000L) : damage;
    }


    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) => TakeCharredDamage(damage, reportType, fix, damageType);

    protected override void Start()
    {
        base.Start();
        GameAPP.PlaySound(69, 0.5f, 1f);
        if (jackson != null) jackson.Play("drive");
    }

    protected override void DieEvent()
    {
        GameAPP.PlaySound(43, 0.5f, 1f);
        if (CreateZombie.Instance != null && Board.Instance != null)
        {
            CreateZombie.Instance.SpawnCombatZombie(theZombieRow, 201, transform.position.x - 0.5f, isMindControlled);
            CreateZombie.Instance.SpawnCombatZombie(theZombieRow, 201, transform.position.x + 0.5f, isMindControlled);
            CreateZombie.Instance.SpawnCombatZombie(theZombieRow, 207, transform.position.x, isMindControlled);
        }
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        base.BodyTakeDamage(theDamage);
        float maxHp = Mathf.Max(1f, theMaxHealth);
        if (Lawnf.ValueBetween(theHealth, 0f, maxHp * 0.67f))
        {
            for (int i = 0; i < Mathf.Min(transform.childCount, 2); i++)
            {
                var c = transform.GetChild(i);
                if (c != null && c.TryGetComponent<Renderer>(out var r) && c.name.Contains("arm"))
                    r.enabled = false;
            }
        }
        if (Lawnf.ValueBetween(theHealth, 0f, maxHp * 0.33f))
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (c != null && c.name.Contains("outer"))
                    c.gameObject.SetActive(false);
            }
        }
    }
}
