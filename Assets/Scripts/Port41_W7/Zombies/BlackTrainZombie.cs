using System.Collections.Generic;
using UnityEngine;

public class BlackTrainZombie : Zombie
{
    public List<Transform> pos;
    [SerializeField] private List<Transform> changeSprites = new List<Transform>();

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = 0.1f;
    }

    protected override void Start()
    {
        base.Start();
        if (Lawnf.TravelDebuff(33)) this.GetExtraState().uniqueSpeed = 2.5f;
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || theSpeed == 0f) return;

        attributeCountDown -= Time.deltaTime;
        if (attributeCountDown <= 0f) AttributeEvent();
        if (theHealth <= 0f)
        {
            Die();
            return;
        }

        UnitVisualEffectBridge.GetOrAdd(gameObject).SetPlaybackSpeed(theSpeed);
    }

    public virtual void AttributeEvent()
    {
        if (theStatus == 1) return;
        attributeCountDown = 0.1f;
        BodyTakeDamage(Lawnf.MultiplyPercent(theMaxHealth, 1f));
        UpdateHealthText();
        var state = this.GetExtraState();
        if (state.uniqueSpeed > 1f) state.uniqueSpeed -= 0.05f;
        if (Column <= 4) theHealth = 0f;
    }
    public override void Buttered(float time = 4f, bool sprite = true)
    {
        if (!Lawnf.TravelDebuff(32)) base.Buttered(time, sprite);
    }

    public virtual void Buttered()
    {
        Buttered(4f, true);
    }

    public override void KnockBack(float distance = 1f, int reason = 0)
    {
        // PC Black Train is immune to displacement through the regular knockback entry point.
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        // PC suppresses the ordinary contact attack for this unit.
    }

    public override void Die(int reason = 0) => base.Die(reason == 1 ? 1 : 2);

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        foreach (var sprites in changeSprites)
        {
            if (sprites != null) Lawnf.ChangeSprite(theHealth, theMaxHealth, sprites.gameObject);
        }
    }

    protected override void DieEvent()
    {
        GameAPP.PlaySound(43, 0.5f, 1f);
        Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
        ParticleManager.Instance?.SetParticle(54, origin + Vector3.up * 0.5f, theZombieRow);

        if (pos == null || board == null || CreateZombie.Instance == null) return;
        foreach (var anchor in pos)
        {
            if (anchor == null) continue;
            var cargo = CreateZombie.Instance.SpawnCombatZombie(theZombieRow,
                (int)ZombieType.GatlingBlackFootball, anchor.position.x, isMindControlled);
            if (cargo != null && cargo.TryGetComponent<Zombie>(out var zombie))
                board.SetHealthInTravel(zombie);
        }
    }

    public override void SetFreeze(float time)
    {
        if (!Lawnf.TravelDebuff(32)) base.SetFreeze(time);
    }
}
