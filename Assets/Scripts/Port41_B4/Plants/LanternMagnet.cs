using UnityEngine;

public class LanternMagnet : Magnetshroom
{
    public ParticleSystem lightShine;

    protected override void Awake()
    {
        base.Awake();
        Transform shineTr = transform.Find("LightShine") ?? transform.Find("lightShine");
        if (shineTr != null) lightShine = shineTr.GetComponent<ParticleSystem>();
        SetRange();
    }

    protected override void Update()
    {
        SetRange();
        base.Update();
    }

    protected virtual void SetRange()
    {
        int light = this.GetLightLevel();
        if (light > 2)
        {
            attrackMaxTime = 5f;
            attrackRange = 7f;
            rangeRow = 5f;
        }
        else if (light == 2)
        {
            attrackMaxTime = 7.5f;
            attrackRange = 6f;
            rangeRow = 4f;
        }
        else if (light == 1)
        {
            attrackMaxTime = 11f;
            attrackRange = 5f;
            rangeRow = 3f;
        }
        else
        {
            attrackMaxTime = 15f;
            attrackRange = 2f;
            rangeRow = 3f;
        }
        if (lightShine != null)
        {
            var emission = lightShine.emission;
            if (emission.enabled != (light > 1)) emission.enabled = light > 1;
        }
    }

    protected virtual Bucket AttrackItem(GameObject item, int theRow)
    {
        if (item == null) return null;
        if (this.GetLightLevel() >= 1)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(item.transform.position, 1f, zombieLayer);
            foreach (var col in hits)
            {
                if (col != null && col.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !z.isMindControlled)
                {
                    z.TakeDamage(0, Mathf.Max(20, attackDamage));
                }
            }
            CreateParticle.SetParticle(14, item.transform.position, Mathf.Clamp(theRow, 0, 5));
        }
        return item.GetComponent<Bucket>();
    }
}
