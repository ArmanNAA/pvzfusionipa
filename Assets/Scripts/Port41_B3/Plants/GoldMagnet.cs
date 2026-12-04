using System.Collections.Generic;
using UnityEngine;

public class GoldMagnet : Plant
{
    private const float Cooldown = 2f;
    private int attrackCount;
    private float _cycleTimer = Cooldown;
    private bool _active;
    private float _activeTime;
    private readonly HashSet<int> _pulledBullets = new HashSet<int>();

    protected override void Update()
    {
        base.Update();
        if (!this.IsPlantActive() || board == null || GameAPP.theGameStatus != 0)
        {
            return;
        }
        if (!_active)
        {
            _cycleTimer -= Time.deltaTime;
            if (_cycleTimer <= 0f)
            {
                _active = true;
                _activeTime = 3f;
                attrackCount = 0;
                _pulledBullets.Clear();
                if (anim != null) anim.SetTrigger("attrack");
                else AnimAttrack();
            }
        }
        else
        {
            _activeTime -= Time.deltaTime;
            PullAdjacentLaneBullets();
            if (_activeTime <= 0f)
            {
                AttrackOver();
            }
        }
    }

    public void AnimAttrack()
    {
        if (board == null || board.plantArray == null) return;
        foreach (GameObject pGo in board.plantArray)
        {
            if (pGo != null && pGo.TryGetComponent<Shooter>(out var shooter) && Mathf.Abs(shooter.thePlantRow - thePlantRow) == 1)
            {
                shooter.thePlantAttackCountDown = Mathf.Min(shooter.thePlantAttackCountDown, 0.05f);
            }
        }
    }

    public virtual void AttrackOver()
    {
        if (!_active || board == null || GameAPP.theGameStatus != 0) return;
        _active = false;
        _cycleTimer = Cooldown;
    }

    private void PullAdjacentLaneBullets()
    {
        if (board == null || board.bulletArray == null || Mouse.Instance == null)
        {
            return;
        }
        float laneY = Mouse.Instance.GetBoxYFromRow(thePlantRow) + 0.25f;
        foreach (Bullet b in board.bulletArray.ToArray())
        {
            if (b == null || b.isZombieBullet || b.theMovingWay != 0) continue;
            if (Mathf.Abs(b.theBulletRow - thePlantRow) == 1 && _pulledBullets.Add(b.GetInstanceID()))
            {
                b.theBulletRow = thePlantRow;
                Vector3 p = b.transform.position;
                b.transform.position = new Vector3(p.x, laneY, p.z);
                if (attrackCount < 20)
                {
                    attrackCount++;
                    Port41ContentBootstrap.AddMoneySafe(25);
                    if (attrackCount % 5 == 0 && CreateCoin.Instance != null && GameAPP.coinPrefab[2] != null && board != null && !board.isIZ)
                    {
                        CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 2, 0);
                    }
                }
            }
        }
    }

    public override void AttributeEvent()
    {
        var a = anim; if (a != null) a.Play("attrack");
    }

}
