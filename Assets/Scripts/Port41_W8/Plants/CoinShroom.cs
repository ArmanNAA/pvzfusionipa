using System.Collections.Generic;
using UnityEngine;

public class CoinShroom : SunShroom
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
        if (board == null) return;

        GameAPP.PlaySound(97, 0.5f, 1f);
        // SunShroom owns growth. Its countdown reaches zero when the regular growth event runs.
        var item = attributeCountdown <= 0f ? ItemType.GoldCoin : ItemType.SilverCoin;
        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, (int)item, 0, position, freeSet: true);
    }

    public new virtual void ChangeUpdate()
    {
        // PC CoinShroom suppresses the SunShroom transformation update.
    }
}
