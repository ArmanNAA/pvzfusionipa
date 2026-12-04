using System.Collections;
using UnityEngine;

public class Marigold : Plant
{
    private bool InNursery => hoverGardenPlant != null && hoverGardenPlant.Data != null
        && hoverGardenPlant.Data.kind == HoverGardenKind.Nursery;

    protected override void OnUpdate()
    {
        if (InNursery) return;
        thePlantProduceCountDown -= Time.deltaTime;
        if (thePlantProduceCountDown > 0f) return;
        thePlantProduceCountDown = thePlantProduceInterval + Random.Range(-2f, 2f);
        StartCoroutine(SunBright());
        Invoke(nameof(Produce), .5f);
        if (thePlantType == 1140) Invoke(nameof(Produce), .5f);
    }

    private IEnumerator SunBright()
    {
        var step = new WaitForFixedUpdate();
        for (float brightness = 1f; brightness < 4f; brightness += .1f)
        {
            SetBrightness(gameObject, brightness);
            yield return step;
        }
        for (float brightness = 4f; brightness > 1f; brightness -= .1f)
        {
            SetBrightness(gameObject, brightness);
            yield return step;
        }
        SetBrightness(gameObject, 1f);
    }

    public void Produce()
    {
        if (InNursery) return;
        GameAPP.PlaySound(Random.Range(3, 5));
        int roll = Random.Range(0, 100);
        var type = roll < 20 ? ItemType.GoldCoin : roll < 95 ? ItemType.SilverCoin : ItemType.DiamondCoin;
        GameAPP.PlaySound(type == ItemType.DiamondCoin ? 117 : 97);
        CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, (int)type, 0);
    }

    public override void OnCreate(int theColumn, int theRow)
    {
        if (HoverGardenManager.IsLevel) return;
        if (Money.Instance != null) Money.Instance.EnableMoneyBank();
        else InGameUI.Instance?.MoneyBank?.SetActive(true);
    }
}
