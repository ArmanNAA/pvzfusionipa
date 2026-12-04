using UnityEngine;

public class SunShroom : Producer
{
    private float timer = 150f;
    private bool isGrowen;

    protected override void Start()
    {
        base.Start();
        attributeCountdown = 120f;
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive())
            return;

        if (!isGrowen && attributeCountdown <= 0f)
            Grow();

        // CoinShroom overrides the native transformation update.
        if (GetType() == typeof(SunShroom))
            ChangeUpdate();
    }

    protected override void ProduceSun()
    {
        GameAPP.PlaySound(Random.Range(3, 5), 0.3f);
        CreateCoin.Instance?.SetCoin(thePlantColumn, thePlantRow, isGrowen ? 0 : 2, 0);
    }

    public void Grow()
    {
        if (isGrowen) return;

        isGrowen = true;
        anim?.SetTrigger("grow");
        GameAPP.PlaySound(56);
    }

    protected virtual void ChangeUpdate()
    {
        timer -= Time.deltaTime * this.GetLevel();
        int fireSunshroom = (int)MixData.PlantType.FireSunshroom_a;
        if (timer >= 0f || CreatePlant.Instance == null || GameAPP.plantPrefab[fireSunshroom] == null)
            return;

        float remainingGrowth = Mathf.Max(0f, attributeCountdown);
        Die();
        GameObject replacement = CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, fireSunshroom,
            isFreeSet: true, allowSpecialSeed: true);
        if (replacement == null || !replacement.TryGetComponent<Plant>(out var plant))
            return;

        plant.SetAttributeCountdown(remainingGrowth);
        if (remainingGrowth == 0f && plant.shadow != null)
        {
            Vector3 origin = plant.shadow.transform.position;
            replacement.transform.localScale *= 1.5f;
            replacement.transform.position += origin - plant.shadow.transform.position;
        }
    }
}
