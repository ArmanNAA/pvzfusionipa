using Cysharp.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;

public class UltimateJalaGatling : Shooter
{
    private bool IsEntering => flashCountDown > 0f;
    private readonly float FanAngle = 18f;
    private readonly float NormalBulletSpeed = 6f;
    private readonly float DragonBulletSpeed = 9f;
    private bool dragonMode;
    public SpriteRenderer back;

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

    protected override GameObject FireShot()
    {
        Bullet b = Shoot1();
        return b != null ? b.gameObject : null;
    }

    public virtual async void BulletUpdate(Bullet bullet)
    {
        if (bullet == null) return;
        var token = this.GetCancellationTokenOnDestroy();
        while (bullet != null && bullet.gameObject.activeInHierarchy)
        {
            if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow()) return;
            if (bullet == null || !bullet.gameObject.activeInHierarchy) return;
            if (bullet.TryGetComponent<Rigidbody2D>(out var rb))
            {
                float r = rb.rotation + (dragonMode ? 15f : 0f) * Time.fixedDeltaTime;
                rb.rotation = r;
            }
        }
    }
    protected virtual BulletMoveWay GetBulletMoveWay()
    {
        return dragonMode ? BulletMoveWay.Free : BulletMoveWay.MoveRight;
    }
    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
    public override bool OnClicked(Mouse mouse)
    {
        { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 107, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } }
        var a = anim; if (a != null) a.SetTrigger("shoot");
        return true;
    }
    public virtual Bullet Shoot1()
    {
        if (board == null || IsEntering) return null;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, dragonMode ? 90 : 45);
        int bType = GetBulletType();
        BulletMoveWay way = GetBulletMoveWay();
        Transform shootTr = transform.Find("Shoot") ?? transform.Find("shoot");
        Vector3 origin = shootTr != null ? shootTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f));
        Bullet first = null;
        int pellets = Lawnf.TravelAdvanced(0x2EFD) ? 5 : 4;
        float spread = dragonMode ? 24f : FanAngle;
        float speed = dragonMode ? DragonBulletSpeed : NormalBulletSpeed;
        for (int i = 0; i < pellets; i++)
        {
            float angle = -spread * 0.5f + (pellets > 1 ? spread * i / (pellets - 1) : 0f);
            Quaternion rot = Quaternion.Euler(0f, 0f, angle);
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            GameObject go = Port41BulletHelper.SpawnDirectionalBullet(origin.x, origin.y, thePlantRow, dir, bType, dmg, speed, false);
            if (go != null && go.TryGetComponent<Bullet>(out var b))
            {
                b.transform.rotation = rot;
                if (b.TryGetComponent<Rigidbody2D>(out var rb)) rb.rotation = angle;
                b.theBulletDamage = dmg;
                b.theMovingWay = (int)way;
                BulletUpdate(b);
                if (first == null) first = b;
            }
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        if (dragonMode) GameAPP.PlaySound(156, 0.45f, 1.1f);
        if (back != null) back.color = new Color(back.color.r, back.color.g, back.color.b, dragonMode ? 1f : 0.6f);
        return first;
    }
    protected virtual void UpdateAttackCountDown()
    {
        if (thePlantAttackCountDown > 0f)
        {
            float mult = dragonMode ? 1.5f : 1f;
            thePlantAttackCountDown -= Time.deltaTime * Mathf.Max(0.1f, thePlantSpeed) * mult;
        }
        if (back != null)
        {
            var c = back.color;
            c.a = Mathf.Lerp(c.a, dragonMode ? 1f : 0.35f, Time.deltaTime * 4f);
            back.color = c;
        }
    }

    protected override void PlantShootUpdate()
    {
        if (IsEntering) return;
        base.PlantShootUpdate();
    }

    protected override int GetBulletType()
    {
        return Lawnf.TravelAdvanced(0x2EFC) ? 105 : 24;
    }
}
