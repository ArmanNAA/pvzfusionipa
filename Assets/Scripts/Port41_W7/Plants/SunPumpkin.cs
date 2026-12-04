using System.Collections;
using UnityEngine;

public class SunPumpkin : Pumpkin
{
    protected override void OnUpdate() => ProducerUpdate();

    public override void ProducerUpdate()
    {
        thePlantProduceCountDown -= Time.deltaTime;
        if (thePlantProduceCountDown >= 0f) return;
        thePlantProduceCountDown = Random.Range(.95f, 1.05f) * thePlantProduceInterval;
        StartCoroutine(SunBright());
        Invoke(nameof(ProduceSun), .5f);
    }

    private IEnumerator SunBright()
    {
        var tick = new WaitForFixedUpdate();
        for (int phase = 0; phase <= 60; phase++)
        {
            SetBrightness(gameObject, 4f - .1f * Mathf.Abs(30 - phase));
            yield return tick;
        }
    }

    private void ProduceSun()
    {
        if (board == null || thePlantHealth <= 0) return;
        GameAPP.PlaySound(Random.Range(3, 5), .3f, 1f);
        CreateCoin.Instance?.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.NormalSun, 0);
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
            if (plant != null && plant.thePlantHealth > 0)
                plant.Recover(150);
    }
}
