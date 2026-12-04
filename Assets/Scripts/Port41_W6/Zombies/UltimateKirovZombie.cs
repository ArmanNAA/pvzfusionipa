using System.Collections.Generic;
using UnityEngine;

public class UltimateKirovZombie : Zombie
{
    private const float SkillInterval = 3f;
    private const int TakeoffStatus = (int)ZombieStatus.Spider_raising;
    public GameObject weaponPrefab;
    [SerializeField] private new List<Transform> changeSprites = new List<Transform>();

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = SkillInterval;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying ||
            beforeDying || IsAwaitingVisibleEntrance || theSpeed == 0f || attributeCountDown <= 0f)
            return;

        attributeCountDown -= dt;
        if (attributeCountDown <= 0f)
            AttributeEvent();
    }

    public virtual void AttributeEvent()
    {
        attributeCountDown = SkillInterval;
        if (theStatus != (int)ZombieStatus.Flying || board == null)
            return;

        anim?.SetTrigger("shoot");
        if (board.createZombie == null)
            return;
        for (int row = 0; row < board.roadNum; row++)
            board.createZombie.SetZombie(row, ZombieType.SuperKirov, 9.9f, false);
    }

    public virtual void AnimShoot()
    {
        if (weaponPrefab == null || shoot == null || board == null ||
            GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying)
            return;

        GameObject shot = Instantiate(weaponPrefab, shoot.position, Quaternion.identity, board.transform);
        if (!shot.TryGetComponent<SpiderWeapon>(out var weapon))
        {
            Destroy(shot);
            return;
        }

        weapon.theRow = theZombieRow;
        weapon.isMindControl = isMindControlled;
        weapon.board = board;
        if (shot.TryGetComponent<Renderer>(out var renderer))
            renderer.sortingLayerName = $"bullet{board.VisualRow(theZombieRow)}";
        if (shot.TryGetComponent<Rigidbody2D>(out var body))
            body.velocity = Vector2.right * (towards == 0 ? -4f : 4f);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    public override bool CanAttack(IDamageable target) => false;
    public virtual void CanAttack() => anim?.SetBool("isAttacking", false);

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus == 0 && theStatus == (int)ZombieStatus.Default &&
            collision != null && board != null && !IsAwaitingVisibleEntrance)
        {
            if (!Driver_a.TryCrushBigDoomNut(this, collision))
                CrashLandVehicle(collision, 1f, NoPuncture);
        }
    }

    private static void NoPuncture() { }

    public override void SetFreeze(float time)
    {
        if (theStatus == (int)ZombieStatus.Default)
            base.SetFreeze(time);
    }

    public override void Buttered(float time = 4f, bool sprite = true) { }
    public override void KnockBack(float distance = 1f, int reason = 0) { }
    public override void SetMindControl(bool mustControl = false) { }
    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) => TakeCharredDamage(damage, reportType, fix, damageType);

    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        if (theStatus == TakeoffStatus)
            return 1;
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        return theDamageType == DamageType.MaxDamage ? System.Math.Min(damage, 5000L) : damage;
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        long lightDamageThreshold = 2L * theMaxHealth / 3L;
        if (theStatus == (int)ZombieStatus.Default && theHealth < lightDamageThreshold && board != null && !board.isIZ)
        {
            theHealth = lightDamageThreshold;
            if (anim != null && anim.runtimeAnimatorController != null)
            {
                ChangeStatus(TakeoffStatus);
                anim.SetTrigger("fly");
            }
            else
            {
                ChangeStatus((int)ZombieStatus.Flying);
            }
        }

        long heavyDamageThreshold = theMaxHealth / 3L;
        if (theHealth <= lightDamageThreshold)
        {
            foreach (Transform part in changeSprites)
                if (part != null && part.TryGetComponent<Renderer>(out var renderer))
                    renderer.enabled = false;
            bool heavyDamage = theHealth < heavyDamageThreshold;
            if (transform.childCount > 0 && transform.GetChild(0).TryGetComponent<Renderer>(out var damaged))
                damaged.enabled = !heavyDamage;
            if (transform.childCount > 1 && transform.GetChild(1).TryGetComponent<Renderer>(out var broken))
                broken.enabled = heavyDamage;
        }
    }

    public override void Die(int reason = 0) => base.Die(reason == 1 ? 1 : 2);

    protected override void DieEvent()
    {
        GameAPP.PlaySound(43, 0.5f, 1f);
        ParticleManager.Instance?.Spawn(ParticleType.MachineExplode, (Vector3)Position + Vector3.up * 0.6f, 11);
    }
}
