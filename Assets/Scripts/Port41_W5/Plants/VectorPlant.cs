using Cysharp.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;

public class VectorPlant : Plant
{
    public Corner corner;
    public SpriteRenderer r;

    private Corner generatedCorner;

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

    protected override async void Start()
    {
        base.Start();
        var token = this.GetCancellationTokenOnDestroy();
        bool cancelled = await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow();
        if (cancelled || this == null) return;

        FindOrCreateCorner(thePlantColumn, thePlantRow);
        if (corner != null) UpdateTowrds(corner.towards);
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;
        if (r != null)
        {
            Color c = r.color;
            c.a = corner != null ? 1f : 0f;
            r.color = c;
        }
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 1800); AoeDamage.MidBomb(transform.position, 2.5f, zombieLayer, thePlantRow, _portDmg, thePlantType); ParticleManager.Instance?.SetParticle(11, transform.position, Mathf.Clamp(thePlantRow, 0, 11)); GameAPP.PlaySound(40, 0.5f, 1f); } }
    }
    private void OnDestroy()
    {
        if (generatedCorner != null)
            Destroy(generatedCorner.gameObject);
    }

    public virtual void FindOrCreateCorner(int theColumn, int theRow)
    {
        if (board == null) return;
        var gs = GridSystem.GetOrCreate(board);
        var g = gs?.GetGrid(theColumn, theRow);
        if (corner == null)
        {
            var go = new GameObject($"Corner_{theColumn}_{theRow}");
            go.transform.SetParent(board.transform, false);
            go.transform.position = transform.position;
            generatedCorner = go.AddComponent<Corner>();
            corner = generatedCorner;
            corner.LayoutColumn = theColumn;
            corner.LayoutRow = theRow;
            corner.row = theRow;
            corner.targetRow = Mathf.Clamp(theRow + 1, 0, Mathf.Max(0, board.roadNum - 1));
            var bc = go.AddComponent<BoxCollider2D>();
            bc.isTrigger = true;
            UpdateTowrds(corner.towards);
        }
    }
    public virtual void LoadTargetInfo()
    {
        if (this == null) return;
        if (corner != null) UpdateTowrds(corner.towards);
    }
    public override bool OnClicked(Mouse mouse)
    {
        if (mouse == null || board == null) return false;
        CreateCannonTarget(mouse);
        return true;
    }
    public virtual void SaveTargetInfo()
    {
        if (GameAPP.theGameStatus != 0) return;
        if (corner == null) { this.GetExtraState().attributeCount = 0; return; }
        this.GetExtraState().attributeCount = corner.targetRow;
    }
    public override void SetTargetByMouse(Mouse mouse)
    {
        if (mouse == null || corner == null) return;
        VectorPlant target = null;
        foreach (Plant p in Lawnf.Get1x1Plants(mouse.theMouseColumn, mouse.theMouseRow))
        {
            if (p != null) { target = p as VectorPlant; if (target != null) break; }
        }
        if (target == null)
        {
            corner.next = null;
            this.GetExtraState().attributeCount = 0;
            return;
        }
        if (target == this)
        {
            GameAPP.PlaySound(26, 0.5f, 1f);
            InGameText.Instance?.ShowText("不可指向自己", 1.5f, -400f);
            return;
        }
        if (target.thePlantColumn != thePlantColumn && target.thePlantRow != thePlantRow)
        {
            GameAPP.PlaySound(26, 0.5f, 1f);
            InGameText.Instance?.ShowText("目标必须在同一行或者同一列", 1.5f, -400f);
            return;
        }
        corner.next = target.corner;
        Corner.Towards dir = Corner.GetDirection(corner, target.corner);
        corner.towards = dir;
        corner.turn = dir == Corner.Towards.right;
        UpdateTowrds(dir);
        if (corner.next != null)
            this.GetExtraState().attributeCount = (corner.next.LayoutRow << 16) | (corner.next.LayoutColumn & 0xFFFF);
        else
            this.GetExtraState().attributeCount = 0;
    }
    public virtual void UpdateTowrds(Corner.Towards towards)
    {
        float yaw = (float)towards;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (transform.childCount > 0) transform.GetChild(0).rotation = Quaternion.Euler(0f, yaw, 0f);
        if (r != null) r.flipX = towards == Corner.Towards.left;
    }
}
