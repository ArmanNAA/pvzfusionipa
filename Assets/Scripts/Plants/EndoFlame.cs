using UnityEngine;

public class EndoFlame : Plant
{
    private GameObject fertilizePrefab;
    private ZombieType _zombieType;
    private bool retired;

    public override void Die(int reason = 0)
    {
        if (retired) return;
        retired = true;
        base.Die(reason);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.TryGetComponent<Bullet>(out var bullet))
            TryConsumeBullet(bullet);
    }

    public override void Crashed()
    {
        if (retired) return;
        base.Crashed();
        if (!isCrashed || retired) return;

        retired = true;
    }

    public override void AttributeEvent()
    {
        if (board == null || CreateZombie.Instance == null) return;
        Vector3 pos = shadow != null ? shadow.transform.position : transform.position;
        CreateZombie.Instance.SetZombieWithMindControl(0, thePlantRow, (int)_zombieType, pos.x);
        attributeCountdown = 15f;
        if (ParticleManager.Instance != null)
            ParticleManager.Instance.SetParticle(ParticleType.RandomCloud, pos.Add(y: 0.4f), thePlantRow);
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (board == null || reason == DieReason.ByShovel) return;
        Vector2 pos = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        GameObject prefab = fertilizePrefab != null ? fertilizePrefab : Resources.Load<GameObject>("items/fertilize/Ferilize");
        if (prefab != null)
            Object.Instantiate(prefab, new Vector2(pos.x, pos.y + 0.5f), Quaternion.identity, board.transform);
    }

    private void FireBullets()
    {
        if (board == null) return;
        Vector2 pos = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        foreach (var collider in Physics2D.OverlapCircleAll(pos, 1.1f))
        {
            if (collider != null && collider.TryGetComponent<Bullet>(out var bullet) && !bullet.isZombieBullet)
                TryConsumeBullet(bullet);
        }
    }

    private void TryConsumeBullet(Bullet bullet)
    {
        if (retired || board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive() || isAshy
            || bullet.hasHitTarget
            || (bullet.theBulletRow != thePlantRow && bullet.theMovingWay != 2))
            return;

        bullet.hasHitTarget = true;
        GameAPP.PlaySound(Random.Range(59, 61));
        board.GetComponent<CreateCoin>()?.SetCoin(0, 0, 0, 0, transform.position);
        TakeDamage(50);
        bullet.Die();
        if (this != null && !retired && board != null)
            OnFire();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (GameAPP.theGameStatus == 0 && this.IsPlantActive() && !isAshy && !retired)
            FireBullets();
    }

    private void OnFire()
    {
        foreach (var p in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (p != null && p != this && p.thePlantHealth < p.thePlantMaxHealth)
            {
                p.Recover(50);
                p.FlashOnce();
            }
        }
        GameObject prefab = fertilizePrefab != null ? fertilizePrefab : Resources.Load<GameObject>("items/fertilize/Ferilize");
        if (prefab != null && board != null && Random.Range(0, 10) == 0)
        {
            GameObject go = Object.Instantiate(prefab, transform.position, Quaternion.identity, board.transform);
            if (go != null && go.TryGetComponent<Fertilize>(out var f)) f.Use();
        }
    }
}
