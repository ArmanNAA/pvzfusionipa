using System.Collections.Generic;
using UnityEngine;

public class HypnoBlover : Blover
{
    private readonly float dragSpeed = 2.5f;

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
        EvolutionFogSystem.ClearFogTemporarily(30f);
    }

    protected override void Update()
    {
        base.Update();
        DragZombieUpdate(false);
    }

    public override void AnimBlow() { EvolutionFogSystem.ClearFogTemporarily(30f); }
    public virtual void DragZombieUpdate(bool dmg = false)
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        float destX = Mouse.Instance != null ? Mouse.Instance.GetBoxXFromColumn(thePlantColumn) : transform.position.x;
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z == null || z.theStatus == 1 || z.isMindControlled) continue;
            var zt = (ZombieType)z.theZombieType;
            if (TypeMgr.IsAirZombie(zt) || TypeMgr.IsDriverZombie(zt) || TypeMgr.IsGargantuar(z.theZombieType))
                continue;
            if (z.HasBuff(2) || dmg)
            {
                z.transform.position = Vector3.MoveTowards(z.transform.position, new Vector3(destX, z.transform.position.y, z.transform.position.z), dragSpeed * Time.deltaTime);
                if (dmg) z.TakeDamage(0, 15);
            }
        }
    }
}
