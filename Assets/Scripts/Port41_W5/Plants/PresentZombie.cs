using System.Collections.Generic;
using UnityEngine;

public class PresentZombie : Plant
{
    private bool opened;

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
        if (anim != null) anim.Play("idle");
        if (Lawnf.TravelUltimate(29) && Random.Range(0, 10) == 0)
            Lawnf.SetDroppedCard(transform.position.Add(y: 0.7f), MixData.PlantType.UltimatePresentKelp);
    }

    public virtual void AnimEvent()
    {
        var spawner = board != null ? board.createZombie : null;
        if (opened || spawner == null || GameAPP.theGameStatus != 0) return;

        opened = true;
        Vector3 position = transform.position;
        int row = thePlantRow;
        BoxType terrain = board.GetBoxType(thePlantColumn, row);
        var pvp = PVPRandomManager.Instance;
        ZombieType spawn;
        if (terrain == BoxType.Water)
        {
            int roll = Random.Range(0, 3);
            spawn = roll == 0 ? ZombieType.NormalZombie
                : roll == 1 ? ZombieType.ConeZombie : ZombieType.BucketZombie;
        }
        else
        {
            spawn = pvp != null && pvp.board == board && Random.Range(0, 4) == 0
                ? ZombieType.DiamondRandomZombie : ZombieType.RandomPlusZombie;
        }

        CreateParticle.SetParticle(11, position + Vector3.up * 0.5f, row);
        Die();
        spawner.SpawnCombatZombie(row, (int)spawn, position.x, mindControlled: false);
    }
}
