using System.Collections.Generic;
using UnityEngine;

public class SuperUmbrella : MoneyUmbrella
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

    public override void AnimSuperShoot() { { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 0, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } } }
    public virtual void ConvertZombie(Zombie zombie, float goldRatio = 0.3f, float silverRatio = 0.5f)
    {
        if (zombie == null || zombie.theStatus == 1) return;
        if (TypeMgr.IsBigZombie((ZombieType)zombie.theZombieType))
        {
            if (CreateItem.Instance != null)
            {
                for (int i = 0; i < 3; i++)
                    CreateItem.Instance.SetCoin(0, 0, 36, 0, zombie.transform.position);
            }
            GameAPP.PlaySound(117, 0.5f, 1f);
            zombie.SetMindControl();
        }
        else if (Random.value < goldRatio && CreateZombie.Instance != null)
        {
            Vector3 p = zombie.transform.position;
            int r = zombie.theZombieRow;
            zombie.Die(2);
            CreateZombie.Instance.SetZombie(r, 42, p.x, false);
            CreateParticle.SetParticle(11, p, Mathf.Clamp(r, 0, 5));
        }
        else
        {
            if (CreateItem.Instance != null)
                CreateItem.Instance.SetCoin(0, 0, 38, 0, zombie.transform.position);
            GameAPP.PlaySound(117, 0.5f, 1f);
        }
    }

    protected override void BlockEffect(Zombie z)
    {
        ConvertZombie(z, 0.35f, 0.5f);
        base.BlockEffect(z);
    }
}
