using System.Collections;
using UnityEngine;

public class GoldSunflower : Plant
{
    private const float ChainInterval = 0.1f;
    private const int MaxSolarCharge = 200;

    private int solarCharge;
    private float chainCooldown;
    private Coroutine solarChain;

    public int StoredSolarCharge => solarCharge;

    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 5f;
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        chainCooldown = Mathf.Max(0f, chainCooldown - Time.deltaTime);
    }

    public override void AttributeEvent()
    {
        attributeCountdown = 10f;
        solarCharge = Mathf.Min(MaxSolarCharge, solarCharge + 1);
    }

    public void AddExcessSunCharge(int count)
    {
        if (count > 0)
            solarCharge = Mathf.Clamp(solarCharge + count, 0, MaxSolarCharge);
    }

    public virtual void ContinueProduce()
    {
        if (solarChain == null && solarCharge > 0 && board != null && GameAPP.theGameStatus == 0
            && isActiveAndEnabled && this.IsPlantActive())
            solarChain = StartCoroutine(ReleaseSolarCharge());
    }

    public override bool SuperSkill()
    {
        if (chainCooldown > 0f || solarChain != null || board == null
            || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return false;

        var position = shadow != null ? shadow.transform.position : transform.position;
        ParticleManager.Instance?.SetParticle(69, position + Vector3.up * 0.75f, thePlantRow);
        Recover(thePlantMaxHealth);
        GameAPP.PlaySound(66, 0.5f, 1f);
        ContinueProduce();
        chainCooldown = StoredSolarCharge * ChainInterval;
        return true;
    }

    private IEnumerator ReleaseSolarCharge()
    {
        var delay = new WaitForSeconds(ChainInterval);
        while (solarCharge > 0)
        {
            if (board == null || thePlantHealth <= 0) break;
            if (GameAPP.theGameStatus != 0)
            {
                yield return null;
                continue;
            }

            GameAPP.PlaySound(Random.Range(3, 5), 0.3f, 1f);
            CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.BigSun, 0);
            solarCharge--;
            yield return delay;
        }
        solarChain = null;
    }

    private void OnDisable()
    {
        if (solarChain == null) return;
        StopCoroutine(solarChain);
        solarChain = null;
    }
}
