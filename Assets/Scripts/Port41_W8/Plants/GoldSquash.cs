using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GoldSquash : Squash
{
    private bool isShadowClone;
    private bool summoning;
    private readonly List<GoldSquash> shadowClones = new List<GoldSquash>();
    protected float _portProduceTimer;

    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        if (thePlantProduceInterval <= 0f) thePlantProduceInterval = 18f;
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        _portProduceTimer += Time.deltaTime;
        float pInterval = thePlantProduceInterval > 0f ? thePlantProduceInterval : 18f;
        if (_portProduceTimer >= pInterval)
        {
            _portProduceTimer = 0f;
            { if (board != null && CreateCoin.Instance != null) { CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0, transform.position); GameAPP.PlaySound(57, 0.4f, 1f); } }
        }
    }

    public virtual void AnimFinishSuper()
    {
        summoning = false;
        if (isShadowClone) Die();
    }
    public virtual void AnimShadowReady()
    {
        if (this == null) return;
        var t = GetRandomTarget();
        CreateParticle.SetParticle(1, t != null ? t.transform.position : transform.position, thePlantRow);
    }
    public virtual void AnimSuperShoot()
    {
        if (summoning || board == null) return;
        summoning = true;
        foreach (var z in Lawnf.GetZombiesByRow(thePlantRow))
        {
            if (z != null && Lawnf.InLandStatus(z))
            {
                z.TakeDamage(11, Port41ContentBootstrap.GetPlantAttackDamage(this, 1800));
            }
        }
        if (CreateCoin.Instance != null)
            CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 2, 0, transform.position);
        if (anim != null) anim.Play("super");
    }
    protected override void AttackZombie()
    {
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 1800);
        foreach (var c in Physics2D.OverlapBoxAll(transform.position, new Vector2(1.4f, 3f), 0f))
        {
            if (c != null && c.TryGetComponent<Zombie>(out var z) && Lawnf.InLandStatus(z))
                z.TakeDamage(11, dmg);
        }
        GameAPP.PlaySound(74, 0.5f, 1f);
        ScreenShake.TriggerShake(0.08f);
        if (CreateCoin.Instance != null) CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 1, 0, transform.position);
    }
    private Zombie GetRandomTarget()
    {
        var candidates = new List<Zombie>();
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z != null && z.theStatus != 1 && !z.isMindControlled && Lawnf.ThrowLandStatus(z))
                candidates.Add(z);
        }
        return candidates.Count > 0 ? candidates.GetRandom() : null;
    }
    protected override void OnUpdate()
    {
        shadowClones.RemoveAll(c => c == null);
    }
    public virtual bool SuperSkill()
    {
        if (!this.IsPlantActive() || board == null) return false;
        CreateParticle.SetParticle(69, transform.position, thePlantRow);
        GameAPP.PlaySound(66, 0.5f, 1f);
        AnimSuperShoot();
        return true;
    }
    public virtual void UpdateZombieList()
    {
        if (!this.IsPlantActive()) return;
        if (thePlantAttackCountDown <= 0f && GetRandomTarget() != null)
        {
            if (anim != null) anim.SetTrigger("jump");
        }
    }

    protected virtual void AnimMove()
    {
        Zombie z = GetRandomTarget();
        Vector3 dest = z != null ? z.transform.position + new Vector3(0f, 1.5f, 0f) : transform.position + Vector3.up * 1.5f;
        StartCoroutine(MoveToZombie(dest, 10f));
    }

    protected virtual IEnumerator MoveToZombie(Vector3 endPosition, float speed)
    {
        Vector3 startPos = transform.position;
        float duration = Mathf.Max(0.15f, Vector3.Distance(startPos, endPosition) / Mathf.Max(1f, speed));
        float elapsed = 0f;
        while (elapsed < duration)
        {
            transform.position = Vector3.Lerp(startPos, endPosition, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.position = endPosition;
        AttackZombie();
    }

    public override void Die(int reason = 0)
    {
        shadowClones.Remove(this);
        base.Die(reason);
    }
}
