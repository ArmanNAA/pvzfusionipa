using System.Collections.Generic;
using UnityEngine;

public class Kirov_a : Zombie, IAirCrashable
{
    [SerializeField] private List<Transform> changeSprites = new List<Transform>();
    private GameObject standardBomb;
    private float crashCount;

    protected virtual float CrashNeedCount => 20f;

    protected override void Awake()
    {
        base.Awake();
        EnsureTriggerBoxCollider(new Vector2(0.2f, 2.5f), new Vector2(4.2f, 2.4f));
        attributeCountDown = 1.5f;
        theStatus = 10;
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus != 10 || beforeDying) return;
        attributeCountDown -= Time.deltaTime;
        if (attributeCountDown <= 0f)
        {
            attributeCountDown = 1.5f;
            AttributeEvent();
        }
    }

    public virtual void AnimShoot()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || beforeDying || shoot == null || board == null) return;
        if (standardBomb == null)
            standardBomb = Resources.Load<GameObject>("items/KirovBomb");
        if (standardBomb == null) return;
        anim?.SetTrigger("shoot");
        var instance = Instantiate(standardBomb, shoot.position, Quaternion.identity, board.transform);
        if (!instance.TryGetComponent<KirovBomb>(out var bomb))
            bomb = instance.AddComponent<KirovBomb>();
        bomb.bombRow = theZombieRow;
        bomb.bombDamage = 500;
        bomb.fromHypno = isMindControlled;
        bomb.damageType = DamageType.JackboxExplode;
        if (instance.TryGetComponent<Renderer>(out var sprite))
            sprite.sortingLayerName = $"bullet{board.VisualRow(theZombieRow)}";
    }

    protected void DropBomb(GameObject prefab, Transform muzzle, int damage, DamageType type)
    {
        if (prefab == null || muzzle == null || board == null) return;
        var instance = Instantiate(prefab, muzzle.position, Quaternion.identity, board.transform);
        if (!instance.TryGetComponent<KirovBomb>(out var bomb))
            bomb = instance.AddComponent<KirovBomb>();
        bomb.bombRow = theZombieRow;
        bomb.bombDamage = damage;
        bomb.fromHypno = isMindControlled;
        bomb.damageType = type;
        if (instance.TryGetComponent<Renderer>(out var sprite))
            sprite.sortingLayerName = $"bullet{board.VisualRow(theZombieRow)}";
    }

    public virtual void AttributeEvent()
    {
        if (beforeDying || theStatus != 10) return;
        int mask = isMindControlled ? LayerMask.GetMask("Zombie") : LayerMask.GetMask("Plant", "TorchWood");
        foreach (var contact in Physics2D.OverlapBoxAll(Position, Vector2.one, 0f, mask))
        {
            bool hasTarget;
            if (isMindControlled)
                hasTarget = BulletHitFilter.TryResolveZombie(contact, out var zombie)
                    && !zombie.isMindControlled && zombie.theZombieRow == theZombieRow
                    && Lawnf.InPcLandStatus(zombie.theStatus);
            else
                hasTarget = contact.TryGetComponent<Plant>(out var plant) && plant.thePlantRow == theZombieRow
                    && !TypeMgr.IsPickaxeStar(plant.thePlantType);
            if (!hasTarget) continue;
            AnimShoot();
            GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
            break;
        }
    }

    public virtual void CanAttack()
    {
        isAttacking = false;
    }

    public override bool CanAttack(IDamageable target) => false;

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (theStatus != 10)
            base.OnTriggerStay2D(collision);
    }

    public virtual void CrashEvent()
    {
        if (board != null)
            Die(2);
    }

    public virtual void OnCrash(float value = 0f)
    {
        if (beforeDying || theStatus == 1) return;
        crashCount += value;
        if (crashCount < CrashNeedCount) return;
        beforeDying = true;
        if (TryGetComponent<Collider2D>(out var contact)) contact.enabled = false;
        GameAPP.PlaySound(83, 1f, 1f);
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("crash");
        else
            CrashEvent();
    }

    public void OnAirCrash()
    {
        OnCrash(CrashNeedCount);
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        if (changeSprites != null && changeSprites.Count > 0)
        {
            foreach (var obj in changeSprites)
                if (obj != null) Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), obj.gameObject);
        }
        else
        {
            Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
        }
    }

    protected override void DieEvent()
    {
        GameAPP.PlaySound(43, 0.5f, 1f);
        ParticleManager.Instance?.Spawn((ParticleType)34, Position + Vector2.up * 1.5f, 11);
    }
}
