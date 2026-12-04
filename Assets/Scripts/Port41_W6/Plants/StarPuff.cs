using System.Collections.Generic;
using UnityEngine;

public class StarPuff : StarFruit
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

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        if (board == null) return null;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 20);
        Transform shootTr = transform.Find("Shoot");
        if (shootTr == null) shootTr = transform.Find("shoot");
        Vector3 pos = shootTr != null ? shootTr.position : (transform.position + new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f));
        Vector2[] dirs = new Vector2[] { Vector2.right, new Vector2(0.707f, 0.707f), Vector2.up, new Vector2(-0.707f, 0.707f), new Vector2(0.707f, -0.707f) };
        GameObject first = null;
        foreach (var d in dirs)
        {
            var g = Port41BulletHelper.SpawnDirectionalBullet(pos.x, pos.y, thePlantRow, d, 30, dmg, 7.5f, false);
            if (first == null) first = g;
        }
        GameObject go = first;
        GameAPP.PlaySound(Random.Range(3, 5));
        return go;
    }

    protected override int GetBulletType() => 30;

    protected override GameObject FireShot() => FirePortBullet();
}
