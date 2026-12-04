using UnityEngine;

public class LanternUmbrellaEffect : MonoBehaviour
{
    public LanternUmbrella plant;

    protected virtual void Start()
    {
        if (transform.parent == null) Destroy(gameObject, 4f);
    }
    public virtual void AllBlockOver()
    {
        if (GameAPP.theGameStatus != 0) return;
    }
    public virtual void AnimShoot()
    {
        GameAPP.PlaySound(Random.Range(3, 5));
    }
    public virtual void BlockOver()
    {
        if (GameAPP.theGameStatus != 0) return;
    }
    public virtual void BlockStart()
    {
        if (GameAPP.theGameStatus != 0) return;
    }

    protected virtual void Update()
    {
        if (GameAPP.theGameStatus == 0 && plant == null) Destroy(gameObject);
    }

    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (!isActiveAndEnabled || GameAPP.theGameStatus != 0 || plant == null || plant.thePlantHealth <= 0
            || collision == null || !collision.enabled)
            return;
        if (!collision.TryGetComponent<Bullet>(out var bullet) || !bullet.isZombieBullet) return;

        // Destroy is deferred, so hide the consumed projectile from any further trigger callbacks this step.
        foreach (var contact in bullet.GetComponentsInChildren<Collider2D>())
            contact.enabled = false;
        bullet.Die();
        plant.UseEnergy(1);
    }
}
