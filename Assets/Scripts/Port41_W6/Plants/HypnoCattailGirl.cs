using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

public class HypnoCattailGirl : CattailGirl, ITouchSkillTarget
{
    private Zombie manualAimTarget;
    private bool isManualAiming;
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

    protected override GameObject FireShot() { if (board == null) return null; int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); var _portGo = Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 13, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); return _portGo; }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        Lawnf.SetDroppedCard(transform.position, 0);
    }
    public override bool OnClicked(Mouse mouse)
    {
        if (mouse != null && manualAimTarget == null)
        {
            CreateCannonTarget(mouse);
            return true;
        }
        SetTargetByMouse(mouse);
        Shoot1();
        manualAimTarget = null;
        return true;
    }
    protected override void OnFixedUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        var nz = Lawnf.GetNearestZombie(transform.position, thePlantRow, 6f);
        if (nz != null) Recover(1);
    }
    protected override void OnUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        thePlantAttackCountDown = Mathf.Max(0f, thePlantAttackCountDown - Time.deltaTime);
        if (thePlantHealth < thePlantMaxHealth && Lawnf.TravelAdvanced(40))
            Recover(1);
    }
    public override async void SetTargetByMouse(Mouse mouse)
    {
        var token = this.GetCancellationTokenOnDestroy();
        GameAPP.PlaySound(154, 0.5f, 1f);
        Vector2 center;
        if (mouse != null && board != null)
        {
            center = board.SceneLayout != null
                ? (Vector2)board.SceneLayout.CellToWorld(mouse.theMouseColumn, mouse.theMouseRow)
                : (Vector2)mouse.WorldPointerPosition;
        }
        else
        {
            center = manualAimTarget != null ? (Vector2)manualAimTarget.transform.position : (Vector2)transform.position;
        }
        if (await UniTask.Delay(System.TimeSpan.FromSeconds(0.25f), cancellationToken: token).SuppressCancellationThrow()) return;
        float radius = Lawnf.TravelAdvanced(40) ? 2.5f : 1.5f;
        Collider2D[] cols = Physics2D.OverlapCircleAll(center, radius, zombieLayer);
        foreach (var col in cols)
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && Lawnf.InLandStatus(z.theStatus) && !z.isMindControlled)
                EffectManager.SetEffect(z, (int)EffectType.Love, 4f);
        }
    }
    public virtual void Shoot1() { { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 13, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } } }
    public virtual Bullet Shoot2()
    {
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 60);
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, transform.Find("Shoot"), new Vector3(0.4f, 0.45f, 0f));
        GameObject go = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, 228, 6, dmg);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return go != null ? go.GetComponent<Bullet>() : null;
    }
    public virtual async void SpineShoot()
    {
        var token = this.GetCancellationTokenOnDestroy();
        AnimShoot();
        if (await UniTask.Delay(System.TimeSpan.FromSeconds(0.18f), cancellationToken: token).SuppressCancellationThrow()) return;
        if (this != null && this.IsPlantActive()) Shoot2();
    }

    public virtual void OnTouchTap(Vector2 worldPos)
    {
        if (board == null || thePlantHealth <= 0) return;
        manualAimTarget = Lawnf.GetNearestZombie(worldPos, -1, 16f);
        OnClicked(Mouse.Instance);
    }

    public virtual bool OnTouchLongPress(Vector2 worldPos)
    {
        if (board == null || thePlantHealth <= 0) return false;
        isManualAiming = true;
        manualAimTarget = Lawnf.GetNearestZombie(worldPos, -1, 16f);
        return true;
    }

    public virtual void OnTouchAimDrag(Vector2 worldPos)
    {
        if (!isManualAiming) return;
        manualAimTarget = Lawnf.GetNearestZombie(worldPos, -1, 16f);
    }

    public virtual void OnTouchAimRelease(Vector2 worldPos)
    {
        if (!isManualAiming) return;
        isManualAiming = false;
        manualAimTarget = Lawnf.GetNearestZombie(worldPos, -1, 16f);
        if (manualAimTarget != null && board != null)
        {
            var origin = transform.position + new Vector3(0.45f, 0.35f, 0f);
            int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 300);
            var go = Port41BulletHelper.SpawnBullet(origin.x, origin.y, manualAimTarget.theZombieRow, 13, 0, dmg);
            if (go != null && go.TryGetComponent<Bullet>(out var b))
                b.theMovingWay = 20; // track target
        }
        else
        {
            SpineShoot();
        }
    }

    public virtual void OnTouchAimCancel()
    {
        isManualAiming = false;
    }

    protected override void PlantShootUpdate()
    {
        if (board == null || !this.IsPlantActive()) return;
        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown > 0f || SearchZombie() == null) return;

        thePlantAttackCountDown = Mathf.Max(0.25f, thePlantAttackInterval);
        UnitVisualEffectBridge.GetOrAdd(gameObject).TryPlaySpineAttack();
        SpineShoot();
        EventManager.TriggerEvent(GameEvent.OnPlantShoot, this);
    }

    protected override bool Shootable() => base.Shootable() && Lawnf.GetNearestZombie(transform.position, thePlantRow, 18f) != null;
}
