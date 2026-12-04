using UnityEngine;

public class Bullet_lunarEssence : Bullet
{
    private bool reactorDrop;
    private float dropTargetY;
    private float dropSpeed;

    internal void BeginReactorDrop(float targetY)
    {
        reactorDrop = true;
        dropTargetY = targetY;
    }

    protected override void FixedUpdate()
    {
        if (!reactorDrop)
        {
            base.FixedUpdate();
            return;
        }
        if (IsDestructionRequested || GameAPP.theGameStatus != 0)
            return;

        float delta = Time.fixedDeltaTime;
        dropSpeed += 10f * delta;
        var position = transform.position;
        position.y = Mathf.MoveTowards(position.y, dropTargetY, dropSpeed * delta);
        transform.position = position;
        if (position.y <= dropTargetY)
            HitLand();
    }

    // Landing resolves the burst. Direct contact must also leave the base hit latch clear.
    protected override void CheckZombie(GameObject zombie) { }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        var lawn = GetComponentInParent<Board>();
        if (lawn == null) lawn = Board.Instance;
        Vector2 center = (Vector2)transform.position + Vector2.up * 0.35f;
        if (lawn != null)
        {
            int column = Lawnf.GetColumnFromX(transform.position.x);
            foreach (Plant plant in Lawnf.Get1x1Plants(column, theBulletRow))
            {
                if (plant == null || plant.board != lawn || plant.thePlantHealth <= 0) continue;
                // Keep the managed recovery fallback until Plant supports timed damage immunity.
                plant.Recover(Mathf.Max(50, plant.thePlantMaxHealth / 15));
                plant.FlashOnce();
            }

            foreach (var contact in Physics2D.OverlapCircleAll(center, 1.5f, zombieLayer))
            {
                if (!BulletHitFilter.TryResolveZombie(contact, out var target) || target.board != lawn ||
                    target.theStatus == 1 || target.beforeDying || target.isMindControlled ||
                    target.theHealth <= 0 || TypeMgr.IsBossZombie(target.theZombieType) ||
                    !TryRecordDistinctHit(target.gameObject))
                    continue;

                lawn.EnsureDamageReporter()?.Report(fromType, target.CurrentAllHealth, contact.bounds.center);
                target.Die(1);
            }
        }

        ParticleManager.Instance?.SetParticle(ParticleType.SnowPeaSplat, center,
            lawn != null ? lawn.VisualRow(theBulletRow) : Mathf.Clamp(theBulletRow, 0, 11));
        base.HitLand();
    }
}
