using System.Collections.Generic;
using UnityEngine;

public class DrownCatapultZombie : CatapultZombie
{
    private const string WeaponResource = "Zombies/Zombie_drown/weapon";
    private static readonly int ShootingParameter = Animator.StringToHash("shooting");

    public List<GameObject> weapons;
    public List<GameObject> weapons2;
    public List<GameObject> damaged;

    [SerializeField] private List<Transform> changeSprites;

    protected virtual bool HasTravelRangeBonus => Lawnf.TravelDebuff(17);
    protected virtual int WeaponsPerShot => Lawnf.TravelDebuff(16) ? 20 : 4;

    protected override void Awake()
    {
        base.Awake();
        basketballNum = 2;
        if (shoot == null) shoot = transform.Find("Shoot");
    }

    protected override void CataUpdate()
    {
        if (board == null || isMindControlled || beforeDying || basketballNum <= 0)
        {
            SetShooting(false);
            return;
        }

        float rangeBonus = HasTravelRangeBonus ? 3f : 0f;
        if (transform.position.x < CatapultTargeting.ReleaseBoundary(board) + rangeBonus)
            SearchPlantUpdate();
        else
            SetShooting(false);
    }

    public override void SearchPlantUpdate()
    {
        bool hasTarget = GameAPP.theGameStatus == 0 &&
            CatapultTargeting.FindRearPlant(board, theZombieRow, transform.position.x) != null;
        SetShooting(hasTarget);
    }

    private void SetShooting(bool value)
    {
        if (shooting == value) return;
        shooting = value;
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetBool(ShootingParameter, value);
    }

    // CatapultZombie.AnimShoot is nonvirtual in both overlays. The imported
    // Drownpult clips invoke this event on the concrete component.
    public new void AnimShoot()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || beforeDying || basketballNum <= 0) return;
        basketballNum--;

        if (!isMindControlled && shoot != null)
        {
            Vector2 origin = shoot.position;
            int count = WeaponsPerShot;
            for (int i = 0; i < count; i++)
                SetWeapon(origin + new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(-0.3f, 0.3f)));
        }

        GameAPP.PlaySound(101, 0.5f, 1f);
        if (basketballNum == 0)
        {
            DestoryWeapon2();
            SetShooting(false);
        }
    }

    public virtual void AnimRelodeOver()
    {
        DestroyWeaponVisuals(weapons);
    }

    public virtual void DestoryWeapon2()
    {
        DestroyWeaponVisuals(weapons2);
    }

    private static void DestroyWeaponVisuals(List<GameObject> visuals)
    {
        if (visuals == null) return;
        foreach (var visual in visuals)
        {
            if (visual != null) Destroy(visual);
        }
        visuals.Clear();
    }

    public virtual void SetWeapon(Vector2 position)
    {
        if (GameAPP.theGameStatus != 0) return;
        var projectile = SpawnDrownWeapon<DrownProjectile>(position);
        if (projectile != null) projectile.horizontal = true;
    }

    protected T SpawnDrownWeapon<T>(Vector3 position) where T : DrownProjectile
    {
        if (board == null) return null;
        var prefab = Resources.Load<GameObject>(WeaponResource);
        if (prefab == null) return null;

        var instance = Instantiate(prefab, position, Quaternion.identity, board.transform);
        if (!instance.TryGetComponent<T>(out var projectile))
        {
            projectile = instance.AddComponent<T>();
            projectile.damage = 0;
        }

        // Both versions of DrownProjectile use this initializer to set their
        // private collision row and enter the compatible projectile path.
        projectile.SetGargantuarWeapon(theZombieRow);
        projectile.big = false;
        return projectile;
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        if (theHealth < theMaxHealth / 2 && changeSprites != null)
        {
            foreach (var part in changeSprites)
            {
                if (part == null) continue;
                if (part.TryGetComponent<SpriteRenderer>(out var sprite)) sprite.enabled = false;
                if (part.childCount > 0) part.GetChild(0).gameObject.SetActive(true);
            }
        }
        if (theHealth <= 0f) Die(2);
    }

    protected override int FirstArmorTakeDamage(int theDamage)
    {
        if (theDamage >= theFirstArmorHealth)
        {
            int excess = theDamage - theFirstArmorHealth;
            theFirstArmorHealth = 0;
            theFirstArmorType = 0;
            theFirstArmor = null;
            return excess;
        }

        theFirstArmorHealth -= theDamage;
        FirstArmorBroken();
        return 0;
    }

    protected virtual void FirstArmorBroken()
    {
        if (theFirstArmor == null || theFirstArmorHealth > theFirstArmorMaxHealth * 2 / 3) return;
        bool heavilyDamaged = theFirstArmorHealth < theFirstArmorMaxHealth / 3;
        if (theFirstArmor.TryGetComponent<SpriteRenderer>(out var sprite)) sprite.enabled = false;
        Transform armor = theFirstArmor.transform;
        if (armor.childCount > 0) armor.GetChild(0).gameObject.SetActive(!heavilyDamaged);
        if (armor.childCount > 1) armor.GetChild(1).gameObject.SetActive(heavilyDamaged);
    }

    public override void KillByCaltrop()
    {
        if (theStatus == 1 || beforeDying) return;
        beforeDying = true;
        SetShooting(false);
        if (anim != null && anim.runtimeAnimatorController != null)
        {
            anim.SetTrigger("shake");
            anim.SetTrigger("GoDie");
        }
        if (TryGetComponent<Collider2D>(out var collider)) collider.enabled = false;
        Invoke(nameof(DieAfterPuncture), 2f);
    }

    private void DieAfterPuncture()
    {
        Die(2);
    }

    public override void Buttered(float time = 4f, bool sprite = true)
    {
        if (!Lawnf.TravelDebuff(16)) base.Buttered(time, sprite);
    }

    public override void SetFreeze(float time)
    {
        if (!Lawnf.TravelDebuff(16)) base.SetFreeze(time);
    }

    public override void SetCold(float time)
    {
        if (!Lawnf.TravelDebuff(16)) base.SetCold(time);
    }
}

internal static class CatapultTargeting
{
    internal static float ReleaseBoundary(Board board)
    {
        // PC Board.boardMaxX is the last column center plus 2.35.
        int lastColumn = board.columnNum - 1;
        float lastColumnX = board.SceneLayout?.WorldX(lastColumn) ?? Lawnf.GetBoxXFromColumn(lastColumn);
        return lastColumnX + 2.35f - 2f;
    }

    internal static Plant FindRearPlant(Board board, int row, float vehicleX)
    {
        if (board == null || board.plantArray == null) return null;

        float rearX = float.MaxValue;
        Plant target = null;
        foreach (var entry in board.plantArray)
        {
            if (entry == null || !entry.activeInHierarchy || !entry.TryGetComponent<Plant>(out var plant)) continue;
            float x = plant.transform.position.x;
            if (plant.thePlantRow != row || plant.thePlantHealth <= 0 || x > vehicleX || x >= rearX ||
                plant.isFly || TypeMgr.IsCaltrop(plant.thePlantType) || TypeMgr.IsPickaxeStar(plant.thePlantType))
                continue;

            rearX = x;
            target = plant;
        }
        return target;
    }
}
