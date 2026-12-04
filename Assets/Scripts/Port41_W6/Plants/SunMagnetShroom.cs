using System.Collections.Generic;
using UnityEngine;

public class SunMagnetShroom : Producer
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
        if (thePlantProduceInterval <= 0f) thePlantProduceInterval = 18f;
    }

    protected override void ProduceSun()
    {
        base.ProduceSun();
    }

    public virtual void AnimProduce()
    {
        if (board == null) return;
        int sunAmt = Port41ContentBootstrap.GetPlantAttackDamage(this, 50);
        if (CreateCoin.Instance != null)
            CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0, transform.position);
        else if (CreateItem.Instance != null)
            CreateItem.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0, transform.position);
        var cells = Lawnf.Get1x1Plants(thePlantColumn, thePlantRow);
        if (cells.Exists(p => p is HypnoMagnet) && ItemManager.Instance != null)
        {
            ItemManager.Instance.SetBucket(board, (BucketType)Random.Range(0, 4), transform.position);
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        if (sunAmt >= 50) ProduceSun();
    }
    public override void AttributeEvent()
    {
        var a = anim; if (a != null) a.Play("AnimProduce");
    }

    public override bool UseItem(BucketType type, Bucket bucket)
    {
        if (bucket != null) Destroy(bucket.gameObject);
        if (CreateCoin.Instance != null)
        {
            CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0, transform.position);
        }
        return true;
    }
}

