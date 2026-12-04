using System.Collections;
using UnityEngine;

public class SunChomper : Chomper
{
    protected override void Swallow()
    {
        base.Swallow();
        Invoke(nameof(Produce), 1.5f);
    }

    private void Produce()
    {
        StartCoroutine(SunBright());
        Invoke(nameof(ProduceSun), 0.5f);
    }

    private IEnumerator SunBright()
    {
        var step = new WaitForFixedUpdate();
        for (float value = 1f; value < 4f; value += 0.1f)
        {
            SetBrightness(gameObject, value);
            yield return step;
        }
        for (float value = 4f; value > 1f; value -= 0.1f)
        {
            SetBrightness(gameObject, value);
            yield return step;
        }
        SetBrightness(gameObject, 1f);
    }

    private void ProduceSun()
    {
        if (CreateCoin.Instance == null) return;
        for (int i = 0; i < 4; i++)
            CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0);
    }
}
