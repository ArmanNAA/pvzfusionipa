using UnityEngine;

public class CabbageCaltrop : Caltrop
{
    private int supplyBulletType = -1;
    private int supplyDamage;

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
        EventManager.AddListener_obj(GameEvent.OnBulletHitLand, OnBulletHitObj, this);
    }

    private void OnBulletHitObj(object obj)
    {
        if (!(obj is Bullet bullet) || bullet == null || bullet.isZombieBullet || board == null
            || !isActiveAndEnabled || !this.IsPlantActive() || GameAPP.theGameStatus != 0
            || bullet.theBulletRow != thePlantRow || (int)bullet.fromType == thePlantType
            || (bullet.GetComponentInParent<Board>() ?? Board.Instance) != board)
            return;

        supplyBulletType = bullet.theBulletType;
        supplyDamage = bullet.theBulletDamage;
        OnBulletHitLand();
    }

    private void OnDestroy()
    {
        EventManager.RemoveListener(GameEvent.OnBulletHitLand, OnBulletHitObj);
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    public virtual void AnimSupply()
    {
        int bulletType = supplyBulletType;
        supplyBulletType = -1;
        if (bulletType < 0 || GameAPP.bulletPrefab[bulletType] == null || board == null
            || board != Board.Instance || !this.IsPlantActive() || GameAPP.theGameStatus != 0)
            return;

        Vector3 origin = transform.position + new Vector3(0.4f, 0.3f);
        var target = FindNearestZombieInRange();
        var shot = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, thePlantRow,
            target != null ? target.gameObject : null, bulletType, supplyDamage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return;
        bullet.theBulletDamage = supplyDamage;
        bullet.parentPlant = gameObject;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(Random.Range(3, 5));
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveOwner(this);
        EvolutionFogSystem.UnregisterLightPlant(this);
        if (board != null)
            AoeDamage.SmallBomb(transform.position, 2.0f, LayerMask.GetMask("Zombie"), thePlantRow, Port41ContentBootstrap.GetPlantAttackDamage(this, 300), thePlantType);
    }
    public virtual void OnBulletHitLand()
    {
        var a = anim; if (a != null) a.SetTrigger("supply");
    }
}
