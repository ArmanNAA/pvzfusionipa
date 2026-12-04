using System.Collections.Generic;
using UnityEngine;

public class ThreeCorn : Cornpult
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

    protected override int GetBulletType() => 28;

    protected override GameObject FireShot()
    {
        Bullet b = Shoot1();
        return b != null ? b.gameObject : null;
    }

    public override GameObject AnimShoot2()
    {
        Bullet b = Shoot2();
        return b != null ? b.gameObject : null;
    }
    protected virtual bool DetactiveEnermy()
    {
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z != null && z.theStatus != 1 && !z.isMindControlled && Mathf.Abs(z.theZombieRow - thePlantRow) <= 1 && Thrower.ThrowSearchZombie(z))
                return true;
        }
        return false;
    }
    public virtual void LowerShoot()
    {
        { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 28, 0, _portDmg, thePlantType); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } }
    }
    protected virtual Bullet Shoot1()
    {
        if (board == null) return null;
        Bullet first = null;
        var rows = new HashSet<int>();
        for (int dr = -1; dr <= 1; dr++)
        {
            int r = thePlantRow + dr;
            if (r >= 0 && r < Mathf.Max(1, board.roadNum)) rows.Add(r);
        }
        foreach (int r in rows)
        {
            var targets = Lawnf.GetZombiesByRow(r);
            if (targets != null && targets.Count > 0)
            {
                Zombie t = targets[0];
                var go = Port41BulletHelper.SpawnLobbedBullet(transform.position.x, transform.position.y + 0.5f, r, t.gameObject, GetBulletType(), Port41ContentBootstrap.GetPlantAttackDamage(this, 40), 1.5f, 0.85f, thePlantType);
                if (first == null && go != null) first = go.GetComponent<Bullet>();
            }
        }
        return first;
    }
    protected virtual Bullet Shoot2()
    {
        if (board == null) return null;
        Bullet first = null;
        for (int dr = -1; dr <= 1; dr++)
        {
            int r = thePlantRow + dr;
            if (r < 0 || r >= Mathf.Max(1, board.roadNum)) continue;
            var targets = Lawnf.GetZombiesByRow(r);
            if (targets != null && targets.Count > 0)
            {
                var go = Port41BulletHelper.SpawnLobbedBullet(transform.position.x, transform.position.y + 0.5f, r, targets[0].gameObject, GetBulletType2(), Port41ContentBootstrap.GetPlantAttackDamage(this, 60), 1.5f, 0.85f, thePlantType);
                if (first == null && go != null) first = go.GetComponent<Bullet>();
            }
        }
        return first;
    }
}
