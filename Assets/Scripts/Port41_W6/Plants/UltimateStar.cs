using System.Collections.Generic;
using UnityEngine;

public class UltimateStar : StarFruit
{
    public Transform star3;
    public GameObject star3Prefab;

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

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        float atkCd = Lawnf.TravelUltimate(8) ? 0.5f : 1.0f;
        if (thePlantAttackInterval > atkCd) thePlantAttackInterval = atkCd;
    }

    protected override int GetBulletType()
    {
        if (CanUseSynergy(3001, 934)) return 250;
        if (CanUseSynergy(3003, 955)) return 251;
        return 49;
    }

    private bool CanUseSynergy(int perk, int companion) =>
        board != null && Lawnf.TravelAdvanced(perk)
        && Lawnf.GetPlantCount(thePlantType, board) >= 6
        && Lawnf.GetPlantCount(companion, board) >= 6;

    protected override GameObject SetBullet(Vector3 origin, Vector2 direction, int bulletType, int damage)
    {
        int tuned = GetBulletDamage();
        var obj = base.SetBullet(origin, direction, bulletType, tuned);
        if (obj != null && bulletType == 250 && obj.TryGetComponent<Bullet_star>(out var star))
            star.BeginLanternShot(direction, false, BulletStatus.Lanternstar_advanced);
        return obj;
    }

    public virtual void AnimStarUpShoot()
    {
        if (board == null) return;
        int dmg = attackDamage;
        for (int i = 0; i < 8; i++)
        {
            float ang = i * 45f;
            Vector2 dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
            Port41BulletHelper.SpawnDirectionalBullet(transform.position.x, transform.position.y + 0.35f, thePlantRow, dir, 49, dmg, 8.5f, false);
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    public virtual void OnStarUp()
    {
        var a = anim; if (a != null) a.SetTrigger("starup");
    }
    public virtual void SetIFVStars()
    {
        if (board != null && CreateBullet.Instance != null)
        {
            var bGo = CreateBullet.Instance.SetBullet(transform.position.x + 0.4f, transform.position.y + 0.3f, thePlantRow, 30, 0);
            if (bGo != null && bGo.TryGetComponent<Bullet>(out var b)) b.theBulletDamage = Port41ContentBootstrap.GetPlantAttackDamage(this, 40);
        }
    }

    public virtual int GetBulletDamage()
    {
        float dmg = attackDamage;
        int attr = this.GetAttributeCount();
        if (attr > 0) dmg += attr * 20;
        dmg *= 1f + Mathf.Max(0f, thePlantSpeed) * 0.05f;
        int ultLvl = Lawnf.TravelUltimateLevel(9);
        if (ultLvl == 2)
        {
            dmg *= 3f;
        }
        else if (ultLvl == 1)
        {
            dmg *= 2f;
            dmg = Mathf.Min(dmg, attackDamage * 100f);
        }
        else
        {
            dmg = Mathf.Min(dmg, attackDamage * 10f);
        }
        if (Lawnf.TravelAdvanced(28))
        {
            int stars = Lawnf.GetPlantCount(thePlantType, board);
            dmg += Lawnf.MultiplyPercent(Mathf.RoundToInt(dmg), stars * 0.5f);
        }
        if (CanUseSynergy(3001, 934))
        {
            int spent = Mathf.Max(0, board.theSun - 15000) / 200;
            board.UseSun(spent);
            dmg += spent * 20;
        }
        return Mathf.Max(1, Mathf.RoundToInt(dmg));
    }

    protected override GameObject SearchZombie()
    {
        if (board == null) return null;
        var z = Lawnf.GetNearestZombie(transform.position, -1, 14f);
        return z != null ? z.gameObject : null;
    }

    public new GameObject Shoot1()
    {
        if (board == null) return null;
        var go = AnimShoot();
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return go;
    }
}
