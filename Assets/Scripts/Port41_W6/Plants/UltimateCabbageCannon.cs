using System.Collections.Generic;
using UnityEngine;

public class UltimateCabbageCannon : CabbageCannon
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
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override GameObject FireShot() { if (board == null) return null; int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); var _portGo = Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 28, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); return _portGo; }

    protected override Bullet Shoot1()
    {
        Zombie primary = ThrowerSearchZombie();
        if (primary == null) return null;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 260);
        int extraShots = Lawnf.TravelUltimate(36) ? 3 : 2;
        if (Lawnf.TravelUltimate(37) && Random.Range(0, 10) == 0 && board != null)
        {
            new BoardAction(board).CreateCherryExplode(primary.transform.position, primary.theZombieRow, damage: dmg * 2);
            new BoardAction(board).CreateFireLine(primary.theZombieRow, dmg);
        }
        GameAPP.PlaySound(145, 0.5f, 1f);
        Bullet first = null;
        Vector3 origin = GetPositon((Vector2)transform.position);
        var allZ = Lawnf.GetAllZombies(board);
        for (int i = 0; i < extraShots; i++)
        {
            Zombie target = (i == 0 || allZ.Count == 0) ? primary : allZ[Random.Range(0, allZ.Count)];
            if (target == null || target.theStatus == 1) target = primary;
            GameObject go = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, thePlantRow, target.gameObject, GetBulletType(), dmg, 2.2f, flightTime);
            if (go != null && go.TryGetComponent<Bullet>(out var b))
            {
                if (first == null) first = b;
            }
        }
        if (Lawnf.TravelAdvanced(0x2EF4))
        {
            InGameText.Instance?.ShowText("究极卷心菜蓄力连射", 1.5f);
        }
        return first;
    }

    public virtual Zombie ThrowerSearchZombie()
    {
        Zombie best = null;
        float bestX = -999f;
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z != null && Thrower.ThrowSearchZombie(z) && z.transform.position.x > bestX)
            {
                bestX = z.transform.position.x;
                best = z;
            }
        }
        return best;
    }
}

