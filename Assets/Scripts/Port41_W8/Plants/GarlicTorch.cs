using System.Collections.Generic;
using UnityEngine;

public class GarlicTorch : TorchWood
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

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (board == null || board != Board.Instance
            || !AdvancedTorchWood.TryGetBullet(collision, this, out var bullet))
            return;

        const int redPea = (int)CreateBullet.BulletType.FirePea_red;
        int damage = Mathf.RoundToInt(bullet.theBulletDamage * 1.5f);
        bool ignited = (bullet.GetType() == typeof(Pea) || bullet is PotatoPea)
            && CreateBullet.Instance != null && GameAPP.bulletPrefab[redPea] != null
            && board.RedFirePea(bullet, this);
        bullet.torchWood = gameObject;
        board.boardAction.FirePeas(bullet, this, damage, redPea, sound: !ignited);
    }
}
