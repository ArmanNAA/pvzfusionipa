using System.Collections.Generic;
using UnityEngine;

public class Jackbox_a : Zombie
{
    public int wait;

    private bool pausingForPlant;
    private bool landedWhilePaused;
    private bool exploded;

    protected override void Awake()
    {
        base.Awake();
        theStatus = 14;
    }

    public override void SetFreeze(float time)
    {
        if (theStatus == (int)ZombieStatus.Default && !beforeDying) base.SetFreeze(time);
        else SetCold(15f);
    }

    public virtual void AnimPop()
    {
        LoseHeadEvent();
    }

    public virtual void BigJump()
    {
        // The shared controller emits this event. Jackbox_b and Jackbox_c use it for the long jump.
    }
    public virtual void CanAttack()
    {
        if (theStatus == 1 || board == null) return;
        if (anim != null && isAttacking) anim.SetBool("isAttacking", true);
    }
    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public virtual void JumpFail()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || shadow == null) return;
        Vector3 foot = shadow.transform.position;
        foreach (var collider in Physics2D.OverlapBoxAll(foot, new Vector2(1f, 2f), 0f, plantLayer))
        {
            if (!collider.TryGetComponent<Plant>(out var plant) || plant.thePlantRow != theZombieRow
                || !TypeMgr.IsTallNut(plant.thePlantType)) continue;
            float x = plant.shadow != null ? plant.shadow.transform.position.x : plant.transform.position.x;
            if (x >= foot.x) continue;
            GameAPP.PlaySound(64, 0.5f, 1f);
            LoseJumper();
            foot.x = x + 0.5f;
            AdjustPosition(foot);
            return;
        }
    }
    public virtual void LandSound()
    {
        GameAPP.PlaySound(109, 0.5f, 1f);
        if (pausingForPlant)
        {
            if (landedWhilePaused)
            {
                pausingForPlant = false;
                wait = 2;
            }
            landedWhilePaused = true;
        }
        if (wait > 0) wait--;
    }

    public virtual void LoseHeadEvent()
    {
        if (theStatus == 0 || exploded || board == null) return;
        exploded = true;
        Vector2 center = Position + Vector2.up * 0.6f;
        GameAPP.PlaySound(43, 0.5f, 1f);
        ScreenShake.TriggerShake(0.15f);
        ParticleManager.Instance?.SetParticle(42, center, theZombieRow);

        var plants = new HashSet<Plant>();
        var zombies = new HashSet<Zombie>();
        foreach (var contact in Physics2D.OverlapCircleAll(center, 2f, LayerMask.GetMask("Plant", "TorchWood", "Zombie")))
        {
            if (isMindControlled)
            {
                if (BulletHitFilter.TryResolveZombie(contact, out var target) && target != this &&
                    !target.isMindControlled && target.theStatus != 1 &&
                    Mathf.Abs(target.theZombieRow - theZombieRow) <= 1 && zombies.Add(target))
                    target.TakeDamage((int)DamageType.Carred, 1800);
            }
            else if (contact.TryGetComponent<Plant>(out var plant) &&
                     Mathf.Abs(plant.thePlantRow - theZombieRow) <= 1 && !plant.isCaltrop && plants.Add(plant))
            {
                plant.TakeDamage(1000000);
                plant.FlashOnce();
            }
        }
        Die(2);
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        int prevStatus = theStatus;
        base.BodyTakeDamage(theDamage);
        if (prevStatus != 0 && prevStatus != 1 && theStatus == 1)
            LoseHeadEvent();
    }

    public override bool CanAttack(IDamageable target)
    {
        return theStatus == 0 && base.CanAttack(target);
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (theStatus == 0)
            base.OnTriggerStay2D(collision);
    }

    protected override int FirstArmorTakeDamage(int theDamage)
    {
        int absorbed = Mathf.Min(theDamage, theFirstArmorHealth);
        theFirstArmorHealth -= absorbed;
        if (theFirstArmorHealth == 0)
        {
            theFirstArmorType = 0;
            theFirstArmor = null;
        }
        else
            FirstArmorBroken();
        return theDamage - absorbed;
    }

    public virtual void LoseJumper()
    {
        if (theStatus == 1) return;
        theStatus = 0;
        anim?.SetTrigger("walk");
        if (TryGetComponent<Rigidbody2D>(out var body)) body.velocity = Vector2.zero;
    }
    protected override void OnAnimatorMove()
    {
        if (theStatus == 0 && anim != null && GameAPP.theGameStatus == 0 && !isStopped && !isFrozen)
        {
            Vector3 delta = anim.deltaPosition;
            if (Mathf.Abs(delta.x) > 0f)
                transform.position += new Vector3(delta.x, 0f, 0f);
        }
        MoveYUpdate();
    }
    public virtual void PoloUpdate()
    {
        if (theStatus != 14 || isMindControlled || wait != 0 || board == null) return;
        Vector2 foot = Position;
        foreach (var contact in Physics2D.OverlapBoxAll(foot, new Vector2(1f, 2f), 0f, plantLayer))
        {
            if (!contact.TryGetComponent<Plant>(out var plant) ||
                plant.thePlantRow != theZombieRow || plant.isCaltrop || plant.isFly) continue;
            float targetX = plant.shadow != null ? plant.shadow.transform.position.x : plant.transform.position.x;
            if (targetX >= foot.x) continue;
            if (TryGetComponent<Rigidbody2D>(out var body)) body.velocity = Vector2.zero;
            pausingForPlant = true;
            landedWhilePaused = false;
            wait = 2;
            break;
        }
    }

    public virtual void PositionUpdate()
    {
        if (theStatus != 14 || !TryGetComponent<Rigidbody2D>(out var body)) return;
        if (GameAPP.theGameStatus != 0 || isStopped || isFrozen || pausingForPlant)
        {
            body.velocity = Vector2.zero;
            return;
        }
        float direction = isMindControlled ? 1f : -1f;
        float horizontal = direction * theSpeed * (wait > 0 ? 1.7f : 0.8f);
        float vertical = board != null && board.boardTag.isRoof && Position.x < 1.5f
            ? body.velocity.y * 0.22f
            : 0f;
        body.velocity = new Vector2(horizontal, vertical);
    }

    protected override void Start()
    {
        base.Start();
        anim?.SetFloat("jumpSpeed", Random.Range(1.1f, 1.4f));
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (GameAPP.theGameStatus == 0 && theStatus != 1 && theStatus != 20) AdjustPosition();
        if (GameAPP.theGameStatus == 0)
        {
            if (!pausingForPlant)
                PoloUpdate();
            PositionUpdate();
        }
    }
}
