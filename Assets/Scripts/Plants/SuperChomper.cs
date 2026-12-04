using UnityEngine;

public class SuperChomper : Chomper
{
    private int shootType = (int)CreateBullet.BulletType.ZombieBlock1;
    private float healthDecayTimer;

    private GameObject face1;
    private GameObject face2;
    private GameObject face3;
    private GameObject body1;
    private GameObject body2;
    private GameObject body3;

    protected override bool UsesDigestion => false;

    protected virtual float OverhealDecay => 0.05f;

    protected override void Start()
    {
        base.Start();
        face1 = transform.Find("Chomper_face_upper")?.gameObject;
        face2 = transform.Find("Chomper_face_upper1")?.gameObject;
        face3 = transform.Find("Chomper_face_upper2")?.gameObject;
        body1 = transform.Find("Chomper_body")?.gameObject;
        body2 = transform.Find("Chomper_body1")?.gameObject;
        body3 = transform.Find("Chomper_body2")?.gameObject;
        ReplaceSprite();
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0)
            return;

        healthDecayTimer -= Time.deltaTime;
        if (healthDecayTimer >= 0f) return;

        healthDecayTimer = 1f;
        if (thePlantHealth > thePlantMaxHealth)
        {
            thePlantHealth = Mathf.Max(thePlantMaxHealth, thePlantHealth - (int)(thePlantMaxHealth * OverhealDecay));
            ReplaceSprite();
        }
    }

    public override void ChomperSearchZombie(Collider2D collision = null)
    {
        if (!ReadyToBite) return;
        SetAttackRange();
        colliders = Physics2D.OverlapBoxAll(pos, range, 0f, zombieLayer != 0 ? zombieLayer : ~0);
        float leastHealth = float.PositiveInfinity;
        Zombie selected = null;
        foreach (Collider2D hit in colliders)
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target)
                || target.theZombieRow != thePlantRow || target.theStatus == (int)ZombieStatus.Legion_fall
                || !CanBiteTarget(target))
                continue;

            float health = target.theHealth + target.theFirstArmorHealth;
            if (health >= leastHealth) continue;
            leastHealth = health;
            selected = target;
        }

        if (selected == null) selected = FindAttackingZombie();
        if (selected != null) BeginBite(selected);
    }

    public override void BiteEvent()
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target) && !target.isMindControlled)
        {
            Bite(zombie);
            return;
        }
        zombie = null;
        GameAPP.PlaySound(49);
    }

    public virtual void AnimShoot()
    {
        if (board == null || CreateBullet.Instance == null) return;

        Vector3 position = (transform.Find("Shoot") ?? transform).position;
        // Legacy moving way 1 is the rolling ground projectile.
        GameObject shot = CreateBullet.Instance.SetBullet(position.x, position.y, thePlantRow, shootType, 1);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = (int)(attackDamage * 0.4f);
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
    }

    public override void Recover(int health)
    {
        RecoverWithCap(health, System.Math.Min(int.MaxValue, (long)thePlantMaxHealth * 4));
    }

    protected void RecoverWithCap(int health, long cap, bool particle = true)
    {
        if (TravelRogueManager.IsLevel && TravelRogueEquipmentRuntime.Instance != null && health > 0)
            health = Mathf.Max(0, Mathf.RoundToInt(health * TravelRogueEquipmentRuntime.Instance.HealingMultiplier(this)));

        thePlantHealth = (int)System.Math.Min(cap, (long)thePlantHealth + health);
        if (TravelRogueManager.IsLevel && health > 0)
            EventManager.TriggerEvent(GameEvent.OnPlantRecover, this);
        if (particle && board != null && shadow != null)
            CreateParticle.SetParticle(ParticleType.Health, shadow.transform.position + Vector3.up * 0.7f,
                board.VisualRow(thePlantRow));
        ReplaceSprite();
    }

    public override void TakeDamage(int damage)
    {
        damage = Mathf.Min(damage, thePlantMaxHealth / 3);
        base.TakeDamage(damage);
        ReplaceSprite();
    }

    protected void ReplaceSprite()
    {
        bool healthy = thePlantHealth > thePlantMaxHealth * 2 / 3;
        bool damaged = !healthy && thePlantHealth > thePlantMaxHealth / 3;
        body1?.SetActive(healthy);
        face1?.SetActive(healthy);
        body2?.SetActive(damaged);
        face2?.SetActive(damaged);
        body3?.SetActive(!healthy && !damaged);
        face3?.SetActive(!healthy && !damaged);
    }

    protected virtual void Bite(GameObject targetObject)
    {
        Zombie target = targetObject.GetComponent<Zombie>();
        var source = (MixData.PlantType)thePlantType;
        int damage = attackDamage;
        if (target.theFirstArmor == null && target.theHealth <= damage * 2.5f)
        {
            target.TakeSourcedDamage(DamageType.NormalAll, (int)(damage * 2.5f), source);
            Recover(damage * 2);
            shootType = (int)CreateBullet.BulletType.ZombieBlock3;
        }
        else
        {
            if (attributeCountdown <= 0f)
            {
                target.TakeSourcedDamage(DamageType.MaxDamage, 1000000, source);
                Recover((int)System.Math.Min(int.MaxValue, (long)thePlantMaxHealth * 4));
                attributeCountdown = 40f;
            }
            else
            {
                target.TakeSourcedDamage(DamageType.NormalAll, damage, source);
                Recover(damage);
            }
            shootType = Random.Range((int)CreateBullet.BulletType.ZombieBlock1,
                (int)CreateBullet.BulletType.ZombieBlock3);
        }
        GameAPP.PlaySound(49);
        zombie = null;
    }
}
