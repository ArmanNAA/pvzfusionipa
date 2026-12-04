using System;
using System.Collections.Generic;
using UnityEngine;

public class BigWallNut : Plant
{
    public bool ulti;
    public bool jala;
    public Action<Zombie> onCrash;
    public int dmg
    {
        get => attackDamage;
        set => this.SetResolvedAttackDamage(value);
    }

    private readonly Dictionary<Zombie, float> lastContact = new Dictionary<Zombie, float>();

    protected override void Awake()
    {
        base.Awake();
        this.SetPlantStatus(PlantStatus.BigSunNut_round);
    }

    protected override void Start()
    {
        GameAPP.PlaySound(53);
        anim.Play("Round");
    }

    protected override void FixedUpdate()
    {
        if (board == null || board.columnNum <= 0) return;
        float last = board.SceneLayout?.WorldX(board.columnNum - 1) ?? Lawnf.GetBoxXFromColumn(board.columnNum - 1);
        if (shadow.transform.position.x > last + 3.35f) Die();
    }

    protected override void Update()
    {
        if (GameAPP.theGameStatus == 0) UpdateAttributeCountdown(Time.deltaTime);
    }

    private bool CanRollOver(Collider2D hit, out Zombie target)
    {
        if (!BulletHitFilter.TryResolveZombie(hit, out target) || target.theZombieRow != thePlantRow ||
            target.isMindControlled || target.beforeDying || target.IsAwaitingVisibleEntrance ||
            this.GetPlantStatus() != PlantStatus.BigSunNut_round) return false;
        if (target.theStatus is 1 or 10 or 12 or 20 or 21 or 22 or 23 or 24 or 44) return false;
        if (target.theZombieType is 44 or 46 or 231 or 260 or 261 or 339) return false;
        return target is not UltimateSnowZombie snow || !snow.boss;
    }

    private void OnTriggerEnter2D(Collider2D hit)
    {
        if (!CanRollOver(hit, out var target) || lastContact.ContainsKey(target)) return;
        lastContact[target] = float.NegativeInfinity;
        if (ulti && !jala)
            CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.SmallSun, 0, shadow.transform.position + Vector3.up * 0.5f);
        GameAPP.PlaySound(UnityEngine.Random.Range(54, 56));
        ScreenShake.TriggerShake(0.02f);
    }

    private void OnTriggerStay2D(Collider2D hit)
    {
        if (GameAPP.theGameStatus != 0 || !CanRollOver(hit, out var target)) return;
        if (lastContact.TryGetValue(target, out float tick) && tick == Time.fixedTime) return;
        lastContact[target] = Time.fixedTime;
        if (ulti)
        {
            float distance = Mathf.Abs(anim.deltaPosition.x) * (jala ? 4f : 2f) * Time.deltaTime / Time.fixedDeltaTime;
            if (distance > 0f) target.KnockBack(distance);
        }
        int damage = dmg;
        if (jala && target.HasBuff(EffectType.Jala)) damage *= 2;
        target.TakeSourcedDamage(DamageType.MaxDamage, damage, (MixData.PlantType)thePlantType);
        onCrash?.Invoke(target);
    }

    public override void Crashed() { }
    public override void TakeDamage(int damage) { }
}
