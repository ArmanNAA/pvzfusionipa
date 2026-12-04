using System.Collections;
using UnityEngine;

public class FireSunshroom : Producer
{
    private float growthTimer = 150f;

    protected override void Awake()
    {
        base.Awake();
        SetAttributeCountdown(120f);
        this.SetPlantStatus((PlantStatus)34);
        this.SetAttributeCount(12);
    }

    protected override void Start()
    {
        base.Start();
        if (thePlantType is 231 or 232 && anim != null) anim.SetFloat("IdleType", 1f);
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || board == null || !this.IsPlantActive() || growthTimer <= 0f) return;
        growthTimer -= Time.deltaTime * this.GetLightLevel();
        if (growthTimer >= 0f || thePlantType is not (230 or 231)) return;
        float remaining = attributeCountdown;
        Die();
        var unit = board.createPlant.SetPlant(thePlantColumn, thePlantRow, thePlantType + 1, isFreeSet: true);
        if (unit == null || !unit.TryGetComponent<FireSunshroom>(out var next)) return;
        next.SetAttributeCountdown(remaining);
        if (remaining == 0f) next.AttributeEvent();
    }

    protected override void ProduceSun()
    {
        GameAPP.PlaySound(Random.Range(3, 5), .3f);
        int type = this.GetPlantStatus() == PlantStatus.Default ? (int)ItemType.BlueSun : (int)ItemType.SmallBlueSun;
        CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, type, 0);
    }

    public override void AttributeEvent()
    {
        this.SetPlantStatus(PlantStatus.Default);
        StartCoroutine(Grow());
        GameAPP.PlaySound(56, .5f);
    }

    private IEnumerator Grow()
    {
        Vector3 target = transform.localScale * 1.5f;
        Vector3 anchor = shadow.transform.position;
        while ((target - transform.localScale).sqrMagnitude > .0001f)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, target, .3f);
            transform.position += anchor - shadow.transform.position;
            yield return null;
        }
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (thePlantType != 232 || this.GetAttributeCount() <= 0 || shadow == null) return;
        var point = shadow.transform.position;
        float radius = this.GetPlantStatus() == PlantStatus.Default ? 2.5f : 1.5f;
        foreach (var hit in Physics2D.OverlapCircleAll(point, radius, zombieLayer))
            if (hit.TryGetComponent<Zombie>(out var zombie) && !zombie.isMindControlled && Lawnf.InLandStatus(zombie))
                zombie.FireFlyed(this.GetAttributeCount());
        ParticleManager.Instance?.SetParticle((ParticleType)118, point + Vector3.up * .3f, thePlantRow);
    }
}
