using System.Collections.Generic;
using UnityEngine;

public class DiamondImitater : Imitater
{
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

    public override void AnimExplode()
    {
        if (board == null || board.createPlant == null) return;
        int roll = Random.Range(0, 100);
        if (roll < 35)
        {
            var ultis = Lawnf.GetUltimatePlantTypes();
            if (ultis != null && ultis.Count > 0)
            {
                var pt = ultis[Random.Range(0, ultis.Count)];
                board.createPlant.SetPlant(thePlantColumn, thePlantRow, (int)pt, isFreeSet: true);
            }
        }
        else if (roll < 70)
        {
            board.createPlant.SetPlant(thePlantColumn, thePlantRow, 256, isFreeSet: true);
            FireBall();
        }
        else
        {
            Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, 2.5f, zombieLayer);
            foreach (var c in cols)
            {
                if (c != null && c.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !z.isMindControlled)
                    z.TakeDamage(0, 1800);
            }
            if (CreateItem.Instance != null)
                CreateItem.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0, transform.position);
        }
        ParticleManager.Instance?.SetParticle(11, transform.position, Mathf.Clamp(thePlantRow, 0, 11));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
    public virtual void FireBall()
    {
        Vector3 pos = transform.position;
        if (CreateBullet.Instance != null)
        {
            var go = CreateBullet.Instance.SetBullet(pos.x, pos.y, thePlantRow, 1, 0);
            if (go != null && go.TryGetComponent<Bullet>(out var b))
                b.Damage = 180;
        }
        ParticleManager.Instance?.SetParticle(11, pos, Mathf.Clamp(thePlantRow, 0, 11));
    }
}
