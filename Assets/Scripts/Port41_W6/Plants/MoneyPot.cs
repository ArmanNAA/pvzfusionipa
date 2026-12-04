using System.Collections;
using UnityEngine;

public class MoneyPot : Pot
{
    protected override void Update()
    {
        Tick(Time.deltaTime);
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (board != null && GameAPP.theGameStatus == 0 && thePlantHealth > 0 && this.IsPlantActive())
            MarigoldUpdate(dt);
    }

    public virtual void MarigoldUpdate() => MarigoldUpdate(Time.deltaTime);

    private void MarigoldUpdate(float dt)
    {
        thePlantProduceCountDown -= dt;
        if (thePlantProduceCountDown > 0f) return;
        thePlantProduceCountDown = ProductionInterval();
        StartCoroutine(Bright());
        Invoke(nameof(Produce), 0.5f);
    }

    protected virtual float ProductionInterval() => thePlantProduceInterval * Random.Range(0.9f, 1.1f);

    protected IEnumerator Bright()
    {
        for (float value = 1f; value < 4f; value += 0.1f)
        {
            SetBrightness(gameObject, value);
            yield return new WaitForFixedUpdate();
        }
        for (float value = 4f; value > 1f; value -= 0.1f)
        {
            SetBrightness(gameObject, value);
            yield return new WaitForFixedUpdate();
        }
        SetBrightness(gameObject, 1f);
    }

    public virtual void Produce() => Drop(thePlantType == (int)MixData.PlantType.GoldPot ? (int)ItemType.GoldCoin : (int)ItemType.SilverCoin);

    protected void Drop(int itemType)
    {
        GameAPP.PlaySound(Random.Range(3, 5));
        CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, itemType, 0);
    }
}
