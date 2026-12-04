using System.Collections.Generic;
using UnityEngine;

public class BlackHoleTorch : TorchWood
{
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
        EvolutionSnowSystem.RegisterWarmthPlant(this, 1);
    }

    public virtual void AnimDesotry()
    {
        if (GameAPP.theGameStatus != 0) return;
        CreateParticle.SetParticle(31, transform.position, Mathf.Clamp(thePlantRow, 0, 5));
        GameAPP.PlaySound(31);
    }
    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        if (board != null)
        {
            PotEffects.CabbagePotEffect(this);
            PotEffects.MelonPotEffect(this);
        }
        Recover(20);
    }
    public virtual void RowLimit()
    {
        if (GameAPP.theGameStatus != 0 || board == null) return;
        int rowMatches = 0;
        foreach (var pl in Lawnf.GetPlants(thePlantType, board))
        {
            if (pl != null && pl != this && pl.thePlantRow == thePlantRow) rowMatches++;
        }
        if (rowMatches > 0)
        {
            Lawnf.SetDroppedCard(transform.position, (MixData.PlantType)thePlantType);
            InGameText.Instance?.ShowText($"同一行只能放置一个{Lawnf.GetName(thePlantType)}", 3f, -400f);
            Die();
        }
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (board == null || GameAPP.theGameStatus != 0 || !isActiveAndEnabled || !this.IsPlantActive()
            || collision == null || !collision.TryGetComponent<Bullet>(out var bullet)
            || bullet.isZombieBullet || bullet.torchWood == gameObject)
            return;

        var projectileBoard = bullet.GetComponentInParent<Board>();
        if (projectileBoard != null && projectileBoard != board) return;

        bullet.torchWood = gameObject;
        int damage = Mathf.RoundToInt(bullet.theBulletDamage * 1.5f);
        board.boardAction.FirePeas(bullet, this, damage, (int)CreateBullet.BulletType.FirePea_red);
    }
}
