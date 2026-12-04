using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class PeaMelon : Melonpult
{
    private const int ShotsPerBounce = 4;

    public int BounceCount = 15;
    public float PeaHorizontalSpeed = 12f;
    public Transform PeaHead;

    private bool attackInProgress;
    private bool bouncing;
    private bool headThrown;
    private int airborneShots;
    public int BouncesCompleted { get; private set; }

    protected override void PlantShootUpdate()
    {
        if (this is PeaCabbage)
        {
            base.PlantShootUpdate();
            return;
        }

        thePlantAttackCountDown -= Time.deltaTime * thePlantSpeed;
        if (attackInProgress || headThrown || thePlantAttackCountDown > 0f || !DetactiveEnermy())
            return;

        thePlantAttackCountDown = thePlantAttackInterval;
        attackInProgress = true;
        if (BouncesCompleted >= Mathf.Max(0, BounceCount))
        {
            if (anim != null && anim.runtimeAnimatorController != null) anim.SetTrigger("throwHead");
            else AnimThrowHead();
        }
        else if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("shoot");
        else
        {
            AnimShoot();
            for (int i = 0; i < ShotsPerBounce; i++) AnimFirePea();
            AnimBounceOver();
        }
    }

    protected override int GetBulletType() => 264;
    public virtual int GetHeadBulletType() => 265;
    public virtual PlantType GetBasePlantType() => PlantType.Melonpult;

    protected override Bullet Shoot1()
    {
        if (board == null || !this.IsPlantActive() || isCrashed || bouncing || headThrown
            || BouncesCompleted >= Mathf.Max(0, BounceCount)) return null;

        attackInProgress = true;
        bouncing = true;
        airborneShots = 0;
        if (GetProtectingPumpkin()?.thePlantType == (int)PlantType.MelonPumpkin)
            MelonShoot();
        return null;
    }

    public virtual void AnimBounceOver()
    {
        if (bouncing) BouncesCompleted++;
        bouncing = false;
        attackInProgress = false;
    }

    public virtual void AnimFirePea()
    {
        if (board == null || !this.IsPlantActive() || isCrashed || !bouncing || headThrown
            || airborneShots >= ShotsPerBounce) return;

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.35f));
        Bullet shot = SpawnProjectile(origin, GetBulletType());
        if (shot == null) return;

        SetPeaTrajectory(shot, origin);
        UniqueEffect(shot);
        airborneShots++;
        GameAPP.PlaySound(Random.Range(3, 5));
    }

    private void SetPeaTrajectory(Bullet bullet, Vector2 start)
    {
        Plant umbrella = FindUmbrella(start);
        Vector2 targetVelocity = Vector2.zero;
        int lastColumn = board.EnsureGridSystem().ColumnCount - 1;
        float lastX = board.SceneLayout?.WorldX(lastColumn) ?? Lawnf.GetBoxXFromColumn(lastColumn);
        float lastY = board.SceneLayout?.HeightAtX(thePlantRow, lastX) ?? Lawnf.GetBoxYFromRow(thePlantRow);
        Vector2 end = new Vector2(lastX, lastY + 0.5f);
        if (umbrella != null)
        {
            end = (Vector2)(umbrella.shadow != null ? umbrella.shadow.transform.position : umbrella.transform.position)
                + Vector2.up * 0.75f;
        }
        else
        {
            Zombie zombie = ThrowerSearchZombie();
            if (BulletHitFilter.TryGetAimPoint(zombie, out var aim))
            {
                end = aim;
                if (zombie.TryGetComponent<Rigidbody2D>(out var body)) targetVelocity = body.velocity;
            }
        }

        float time = Mathf.Max(0.3f, (end.x - start.x) / Mathf.Max(1f, Mathf.Max(1f, PeaHorizontalSpeed) - targetVelocity.x));
        float gravity = 2f * Mathf.Max(0.05f, start.y - end.y - targetVelocity.y * time) / (time * time);
        float vx = (end.x - start.x) / time + targetVelocity.x;
        bullet.Vx = vx;
        bullet.Vy = 0f;
        bullet.g = gravity / 4f;
        if (umbrella != null)
        {
            bullet.ThrowTo(umbrella, start, time);
            bullet.StartCoroutine(RunHeadFlight(bullet, time));
            return;
        }

        var mover = bullet.GetComponent<Port41LobbedBulletMover>() ?? bullet.gameObject.AddComponent<Port41LobbedBulletMover>();
        mover.InitFragmentFlight(bullet, new Vector2(vx, 0f), Vector2.down * gravity);
    }

    public virtual void AnimThrowHead()
    {
        if (board == null || !this.IsPlantActive() || isCrashed || headThrown
            || BouncesCompleted < Mathf.Max(0, BounceCount))
        {
            if (!headThrown) attackInProgress = false;
            return;
        }

        Vector3 origin = PeaHead != null ? PeaHead.position
            : Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.35f, 0.45f));
        Bullet shot = SpawnProjectile(origin, GetHeadBulletType());
        if (shot == null)
        {
            attackInProgress = false;
            return;
        }

        if (PeaHead != null && shot.transform.childCount > 0)
            shot.transform.GetChild(0).localScale = PeaHead.lossyScale;
        headThrown = true;
        bouncing = false;
        if (PeaHead != null) PeaHead.gameObject.SetActive(false);
        SetHeadTrajectory(shot, origin);
        GameAPP.PlaySound(Random.Range(3, 5));
    }

    private Bullet SpawnProjectile(Vector3 origin, int type)
    {
        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, type,
            (int)BulletMoveWay.Throw, attackDamage, thePlantType);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.parentPlant = gameObject;
        bullet.Damage = attackDamage;
        PotEffects.MelonPotEffect(this, bullet);
        return bullet;
    }

    public virtual void SetHeadTrajectory() => AnimThrowHead();

    protected virtual void SetHeadTrajectory(Bullet bullet, Vector3 start)
    {
        Plant umbrella = FindUmbrella(start);
        if (umbrella != null)
            bullet.ThrowTo(umbrella, start, flightTime);
        else
        {
            Zombie zombie = ThrowerSearchZombie();
            if (zombie != null) bullet.ThrowTo(zombie, start, flightTime);
            else bullet.ThrowToNull(start, flightTime);
        }
        bullet.StartCoroutine(RunHeadFlight(bullet, flightTime));
    }

    private static IEnumerator RunHeadFlight(Bullet bullet, float duration)
    {
        if (bullet.TryGetComponent<Collider2D>(out var collider)) collider.enabled = false;
        var fixedStep = new WaitForFixedUpdate();
        for (float remaining = Mathf.Max(0.25f, duration) + Time.fixedDeltaTime;
            bullet != null && !bullet.hasHitTarget && remaining > 0f;)
        {
            yield return fixedStep;
            if (bullet == null || GameAPP.theGameStatus != 0) continue;
            bullet.JumpUpdate();
            remaining -= Time.fixedDeltaTime;
        }
    }

    public virtual void OnHeadImpact()
    {
        if (!headThrown || isCrashed || thePlantHealth <= 0 || board == null || board.createPlant == null) return;

        Board field = board;
        int column = thePlantColumn;
        int row = thePlantRow;
        int health = thePlantHealth;
        int shield = shieldHealth;
        float speed = thePlantSpeed;
        float nextAttack = thePlantAttackCountDown;
        var state = this.GetExtraState();
        var damageAdders = new Dictionary<int, float>(state.damageAdders);
        var healthAdders = new Dictionary<int, float>(state.healthAdders);
        int newType = (int)GetBasePlantType();

        headThrown = false;
        Die((int)DieReason.ByDisMix);
        GameObject replacement = field.createPlant.SetPlant(column, row, newType, isFreeSet: true);
        if (replacement == null || !replacement.TryGetComponent<Plant>(out var plant)) return;

        plant.GetExtraState().theLevel = state.theLevel;
        plant.starUp = starUp;
        plant.shieldHealth = shield;
        foreach (var modifier in damageAdders) plant.ModifyDamage(modifier.Key, modifier.Value);
        foreach (var modifier in healthAdders) plant.ModifyHealth(modifier.Key, modifier.Value);
        plant.ModifySpeed(PlantSpeedAdder.Self, speed - plant.thePlantSpeed);
        plant.thePlantHealth = Mathf.Min(health, plant.thePlantMaxHealth);
        plant.thePlantAttackCountDown = nextAttack;
        plant.UpdateText();
        ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, plant.transform.position + Vector3.up * 0.5f, row);
    }
}
