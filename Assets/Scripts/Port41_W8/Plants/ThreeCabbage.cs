using System.Collections.Generic;
using UnityEngine;

public class ThreeCabbage : Cabbage
{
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

    protected override void Start()
    {
        base.Start();
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        if (board == null) return null;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40);
        Transform shootTr = transform.Find("Shoot");
        if (shootTr == null) shootTr = transform.Find("shoot");
        Vector3 pos = shootTr != null ? shootTr.position : (transform.position + new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f));
        Zombie tz = FindNearestZombieInRange(14f, false) ?? FindNearestZombieInRange(16f, true);
        GameObject targetGo = tz != null ? tz.gameObject : null;
        int targetRow = tz != null ? tz.theZombieRow : thePlantRow;
        GameObject go = Port41BulletHelper.SpawnLobbedBullet(pos.x, pos.y, targetRow, targetGo, GetBulletType(), dmg, 1.8f, 0.75f);
        if (go != null && go.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = dmg;
            bullet.parentPlant = gameObject;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return go;
    }

    protected override int GetBulletType() => 242;

    protected override GameObject FireShot() => FirePortBullet();

    protected virtual bool DetactiveEnermy()
    {
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z != null && z.theStatus != 1 && !z.isMindControlled && Mathf.Abs(z.theZombieRow - thePlantRow) <= 1 && Thrower.ThrowSearchZombie(z))
                return true;
        }
        return false;
    }
    public override void OnCreate(int theColumn, int theRow)
    {
        PotEffects.CabbagePotEffect(this);
    }
    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        PotEffects.CabbagePotEffect(this);
    }
    public virtual void Shoot1() { FirePortBullet(); }
}
