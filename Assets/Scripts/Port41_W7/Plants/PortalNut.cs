using System.Collections.Generic;
using UnityEngine;

public class PortalNut : WallNut
{
    private readonly float snapshotInterval = 3.0f;
    private float lastSnapshotTime;
    protected readonly List<(float time, int health)> healthSnapshots = new List<(float, int)>();
    private bool restored;
    protected float invincibleTimer;

    protected override void Awake()
    {
        base.Awake();
        isNut = true;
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
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        SnapShot(thePlantHealth);
        if (!restored && thePlantHealth > 0 && thePlantHealth < thePlantMaxHealth * 0.25f)
        {
            int healthBeforeRestore = thePlantHealth;
            if (healthSnapshots.Exists(snapshot => snapshot.health > healthBeforeRestore))
            {
                RestoreHealthFromSnapshot();
                restored = thePlantHealth > healthBeforeRestore;
            }
        }
    }

    public virtual void RestoreHealthFromSnapshot()
    {
        if (healthSnapshots == null || healthSnapshots.Count == 0) return;
        int bestHp = healthSnapshots[0].health;
        for (int i = 1; i < healthSnapshots.Count; i++)
        {
            if (healthSnapshots[i].health > bestHp) bestHp = healthSnapshots[i].health;
        }
        if (bestHp > thePlantHealth) Recover(bestHp - thePlantHealth);
        invincibleTimer = 2.0f;
        Revive();
    }
    public virtual void Revive()
    {
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(thePlantRow, 0, 5));
    }
    protected virtual void SnapShot(int health)
    {
        if (Time.time - lastSnapshotTime >= snapshotInterval)
        {
            healthSnapshots.Add((Time.time, health));
            lastSnapshotTime = Time.time;
            for (int i = healthSnapshots.Count - 1; i >= 0; i--)
            {
                if (Time.time - healthSnapshots[i].time > 9.0f)
                    healthSnapshots.RemoveAt(i);
            }
        }
        if (invincibleTimer > 0f) invincibleTimer = Mathf.Max(0f, invincibleTimer - Time.deltaTime);
    }

    public virtual void SnapShot()
    {
        SnapShot(thePlantHealth);
    }
}
