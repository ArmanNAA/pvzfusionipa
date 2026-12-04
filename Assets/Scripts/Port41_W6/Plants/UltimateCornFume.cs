using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

public class UltimateCornFume : CornFume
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

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (thePlantAttackInterval > 0f || true)
        {
            float interval = thePlantAttackInterval > 0f ? thePlantAttackInterval : 1.5f;
            _portAttackTimer += Time.deltaTime;
            if (_portAttackTimer >= interval)
            {
                _portAttackTimer = 0f;
                if (FindNearestZombieInRange(14f, false) != null)
                {
                    { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 28, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } }
                }
            }
        }
    }

    public virtual void AnimShoot2() { { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 28, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } } }
    public virtual void AnimSuperShoot() { { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 28, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } } }
    public override void AttributeEvent()
    {
        if (Lawnf.TravelUltimate(26))
        {
            var nearby = Lawnf.GetRangePlants(thePlantColumn, thePlantRow, 1, 1);
            if (nearby != null)
            {
                foreach (var p in nearby)
                    if (p != null) p.SetAttributeCountdown(1f);
            }
        }
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
    public override bool OnClicked(Mouse mouse)
    {
        { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 28, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } }
        var a = anim; if (a != null) a.SetTrigger("shoot");
        return true;
    }
    public virtual async void WantSpringShoot(System.Collections.Generic.List<Zombie> zombies, System.Threading.CancellationTokenSource cancel)
    {
        if (zombies == null || zombies.Count == 0) return;
        var token = cancel != null ? cancel.Token : this.GetCancellationTokenOnDestroy();
        await Cysharp.Threading.Tasks.UniTask.Delay(System.TimeSpan.FromSeconds(0.25f), cancellationToken: token);
        Zombie best = null;
        long maxHp = -1;
        foreach (var z in zombies)
        {
            if (z != null && z.theStatus != 1 && z.TotalAllHealth > maxHp) { maxHp = z.TotalAllHealth; best = z; }
        }
        if (best != null)
        {
            var springs = Lawnf.Get3x3Plants(thePlantColumn, thePlantRow);
            foreach (var sp in springs)
            {
                if (sp is UltimateSpring us) us.ShootByMouse(best.Position);
            }
        }
    }

    public virtual List<Zombie> GetZombies()
    {
        var list = new List<Zombie>();
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z != null && z.theStatus != 1 && !z.isMindControlled && Lawnf.InLandStatus(z) && Mathf.Abs(z.theZombieRow - thePlantRow) <= 1)
            {
                list.Add(z);
            }
        }
        return list;
    }

    public virtual GameObject AnimShoot()
    {
        if (board == null) return null;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 140);
        var zs = GetZombies();
        GameObject firstGo = null;
        foreach (var z in zs)
        {
            if (z == null || z.theStatus == 1) continue;
            var go = Port41BulletHelper.SpawnLobbedBullet(transform.position.x, transform.position.y + 0.4f, thePlantRow, z.gameObject, 221, dmg, 1.4f, 0.5f);
            if (firstGo == null) firstGo = go;
        }
        GameAPP.PlaySound(106, 0.5f, 1f);
        FlashOnce();
        WantSpringShoot(zs, null);
        return firstGo;
    }
}
