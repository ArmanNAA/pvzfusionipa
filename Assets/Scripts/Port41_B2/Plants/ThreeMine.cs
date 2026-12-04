using System.Collections.Generic;
using UnityEngine;

public class ThreeMine : ThreePeater
{
    private bool _armed;
    [SerializeField] private float shootingCD;
    private float shootingTimer;
    private bool IsRaised => _armed && this.GetPlantStatus() == PlantStatus.Potato_raised;

    protected override void Awake()
    {
        base.Awake();
        this.SetPlantStatus(PlantStatus.Potato_waiting);
        SetAttributeCountdown(15f);
    }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
        if (!IsRaised || !board.boardTag.rogueShooting) return;

        if (shootingTimer > 0f)
        {
            shootingTimer = Mathf.Max(0f, shootingTimer - dt);
            return;
        }

        shootingCD -= dt * this.GetAttributeSpeed();
        if (shootingCD > 0f) return;

        shootingCD = 10f;
        shootingTimer = 5f + this.GetAttributeFloat();
    }

    protected override void PlantShootUpdate()
    {
        if (IsRaised && shootingTimer <= 0f) base.PlantShootUpdate();
    }

    protected override int GetBulletType() => Lawnf.TravelAdvanced(AdvBuff.Shooting_三线雷质变) ? 231 : 7;

    private Vector3 ShootOrigin => Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.3f));

    protected override GameObject FireShot()
    {
        if (!IsRaised || shootingTimer > 0f || board == null || CreateBullet.Instance == null
            || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return null;

        Vector3 origin = ShootOrigin + Vector3.right * 0.1f;
        var center = SpawnShot(origin, thePlantRow, BulletMoveWay.MoveRight, attackDamage);
        if (thePlantRow > 0)
            SpawnAdjacentShot(origin, thePlantRow - 1);
        if (thePlantRow < board.roadNum - 1)
            SpawnAdjacentShot(origin, thePlantRow + 1);
        if (thePlantRow == 0 || thePlantRow == board.roadNum - 1)
            Invoke(nameof(FireExtraShot), 0.2f);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return center;
    }

    private void SpawnAdjacentShot(Vector3 origin, int row)
    {
        if (board.SceneLayout != null)
            origin.y += board.SceneLayout.HeightAtX(row, origin.x) - board.SceneLayout.HeightAtX(thePlantRow, origin.x);
        else
            origin.y += Lawnf.GetBoxYFromRow(row) - Lawnf.GetBoxYFromRow(thePlantRow);
        SpawnShot(origin, row, BulletMoveWay.MoveRight_threePeater, attackDamage);
    }

    private void FireExtraShot()
    {
        if (IsRaised && thePlantHealth > 0 && CreateBullet.Instance != null)
            SpawnShot(ShootOrigin + Vector3.right * 0.1f, thePlantRow, BulletMoveWay.MoveRight, attackDamage);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!IsRaised || board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        Vector3 origin = ShootOrigin;
        foreach (var hit in Physics2D.RaycastAll(origin, Vector2.right, Mathf.Infinity, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit.collider, out var zombie)
                || zombie.board != board || zombie.theZombieRow != thePlantRow
                || !BulletHitFilter.CanHitGroundZombie(zombie)) continue;

            float x = shadow != null ? shadow.transform.position.x : transform.position.x;
            float targetX = zombie.shadow != null ? zombie.shadow.transform.position.x : zombie.transform.position.x;
            thePlantAttackInterval = 0.3f + 1.2f * Mathf.Clamp01(Mathf.Abs(targetX - x) / 10f);
            break;
        }

        if (shootingTimer <= 0f || CreateBullet.Instance == null) return;

        int damage = (int)(attackDamage * this.GetAttributeSpeed());
        float angle = 45f * Mathf.Sin(2f * Mathf.PI * shootingTimer);
        SpawnShot(origin, thePlantRow, BulletMoveWay.MoveRight, damage);
        SpawnShot(origin, thePlantRow, BulletMoveWay.Free, damage, angle);
        SpawnShot(origin, thePlantRow, BulletMoveWay.Free, damage, -angle);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    private GameObject SpawnShot(Vector3 origin, int row, BulletMoveWay moveWay, int damage, float angle = 0f)
    {
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, row, GetBulletType(), (int)moveWay);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return shot;

        bullet.Damage = damage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;
        if (moveWay == BulletMoveWay.Free)
        {
            bullet.OnMoveWayChanged(moveWay);
            shot.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            bullet.currentDireciton = shot.transform.right;
        }
        return shot;
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (!IsRaised || shootingTimer > 0f || board == null || GameAPP.theGameStatus != 0
            || !this.IsPlantActive() || !BulletHitFilter.TryResolveZombie(collision, out var zombie)
            || zombie.board != board || zombie.theZombieRow != thePlantRow
            || !BulletHitFilter.CanHitGroundZombie(zombie))
            return;

        Explode();
    }

    public override void AttributeEvent()
    {
        if (_armed || board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive())
            return;

        _armed = true;
        if (anim != null && anim.runtimeAnimatorController != null)
        {
            this.SetPlantStatus(PlantStatus.Potato_rising);
            anim.SetTrigger("rise");
        }
        else
        {
            this.SetPlantStatus(PlantStatus.Potato_raised);
        }
        GameAPP.PlaySound(48, 0.5f, 1f);
        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        ParticleManager.Instance?.Spawn(ParticleType.PotatoRise, position, thePlantRow);
    }

    public virtual void Explode()
    {
        if (!IsRaised || board == null) return;
        _armed = false;
        this.SetPlantStatus(PlantStatus.Potato_rising);
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("down");
        SetAttributeCountdown(board.boardTag.rogueShooting ? 3f : 15f);

        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        ParticleManager.Instance?.SetParticle(ParticleType.PotaoExplode, position, 11);
        GameAPP.PlaySound(47, 0.5f, 1f);
        ScreenShake.TriggerShake(0.15f);
        int damage = 180 * attackDamage;
        var hit = new HashSet<Zombie>();
        foreach (var collider in Physics2D.OverlapCircleAll(position, 1f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(collider, out var zombie) || zombie.board != board
                || zombie.theZombieRow != thePlantRow || zombie.isMindControlled || !zombie.Alive
                || (ZombieStatus)zombie.theStatus is ZombieStatus.Flying or ZombieStatus.Imp_fly
                || !hit.Add(zombie)) continue;

            zombie.TakeSourcedDamage(DamageType.Explode, damage, (MixData.PlantType)thePlantType);
            zombie.KnockBack(1f);
        }
    }

    public override void TakeDamage(int damage)
    {
        if (!_armed || damage <= 0) base.TakeDamage(damage);
    }

    public override void Crashed()
    {
        if (isCrashed || TravelRoguePlant.HasCrushProtection(this)) return;
        isCrashed = true;
        Explode();
        Die();
    }
}
