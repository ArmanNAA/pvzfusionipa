using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine.Rendering;
using System.Collections.Generic;
using UnityEngine;

public class SwordLichen : Lichen
{
    private bool zhanhou;
    protected float _portAttackTimer;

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
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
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
                    { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 0, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } }
                }
            }
        }
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, 3.2f))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && Lawnf.InLandStatus(z))
            {
                SummonWeapon(z);
                break;
            }
        }
    }
    public virtual async void SummonWeapon(Zombie zombie)
    {
        if (zombie == null || weapon == null) return;
        var token = this.GetCancellationTokenOnDestroy();
        GameObject copy = Instantiate(weapon, zombie.transform.position, Quaternion.identity);
        try
        {
            if (copy.TryGetComponent<SortingGroup>(out var sg))
            {
                sg.sortAtRoot = true;
                sg.sortingLayerName = $"zombie{zombie.theZombieRow}";
            }
            float timer = 0f;
            while (timer < 0.3f && copy != null && zombie != null)
            {
                if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow()) return;
                if (copy == null || zombie == null) break;
                timer += Time.deltaTime;
                copy.transform.localScale = Vector3.Lerp(Vector3.one * 0.5f, Vector3.one * 1.1f, timer / 0.3f);
            }
        }
        finally
        {
            if (copy != null) Destroy(copy);
        }
        if (zombie != null && zombie.theStatus != 1)
        {
            zombie.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 260));
        }
    }

    public virtual async void AnimShoot()
    {
        if (board == null) return;
        var token = this.GetCancellationTokenOnDestroy();
        if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow()) return;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 300);
        foreach (var z in Lawnf.GetZombiesByRow(thePlantRow))
        {
            if (z != null && Lawnf.InLandStatus(z) && Mathf.Abs(z.transform.position.x - transform.position.x) <= 3.5f)
            {
                z.TakeDamage(0, dmg);
            }
        }
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }
}
