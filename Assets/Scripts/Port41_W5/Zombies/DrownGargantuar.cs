using System.Collections.Generic;
using UnityEngine;

public class DrownGargantuar : Gargantuar
{
    [SerializeField] private List<Transform> changeSprites = new List<Transform>();

    private const int ArmedStatus = (int)ZombieStatus.Gargantuar_withImp;
    public List<GameObject> weapons;

    protected virtual bool UsesLegacyRangedAttack => true;
    protected override bool UsesLegacyImpThrow => false;

    protected override void Start()
    {
        base.Start();
        if (UsesLegacyRangedAttack) theStatus = ArmedStatus;
    }

    public virtual void AnimShoot() => AnimThrow();

    public virtual void CrashPlant()
    {
        if (theStatus == 1 || board == null) return;
        foreach (var plant in Lawnf.Get1x1Plants(Column, theZombieRow))
        {
            if (plant == null) continue;
            CrashPlant(plant, !TypeMgr.UncrashablePlant(plant));
            break;
        }
    }

    public override void CrashPlant(Plant plant, bool crash = true)
    {
        if (!UsesLegacyRangedAttack)
        {
            base.CrashPlant(plant, crash);
            return;
        }
        if (plant == null || TryProtectCrushedPlant(plant)) return;
        if (crash)
        {
            Vector3 position = plant.shadow != null ? plant.shadow.transform.position : plant.transform.position;
            Lawnf.SetWaterSplat((Vector2)position + Vector2.down * 0.4f, Vector2.one * 0.5f, plant.thePlantRow);
            GameAPP.PlaySound(75, 0.5f, 1f);
            plant.Crashed(this);
        }
        else
        {
            plant.FlashOnce();
            plant.TakeDamage(500, (int)DamageType.Crash);
        }
    }

    public virtual void InWater()
    {
        Lawnf.SetWaterSplat(transform.position + Vector3.left * 1.5f, theZombieRow);
        GameAPP.PlaySound(75, 0.5f, 1f);
    }

    protected virtual void SetWeapon(Vector2 position)
    {
        if (GameAPP.theGameStatus != 0 || board == null) return;
        var prefab = Resources.Load<GameObject>(DrownZombie.TridentResource);
        if (prefab == null) return;
        var weapon = Instantiate(prefab, position, Quaternion.identity, board.transform);
        if (!weapon.TryGetComponent<DrownProjectile>(out var projectile))
            projectile = weapon.AddComponent<DrownProjectile>();
        projectile.damage = 0;
        projectile.SetGargantuarWeapon(theZombieRow);
    }

    public override void SetWeapon()
    {
        SetWeapon(Position);
    }

    protected override void BodyTakeDamage(int damage)
    {
        if (!UsesLegacyRangedAttack)
        {
            base.BodyTakeDamage(damage);
            return;
        }
        theHealth -= damage;
        UpdateDamageSprites();
        if (theHealth <= 0f || theHealth >= (theMaxHealth + 1L) / 2L || theStatus != ArmedStatus || isMindControlled || beforeDying)
            return;
        ChangeStatus(0);
        throwPending = true;
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("throw");
        else
            AnimThrow();
    }

    protected override void DieEvent()
    {
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.name == "water")
                sr.sortingOrder = 100;
            else
                sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }
        if (!UsesLegacyRangedAttack)
        {
            GameAPP.PlaySound(43, 0.5f, 1f);
            ParticleManager.Instance?.SetParticle(11, transform.position, theZombieRow);
        }
    }

    private bool throwPending;

    public new virtual Zombie AnimThrow()
    {
        if (!throwPending || isMindControlled || theStatus == 1 || beforeDying) return null;
        throwPending = false;
        if (weapons != null)
        {
            foreach (var weapon in weapons)
                if (weapon != null && weapon.TryGetComponent<SpriteRenderer>(out var renderer)) renderer.enabled = false;
        }
        Vector2 origin = shoot != null ? (Vector2)shoot.position : Position;
        for (int i = 0; i < 4; i++)
            SetWeapon(origin + new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(-0.3f, 0.3f)));
        return null;
    }
    private void UpdateDamageSprites()
    {
        if (changeSprites == null) return;
        foreach (var part in changeSprites)
            if (part != null) Lawnf.ChangeSprite(theHealth, theMaxHealth, part.gameObject);
    }
}
