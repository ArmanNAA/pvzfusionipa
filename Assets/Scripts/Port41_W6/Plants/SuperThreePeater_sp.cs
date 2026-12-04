using Cysharp.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;
using System.Collections;

public class SuperThreePeater_sp : SuperThreePeater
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

    protected override GameObject FireShot()
    {
        Bullet b = Shoot2();
        return b != null ? b.gameObject : null;
    }

    public override async void DieEvent(DieReason reason = DieReason.Default)
    {
        if (board == null) return;
        var token = this.GetCancellationTokenOnDestroy();
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 1800);
        if (await UniTask.Delay(100, cancellationToken: token).SuppressCancellationThrow()) return;
        new BoardAction(board).CreateFireLine(thePlantRow, dmg);
        float y = Mouse.Instance != null ? Mouse.Instance.GetBoxYFromRow(thePlantRow) : transform.position.y;
        Port41BulletHelper.SpawnBullet(transform.position.x, y, thePlantRow, 87, 0, dmg);
    }
    public virtual async void Shoot(int row)
    {
        if (board == null) return;
        var token = this.GetCancellationTokenOnDestroy();
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40);
        for (int i = 0; i < 3; i++)
        {
            if (await UniTask.Delay(90, cancellationToken: token).SuppressCancellationThrow()) return;
            float y = Mouse.Instance != null ? Mouse.Instance.GetBoxYFromRow(row) : transform.position.y;
            Port41BulletHelper.SpawnBullet(transform.position.x + 0.4f, y, row, 0, 0, dmg);
        }
    }
    public virtual void Shoot1() { { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 107, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } } }
    public virtual Bullet Shoot2()
    {
        if (board == null) return null;
        Bullet first = null;
        for (int r = Mathf.Max(0, thePlantRow - 1); r <= Mathf.Min(5, thePlantRow + 1); r++)
        {
            Shoot(r);
            float y = Mouse.Instance != null ? Mouse.Instance.GetBoxYFromRow(r) : transform.position.y;
            var go = Port41BulletHelper.SpawnBullet(transform.position.x + 0.4f, y, r, 0, 0, Port41ContentBootstrap.GetPlantAttackDamage(this, 40));
            if (first == null && go != null) first = go.GetComponent<Bullet>();
        }
        return first;
    }
    public virtual async void Zhnahou8()
    {
        if (board == null) return;
        var token = this.GetCancellationTokenOnDestroy();
        if (await UniTask.Delay(200, cancellationToken: token).SuppressCancellationThrow()) return;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 900);
        new BoardAction(board).CreateFireLine(thePlantRow, dmg);
    }

    private IEnumerator BurstRoutine()
    {
        for (int i = 0; i < 3; i++)
        {
            { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 107, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } }
            yield return new WaitForSeconds(0.12f);
        }
    }

    protected override GameObject SearchZombie()
    {
        for (int r = Mathf.Max(0, thePlantRow - 1); r <= Mathf.Min(5, thePlantRow + 1); r++)
        {
            var z = Lawnf.GetNearestZombie(transform.position, r, 14f);
            if (z != null) return z.gameObject;
        }
        return null;
    }
}
