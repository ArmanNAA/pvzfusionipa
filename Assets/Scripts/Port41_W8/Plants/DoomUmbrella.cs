using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

public class DoomUmbrella : CornUmbrella
{
    protected float _portAuraTimer;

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

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (_portAuraTimer > 0f) _portAuraTimer -= Time.deltaTime;
        if (_portAuraTimer <= 0f)
        {
            _portAuraTimer = 0.5f;
        }
    }

    protected override void BlockEffect(Zombie z)
    {
        if (z != null && board != null)
            new BoardAction(board).SetDoom(z.GetColumn(), z.theZombieRow, false, position: z.transform.position, damage: 900);
        base.BlockEffect(z);
    }

    public override async void BlockStart()
    {
        base.BlockStart();
        var token = this.GetCancellationTokenOnDestroy();
        var rowZ = Lawnf.GetZombiesByRow(thePlantRow);
        if (rowZ != null)
        {
            int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 300);
            foreach (var z in rowZ)
            {
                if (z != null && z.theStatus != 1 && !z.isMindControlled && Lawnf.ThrowLandStatus(z.theStatus))
                {
                    Port41BulletHelper.SpawnLobbedBullet(transform.position.x, transform.position.y + 0.5f, thePlantRow, z.gameObject, 27, dmg, 1.5f, 0.5f);
                    if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow()) return;
                }
            }
        }
    }
}
