using UnityEngine;

public class PortalCabbage : Cabbage
{
    public AnimationClip attackClip;

    private int shootEvents;
    private float lastAttackSpeed = float.NaN;

    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        if (board == null) return null;
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, null,
            new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f));
        int damage = attackDamage;
        GameObject shot = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, thePlantRow, SearchZombie(),
            GetBulletType(), damage, 1.8f, 0.75f);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = damage;
            bullet.parentPlant = gameObject;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return shot;
    }

    protected override int GetBulletType() => 260;

    protected override void PlantShootUpdate()
    {
        if (thePlantAttackCountDown <= Time.deltaTime && !Shootable())
            shootEvents = 0;
        base.PlantShootUpdate();
    }

    protected override GameObject FireShot()
    {
        if (board == null || GameAPP.theGameStatus != 0)
            return null;

        shootEvents++;
        if (shootEvents < 15)
            return null;

        shootEvents = 0;
        thePlantAttackCountDown = thePlantAttackInterval * 10f;
        return FirePortBullet();
    }

    public override void OnCreate(int theColumn, int theRow)
    {
        if (board != null)
            thePlantAttackInterval = CabbagePotIntervals.IsOnCabbagePot(this) ? 0.67f : 1f;
    }

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow) => OnCreate(newColumn, newRow);
    protected override void OnUpdate()
    {
        if (attackClip == null || anim == null || board == null || GameAPP.theGameStatus != 0)
            return;

        float interval = thePlantAttackInterval / Mathf.Max(0.01f, 1f + attackSpeedAdder);
        float attackSpeed = Mathf.Max(thePlantSpeed, attackClip.length / Mathf.Max(0.04f, interval * 0.95f - 0.06f));
        if (lastAttackSpeed != attackSpeed && HasAttackSpeedParameter())
        {
            lastAttackSpeed = attackSpeed;
            anim.SetFloat("PotShootSpeed", attackSpeed);
        }
    }

    private bool HasAttackSpeedParameter()
    {
        foreach (var parameter in anim.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Float && parameter.name == "PotShootSpeed")
                return true;
        }
        return false;
    }

    public virtual void Shoot1() => AnimShoot();
}

internal static class CabbagePotIntervals
{
    internal static bool IsOnCabbagePot(Plant plant)
    {
        var grid = plant.board?.gridSystem?.GetGrid(plant.thePlantColumn, plant.thePlantRow);
        if (grid == null)
            return false;

        foreach (var occupant in grid.plants)
        {
            if (occupant != null && occupant.thePlantType == (int)MixData.PlantType.CabbagePot)
                return true;
        }
        return false;
    }
}
