using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class PeaCabbage : PeaMelon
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

    protected override int GetBulletType() => 266;

    protected override GameObject FireShot() { if (board == null) return null; int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); var _portGo = Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 27, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); return _portGo; }

    public override void AnimBounceOver()
    {
        if (GameAPP.theGameStatus != 0) return;
    }
    public override void AnimFirePea()
    {
        if (GameAPP.theGameStatus != 0) return;
    }
    public override void AnimThrowHead()
    {
        if (GameAPP.theGameStatus != 0) return;
    }
    private void ApplyCabbagePot(int column, int row)
    {
        var pdata = PlantDataManager.GetPlantData(thePlantType);
        float bonus = pdata.attackInterval > 0f ? pdata.attackInterval / 3.0f : 1.0f;
        PotEffects.CabbagePotEffect(this);
        if (bonus > 0f) Recover(Mathf.RoundToInt(bonus * 10f));
    }

    public virtual void ApplyCabbagePot()
    {
        ApplyCabbagePot(thePlantColumn, thePlantRow);
    }

    public virtual void DetactiveEnermy()
    {
        FindReceiver();
    }
    public static bool CanReceiveLauncher(Plant p)
    {
        return p != null && p.thePlantHealth > 0 && !p.isPumpkin;
    }

    private Plant FindReceiver()
    {
        if (board == null) return null;
        var gs = board.EnsureGridSystem();
        if (gs == null) return null;
        for (int col = thePlantColumn + 1; col < gs.ColumnCount; col++)
        {
            var g = gs.GetGrid(col, thePlantRow);
            if (g == null || g.plants == null) continue;
            foreach (var p in g.plants)
            {
                if (CanReceiveLauncher(p)) return p;
            }
        }
        return null;
    }
    public override PlantType GetBasePlantType() => PlantType.Cabbagepult;
    public override int GetHeadBulletType() => GetBulletType();
    public override void OnCreate(int theColumn, int theRow)
    {
        if (board != null) board.EnsureGridSystem();
    }
    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        if (board != null) board.EnsureGridSystem();
    }
    public override void SetHeadTrajectory()
    {
        FindReceiver();
        base.SetHeadTrajectory();
    }

    public virtual void ReceiveLauncher(Plant receiver = null)
    {
        Plant target = receiver != null ? receiver : FindReceiver();
        if (CanReceiveLauncher(target) && board != null && board.createPlant != null)
        {
            board.createPlant.SetPlant(target.thePlantColumn, target.thePlantRow, 1499, isFreeSet: true);
            ParticleManager.Instance?.SetParticle(11, target.transform.position, Mathf.Clamp(target.thePlantRow, 0, 11));
        }
    }
}
