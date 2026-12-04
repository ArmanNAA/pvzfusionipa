using Cysharp.Threading.Tasks;
using UnityEngine;

public class Bullet_ultimateStar_lunar : Bullet_ultimateStar
{
    private float damageTimer;
    private bool spiralStarted;

    protected override void Start()
    {
        base.Start();
        if (theMovingWay != -1 || !TryGetComponent<Port41DirectionalBulletMover>(out var mover)) return;

        currentDireciton = mover.direction;
        float angle = Mathf.Atan2(mover.direction.y, mover.direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        OnMoveWayChanged(BulletMoveWay.Free);
    }

    protected override void Update()
    {
        if (GameAPP.theGameStatus != 0 || IsDestructionRequested) return;
        UpdateMoveWay();
        if (HitMoveWay != BulletMoveWay.Free) base.Update();
    }

    public override void UpdateMoveWay()
    {
        if (HitMoveWay == BulletMoveWay.Free && !spiralStarted) BulletUpdate(this);
        if (Time.time - damageTimer <= 1f) return;
        damageTimer = Time.time;
        DamageZombie();
    }

    public async void BulletUpdate(Bullet bullet)
    {
        if (spiralStarted || bullet == null) return;
        spiralStarted = true;
        Vector2 origin = bullet.transform.position;
        float angle = bullet.transform.eulerAngles.z;
        float radius = 0f;
        if (!bullet.TryGetComponent<Rigidbody2D>(out var body))
        {
            body = bullet.gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
        }
        body.velocity = Vector2.zero;
        body.angularVelocity = 0f;
        if (bullet.TryGetComponent<Port41DirectionalBulletMover>(out var mover)) mover.enabled = false;

        var token = bullet.GetCancellationTokenOnDestroy();
        while (bullet != null && !IsDestructionRequested && bullet.HitMoveWay == BulletMoveWay.Free)
        {
            if (GameAPP.theGameStatus == 0)
            {
                angle += 360f * Time.fixedDeltaTime;
                radius += 2f * Time.fixedDeltaTime;
                float rad = angle * Mathf.Deg2Rad;
                body.MovePosition(origin + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius);
                body.rotation = angle + 90f;
            }
            if (await UniTask.Yield(PlayerLoopTiming.FixedUpdate, token).SuppressCancellationThrow()) return;
        }
    }

    protected override GameObject GetNearestZombie()
    {
        var owner = GetComponentInParent<Board>() ?? Board.Instance;
        if (owner == null) return null;
        GameObject best = null;
        long bestHp = 0;
        foreach (GameObject zGo in owner.zombieArray)
        {
            if (zGo == null || !zGo.TryGetComponent<Zombie>(out var z)) continue;
            if (!BulletHitFilter.CanSearch(this, z)) continue;
            if (z.TotalAllHealth > bestHp)
            {
                bestHp = z.TotalAllHealth;
                best = zGo;
            }
        }
        return best;
    }

    public void DamageZombie()
    {
        var selected = GetNearestZombie();
        if (selected == null || !selected.TryGetComponent<Zombie>(out var target)) return;

        target.TakeSourcedDamage(DamageType.Normal, Damage, fromType);
        ParticleManager.Instance?.SetParticle(ParticleType.SnowPeaSplat, target.Position, target.theZombieRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        ParticleManager.Instance?.SetParticle(ParticleType.SnowPeaSplat, transform.position,
            Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        if (target is IAirCrashable crashable)
            crashable.OnAirCrash();

        target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        int row = target.board != null ? target.board.VisualRow(target.theZombieRow) : target.theZombieRow;
        ParticleManager.Instance?.SetParticle(ParticleType.SnowPeaSplat, transform.position, row);
        PlaySound(target);
        Die();
    }
}
