using UnityEngine;

public class Tower_threeMine : TowerPlant
{
    private static readonly int RaisedState = Animator.StringToHash("idle2");

    public float attackTimer;
    public float attackInterval;

    private PlantStatus mineStatus;
    private float burstRemaining;
    private float burstCooldown;
    private bool wasCrushed;

    private bool FacingLeft => TowardsMoveWay == BulletMoveWay.Left;

    protected override void Awake()
    {
        base.Awake();
        mineStatus = PlantStatus.Potato_waiting;
        attributeCountdown = 15f;
    }

    protected override void Update()
    {
        if (GameAPP.theGameStatus == 0 && this.IsPlantActive())
            UpdateArming();
        base.Update();

        if (GameAPP.theGameStatus == 0 && this.IsPlantActive()
            && mineStatus == PlantStatus.Potato_raised && upgradeType == TowerUpgradeType.BranchB)
            SuperUpdate();
    }

    private void UpdateArming()
    {
        if (attributeCountdown <= 0f && mineStatus == PlantStatus.Potato_waiting)
            AttributeEvent();

        if (mineStatus == PlantStatus.Potato_rising
            && (anim == null || anim.runtimeAnimatorController == null
                || anim.GetCurrentAnimatorStateInfo(0).shortNameHash == RaisedState))
            mineStatus = PlantStatus.Potato_raised;
    }

    public override void AttributeEvent()
    {
        if (mineStatus != PlantStatus.Potato_waiting) return;
        mineStatus = PlantStatus.Potato_rising;
        isAshy = true;
        if (anim != null) anim.SetTrigger("rise");
        GameAPP.PlaySound(48, 0.5f, 1f);
        CreateParticle.SetParticle(ParticleType.PotatoRise, transform.position, thePlantRow);
    }

    protected override bool Shootable()
        => mineStatus == PlantStatus.Potato_raised && burstRemaining <= 0f
            && (SearchZombie() != null || CheckGrave());

    protected override bool CheckGrave()
    {
        if (board?.griditemArray == null) return false;
        foreach (var entry in board.griditemArray)
        {
            if (entry == null || !entry.TryGetComponent<GridItem>(out var item)
                || item.theItemType != GridItemType.Grave || Mathf.Abs(item.theItemRow - thePlantRow) > 1)
                continue;

            if (FacingLeft ? item.theItemColumn <= thePlantColumn : item.theItemColumn >= thePlantColumn)
                return true;
        }
        return false;
    }

    protected override bool CheckZombie(Zombie zombie)
    {
        if (!Lawnf.InLandStatus(zombie) || zombie.IsAwaitingVisibleEntrance || zombie.theHealth <= 0
            || Mathf.Abs(zombie.theZombieRow - thePlantRow) > 1)
            return false;
        float dx = zombie.transform.position.x - transform.position.x;
        return FacingLeft ? dx < 0f : dx > 0f;
    }

    public virtual void CheckZombie() => SearchZombie();

    private Vector3 GetShootOrigin()
    {
        Vector3 offset = new Vector3(FacingLeft ? -0.45f : 0.45f, 0.35f);
        return Port41BulletHelper.GetShootOrigin(transform, transform.Find("shoot"), offset);
    }

    public virtual Zombie DetectFirstZombie()
    {
        if (board == null) return null;
        Zombie nearest = null;
        float distance = float.PositiveInfinity;
        foreach (var hit in Physics2D.RaycastAll(GetShootOrigin(), Vector2.right, Mathf.Infinity, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit.collider, out var zombie) || !CheckZombie(zombie)) continue;
            float dx = Mathf.Abs(zombie.transform.position.x - transform.position.x);
            if (dx >= distance) continue;
            nearest = zombie;
            distance = dx;
        }
        return nearest;
    }

    public override void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        if (towerUpgradeType == TowerUpgradeType.Upgraded)
            AddDamage(0.5f);
        else if (towerUpgradeType == TowerUpgradeType.BranchA)
            AddDamage(2f);
        base.Upgrade(towerUpgradeType);
    }

    public override void Upgrade() => Upgrade(TowerUpgradeType.Upgraded);

    public override void AnimShoot()
    {
        if (board == null || mineStatus != PlantStatus.Potato_raised) return;
        Vector3 muzzle = GetShootOrigin();
        SpawnPotato(muzzle, thePlantRow, Damage);

        for (int rowOffset = -1; rowOffset <= 1; rowOffset += 2)
        {
            int row = thePlantRow + rowOffset;
            Vector3 origin = muzzle;
            if (row < 0 || row >= board.roadNum)
            {
                row = thePlantRow;
                origin.x += 0.5f;
            }
            else
            {
                origin.y += Lawnf.GetBoxYFromRow(row) - Lawnf.GetBoxYFromRow(thePlantRow);
            }
            SpawnPotato(origin, row, Damage);
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    private void SpawnPotato(Vector3 origin, int row, int damage)
    {
        var projectile = Port41BulletHelper.SpawnBullet(origin.x, origin.y, row,
            (int)CreateBullet.BulletType.Potato, (int)BulletMoveWay.MoveRight, damage);
        if (projectile == null || !projectile.TryGetComponent<Bullet>(out var bullet)) return;
        bullet.Damage = damage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        if (FacingLeft) projectile.transform.Rotate(0f, 180f, 0f);
    }

    public virtual void SuperUpdate()
    {
        if (burstRemaining > 0f)
        {
            burstRemaining = Mathf.Max(0f, burstRemaining - Time.deltaTime);
            if (burstRemaining == 0f && anim != null)
                anim.SetBool("shooting", false);
            return;
        }
        burstCooldown -= Time.deltaTime;
        if (burstCooldown >= 0f) return;
        burstCooldown = 60f;
        burstRemaining = 5f;
        if (anim != null) anim.SetBool("shooting", true);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (board == null || GameAPP.theGameStatus != 0 || mineStatus != PlantStatus.Potato_raised) return;

        var target = DetectFirstZombie();
        if (target != null)
        {
            float distance = Mathf.Abs(target.transform.position.x - transform.position.x);
            thePlantAttackInterval = 0.3f + 1.2f * Mathf.Clamp01(distance / 10f);
        }
        if (burstRemaining <= 0f) return;

        Vector3 muzzle = GetShootOrigin();
        SpawnPotato(muzzle, thePlantRow, attackDamage);
        float angle = Mathf.Cos(burstRemaining * 2f * Mathf.PI) * 45f;
        SpawnBurstPotato(muzzle, angle);
        SpawnBurstPotato(muzzle, -angle);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    private void SpawnBurstPotato(Vector3 muzzle, float angle)
    {
        float radians = (angle + (FacingLeft ? 180f : 0f)) * Mathf.Deg2Rad;
        Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        var projectile = Port41BulletHelper.SpawnDirectionalBullet(muzzle.x, muzzle.y, thePlantRow,
            direction, (int)CreateBullet.BulletType.Potato, attackDamage, rotateRoot: true);
        if (projectile != null && projectile.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.FreeAim = true;
            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
    }

    public virtual void Explode()
    {
        if (board == null) return;
        mineStatus = PlantStatus.Potato_waiting;
        isAshy = false;
        attributeCountdown = 15f;
        if (anim != null) anim.SetTrigger("down");
        ParticleManager.Instance?.SetParticle(8, transform.position, 11);
        GameAPP.PlaySound(47, 0.5f, 1f);
        ScreenShake.TriggerShake(0.15f);
        AoeDamage.SmallBombPotato(transform.position, 1f, zombieLayer, thePlantRow, attackDamage * 270,
            thePlantType, zombie => zombie.KnockBack(1f));
    }

    public override void TakeDamage(int damage)
    {
        if (!isAshy || damage <= 0) base.TakeDamage(damage);
    }

    public override void Crashed()
    {
        if (wasCrushed || TravelRoguePlant.HasCrushProtection(this)) return;
        wasCrushed = true;
        Explode();
    }

    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus == 0 && mineStatus == PlantStatus.Potato_raised
            && BulletHitFilter.TryResolveZombie(collision, out var zombie) && zombie.theZombieRow == thePlantRow
            && Lawnf.InLandStatus(zombie) && !zombie.IsAwaitingVisibleEntrance)
            Explode();
    }
}
