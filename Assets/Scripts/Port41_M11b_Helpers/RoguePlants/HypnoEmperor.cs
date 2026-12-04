using System.Collections.Generic;
using UnityEngine;

public class HypnoEmperor : Plant
{
    public override void AttributeEvent()
    {
        Summon();
        if (Lawnf.TravelAdvanced(10)) Recover(200);
        GameAPP.PlaySound(30);
        FlashOnce();
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        foreach (var p in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (p != null && p.thePlantHealth > 0) p.Recover(300);
        }
        GameAPP.PlaySound(30);
        CreateParticle.SetParticle((int)ParticleType.MindControl, transform.position, thePlantRow);
    }

    private void SetZombie(ZombieType waterZombie, List<ZombieType> landZombies, int row)
    {
        var b = board != null ? board : Board.Instance;
        if (b == null || CreateZombie.Instance == null) return;
        BoxType bt = b.GetBoxType(thePlantColumn, row);
        int zType = (bt == BoxType.Water || bt == BoxType.Dirt_water) ? (int)waterZombie
            : (landZombies != null && landZombies.Count > 0 ? (int)landZombies[UnityEngine.Random.Range(0, landZombies.Count)] : (int)ZombieType.Gargantuar);
        CreateZombie.Instance.SetZombieWithMindControl(thePlantColumn, row, zType, transform.position.x, false);
        CreateParticle.SetParticle((int)ParticleType.MindControl, transform.position, row);
    }

    protected override void Start()
    {
        base.Start();
        attributeCountdown = Lawnf.TravelAdvanced(10) ? 8f : 14f;
        thePlantMaxHealth = Mathf.Max(thePlantMaxHealth, 1200);
        thePlantHealth = thePlantMaxHealth;
    }

    protected virtual void Summon()
    {
        var pool = new List<ZombieType> { ZombieType.FootballZombie, ZombieType.ConeZombie, ZombieType.BucketZombie };
        int rows = board != null ? board.roadNum : 5;
        SetZombie(ZombieType.Dolphinrider, pool, Mathf.Clamp(thePlantRow, 0, rows - 1));
        if (Lawnf.TravelAdvanced(10))
            SetZombie(ZombieType.DrownZombie, pool, Mathf.Clamp(thePlantRow, 0, rows - 1));
        Summon_skin();
    }

    private void Summon_skin()
    {
        int row = Mathf.Clamp(thePlantRow, 0, 5);
        CreateParticle.SetParticle((int)ParticleType.HypnoEmperorSkinCloud, transform.position, row);
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr != null) sr.color = new Color(1f, 0.85f, 1f, 1f);
        }
        FlashOnce();
        GameAPP.PlaySound(30);
    }
}
