using System.Collections.Generic;
using UnityEngine;

public class UltimateLanternSplit : LanternPea
{
    public class DamageLine { public UltimateLanternSplit owner; public LineRenderer line; public DamageLine(UltimateLanternSplit o, LineRenderer l) { owner = o; line = l; } }

    private readonly Stack<DamageLine> _activeLines = new Stack<DamageLine>();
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
        EvolutionFogSystem.RegisterLightPlant(this, 1);
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (_portAuraTimer > 0f) _portAuraTimer -= Time.deltaTime;
        if (_portAuraTimer <= 0f)
        {
            _portAuraTimer = 0.5f;
            EvolutionFogSystem.RegisterLightPlant(this, 1);
        }
    }

    protected override GameObject FireShot()
    {
        ActionOnZombie();
        return gameObject;
    }

    public override void ActionOnZombie()
    {
        var nz = Lawnf.GetNearestZombie(transform.position, thePlantRow, 12f);
        if (nz != null) ActionOnZombie(nz, Port41ContentBootstrap.GetPlantAttackDamage(this, 90));
    }
    public virtual void CreateLineAndUpdateIt()
    {
        if (board == null) return;
        CreateLineObject(laserPrefab);
    }
    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EvolutionFogSystem.UnregisterLightPlant(this);
        while (_activeLines.Count > 0)
        {
            var dl = _activeLines.Pop();
            if (dl != null && dl.line != null) Destroy(dl.line.gameObject);
        }
    }
    public override bool OnClicked(Mouse mouse)
    {
        if (mouse == null || board == null) return false;
        CreateCannonTarget(mouse);
        return true;
    }
    protected override void OnFixedUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (_activeLines.Count > 0)
        {
            SimpleDamage();
            if (Lawnf.TravelAdvanced(0x2EEA)) Explode();
        }
    }
    public override void SetTargetByMouse(Mouse mouse)
    {
        if (mouse == null) return;
        foreach (Plant p in Lawnf.Get1x1Plants(mouse.theMouseColumn, mouse.theMouseRow))
        {
            if (CheckPlant(p) && p != null && (p.thePlantType == 949 || p.thePlantType == 982 || p.thePlantType == 984))
            {
                targetPlant = p;
                base.OnClicked(mouse);
            }
        }
    }
    public virtual void StartShoot()
    {
        { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 0, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } }
    }

    protected virtual void ActionOnZombie(Zombie zombie, int damage)
    {
        if (zombie == null || zombie.theStatus == 1) return;
        zombie.AddfreezeLevel(15);
        zombie.TakeDamage(0, damage);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(27, zombie.transform.position, zombie.theZombieRow);
        AoeDamage.MidBomb(zombie.transform.position, 2.2f, zombieLayer, zombie.theZombieRow, damage / 2, thePlantType);
        GameAPP.PlaySound(70, 0.5f, 1f);
    }

    private void CreateLineObject(LineRenderer prefab)
    {
        if (prefab == null) return;
        var lr = Instantiate(prefab, transform);
        _activeLines.Push(new DamageLine(this, lr));
    }

    private void SimpleDamage()
    {
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 60);
        foreach (var z in Lawnf.GetZombiesByRow(thePlantRow))
        {
            if (z != null && Lawnf.InLandStatus(z)) z.TakeDamage(0, dmg);
        }
    }

    private void Explode()
    {
        if (board == null) return;
        new BoardAction(board).CreateCherryExplode(transform.position, thePlantRow, damage: Port41ContentBootstrap.GetPlantAttackDamage(this, 300));
    }
}
