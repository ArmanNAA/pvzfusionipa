using System.Collections.Generic;
using UnityEngine;

public class SandJackson : ZombieJackson
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
    protected override ZombieType GetZombieType()
    {
        if (GameAPP.theGameStatus != 0) return ZombieType.NormalZombie;
        int[] pool = new[] { 0, 2, 4, 8, 9, 24 };
        return (ZombieType)pool[Random.Range(0, pool.Length)];
    }
    public virtual void SetZombie() { SetZombie(transform.position.x - 1f, theZombieRow); }

    protected override GameObject SetZombie(float x, int row)
    {
        if (CreateZombie.Instance == null) return null;
        int zt = (int)GetZombieType();
        GameObject go = isMindControlled
            ? CreateZombie.Instance.SetZombieWithMindControl(0, row, zt, x, false)
            : CreateZombie.Instance.SetZombie(0, row, zt, x, false);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, new Vector3(x, Lawnf.GetBoxYFromRow(row), 0f), row);
        return go;
    }
}
