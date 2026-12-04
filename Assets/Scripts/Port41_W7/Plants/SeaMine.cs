using System.Collections;
using UnityEngine;

public class SeaMine : PotatoMine
{
    public GameObject light1;
    public GameObject light2;
    private int growLevel;

    protected override void Awake()
    {
        base.Awake();
        isAready = true;
        flashTime = flashInterval = 2f;
        this.SetAttributeCountdown(Random.Range(29f, 31f));
    }

    public override void AttributeEvent()
    {
        if (growLevel >= 2) return;
        growLevel++;
        this.SetAttributeCountdown(Random.Range(29f, 31f));
        GameAPP.PlaySound(56);
        StartCoroutine(Grow(growLevel == 1 ? 0.2f : 0.25f));
    }

    private IEnumerator Grow(float target)
    {
        Vector3 start = transform.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            transform.localScale = Vector3.Lerp(start, Vector3.one * target, t);
            yield return null;
        }
        transform.localScale = Vector3.one * target;
    }

    protected override void UpdateMine()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;
        SetFlash();
        flashTime += Time.deltaTime;
        if (flashTime <= flashInterval) return;
        flashTime = 0f;
        StartCoroutine(Flash());
    }

    private IEnumerator Flash()
    {
        if (light1 != null) light1.SetActive(false);
        if (light2 != null) light2.SetActive(true);
        yield return new WaitForSeconds(0.2f);
        if (light1 != null) light1.SetActive(true);
        if (light2 != null) light2.SetActive(false);
    }

    protected override void Explode()
    {
        if (exploded) return;
        exploded = true;
        var origin = shadow.transform.position;
        if (growLevel == 2)
            AoeDamage.MidBombPotato(origin, 2f, zombieLayer, thePlantRow, attackDamage, thePlantType);
        else
            AoeDamage.SmallBombPotato(origin, 1f, zombieLayer, thePlantRow,
                growLevel == 0 ? attackDamage / 2 : attackDamage, thePlantType);
        ParticleManager.Instance?.SetParticle(8, origin);
        GameAPP.PlaySound(47);
        ScreenShake.TriggerShake(0.15f);
        Die();
    }
}
