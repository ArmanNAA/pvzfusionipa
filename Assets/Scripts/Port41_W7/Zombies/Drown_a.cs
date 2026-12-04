using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Drown_a : Zombie
{
    private const string WeaponResource = "Zombies/Zombie_drown/weapon";
    protected SpriteRenderer r_first;

    protected override void Awake()
    {
        base.Awake();
        theStatus = 30;
        attributeCountDown = Random.Range(6, 9);
        if (theFirstArmor != null) r_first = theFirstArmor.GetComponent<SpriteRenderer>();
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || attributeCountDown <= 0f) return;
        attributeCountDown = Mathf.Max(0f, attributeCountDown - Time.deltaTime);
        if (attributeCountDown == 0f) AttributeEvent();
    }

    public virtual void AnimShoot() => AnimThrow();

    public virtual void AttributeEvent()
    {
        if (isMindControlled) return;
        ChangeStatus(0);
        anim?.SetTrigger("throw");
    }

    protected bool CanThrow => GameAPP.theGameStatus == 0 && theStatus != 1 &&
        !isMindControlled && !beforeDying && board != null && shoot != null && shadow != null;

    public virtual void AnimThrow()
    {
        if (!CanThrow) return;
        var projectile = GetDrownWeapon();
        foreach (var target in GetThrowTargets())
        {
            AimTrident(projectile, target, 0);
            break;
        }
    }

    protected IEnumerable<Plant> GetThrowTargets()
    {
        float frontX = shadow.transform.position.x - 6f;
        for (int column = 0; column < board.columnNum; column++)
        {
            foreach (Plant plant in Lawnf.Get1x1Plants(column, theZombieRow))
            {
                if (plant == null || plant.thePlantHealth <= 0 || plant.isPumpkin || plant.isFly ||
                    TypeMgr.IsPot(plant) || plant.shadow == null || plant.shadow.transform.position.x >= frontX)
                    continue;
                yield return plant;
                break;
            }
        }
    }

    protected void AimTrident(DrownProjectile projectile, Plant target, int bonus)
    {
        if (projectile == null) return;
        projectile.damage += bonus;
        if (projectile is DrownVolleyProjectile volley)
            volley.AimAt(shoot.position, target);
        else
            projectile.SetTarget(shoot.position, target);
    }

    public virtual DrownProjectile GetDrownWeapon()
    {
        if (board == null || shoot == null) return null;
        var prefab = Resources.Load<GameObject>(WeaponResource);
        if (prefab == null) return null;
        var weapon = Instantiate(prefab, shoot.position, Quaternion.Euler(0f, 0f, -17f), board.transform);
        var projectile = weapon.AddComponent<DrownVolleyProjectile>();
        projectile.Launch(board, theZombieRow);
        return projectile;
    }

    protected virtual bool LeavesBrokenArmor => false;

    protected override int FirstArmorTakeDamage(int theDamage)
    {
        int remaining = theDamage - theFirstArmorHealth;
        if (remaining < 0)
        {
            theFirstArmorHealth -= theDamage;
            FirstArmorBroken();
            return 0;
        }

        if (!LeavesBrokenArmor && theFirstArmor != null)
            Destroy(theFirstArmor);
        theFirstArmor = null;
        theFirstArmorHealth = 0;
        theFirstArmorType = 0;
        return remaining;
    }

    public virtual void FirstArmorBroken()
    {
        if (r_first == null || theFirstArmorMaxHealth <= 0) return;
        float ratio = (float)theFirstArmorHealth / theFirstArmorMaxHealth;
        r_first.enabled = ratio > 2f / 3f;
        Transform armor = r_first.transform;
        if (armor.childCount > 0)
            armor.GetChild(0).gameObject.SetActive(ratio <= 2f / 3f && ratio >= 1f / 3f);
        if (armor.childCount > 1)
            armor.GetChild(1).gameObject.SetActive(ratio < 1f / 3f);
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        bool hadArm = !isLoseHand;
        base.BodyTakeDamage(theDamage);
        if (hadArm && isLoseHand) ChangeArmSpirte();
    }

    public virtual void ChangeArmSpirte()
    {
        foreach (Transform part in transform)
        {
            if (part.CompareTag("ZombieArmUpper")) ChangeArmSpirte(part.gameObject);
        }
    }

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null) return;
        if (arm.TryGetComponent<SpriteRenderer>(out var sprite)) sprite.enabled = false;
        if (arm.transform.childCount > 0) arm.transform.GetChild(0).gameObject.SetActive(true);
    }
}

internal sealed class DrownVolleyProjectile : DrownProjectile
{
    private Board owner;
    private Rigidbody2D body;
    private float acceleration = -10f;
    private float lifetime;
    private bool finished;

    internal void Launch(Board board, int row)
    {
        owner = board;
        theRow = row;
        damage = 0;
        theHealth = 0;
        body = GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.gravityScale = 0f;
            body.velocity = new Vector2(-10f, 5f);
        }

        var sorting = gameObject.GetComponent<SortingGroup>();
        if (sorting == null) sorting = gameObject.AddComponent<SortingGroup>();
        sorting.sortingLayerName = $"bullet{board.VisualRow(row)}";
    }

    internal void AimAt(Vector2 start, Plant target)
    {
        if (body == null || target == null || target.shadow == null) return;
        targetPlant = target;
        acceleration = Physics2D.gravity.y * 1.5f;
        body.velocity = Lawnf.CalculateProjectileWithGravity(start,
            (Vector2)target.shadow.transform.position + Vector2.up * 0.5f, 1.5f, -acceleration);
    }

    protected override void Start()
    {
        if (TryGetComponent<Animator>(out var animator)) animator.enabled = true;
    }

    protected override void Update()
    {
        if (GameAPP.theGameStatus != 0 || finished) return;
        lifetime += Time.deltaTime;
        Vector2 position = transform.position;
        if (!land && Mouse.Instance != null && position.y < Mouse.Instance.GetLandY(position.x, theRow))
        {
            land = true;
            if (body != null) body.velocity = Vector2.zero;
            Die();
        }
        if (lifetime > 3f) Die();
    }

    protected override void OnFixedUpdate()
    {
        if (GameAPP.theGameStatus != 0 || finished || land || body == null) return;
        body.velocity += Vector2.up * (acceleration * Time.fixedDeltaTime);
        body.rotation = Lawnf.GetRotateFromSpeed(body.velocity).eulerAngles.z + 180f;
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || finished || land || collision == null ||
            !collision.TryGetComponent<Plant>(out var plant) || plant.board != owner ||
            plant.thePlantHealth <= 0 || plant.thePlantRow != theRow || plant.isFly ||
            (targetPlant != null && plant != targetPlant))
            return;

        int hitDamage = damage + Mathf.Max(60, (int)(plant.thePlantHealth * 0.2d));
        if (owner != null)
        {
            foreach (var zombie in Lawnf.GetAllZombies(owner))
            {
                if (zombie.theZombieType != 218 || zombie.theStatus == 1 || zombie.isMindControlled) continue;
                hitDamage *= 3;
                break;
            }
            if (owner.ActiveBigDrownProjectiles > 0) hitDamage *= 3;
        }
        if (plant.thePlantType is 916 or 923) hitDamage /= 4;
        if (Lawnf.EveBalaced()) hitDamage = 20;
        plant.TakeDamage(hitDamage);
        plant.FlashOnce();
        EffectManager.SetEffect(plant, EffectType.Wet, 5f);
        Die();
    }

    protected override void OnDeath()
    {
        finished = true;
        Destroy(gameObject);
    }
}
