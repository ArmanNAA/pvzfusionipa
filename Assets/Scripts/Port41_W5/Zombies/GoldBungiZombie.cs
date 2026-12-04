using System.Collections.Generic;
using UnityEngine;

public class GoldBungiZombie : BungiZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    protected override void DieEvent()
    {
        base.DieEvent();
        if (CreateItem.Instance != null)
        {
            for (int i = 0; i < 4; i++)
                CreateItem.Instance.SetCoin(0, 0, 1, 0, transform.position + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.2f, 0.2f), 0f));
        }
    }
}
