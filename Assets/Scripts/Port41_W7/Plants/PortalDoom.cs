using System.Collections.Generic;
using UnityEngine;

public class PortalDoom : DoomShroom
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

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    private void ActionOnZombie(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1) return;
        if (zombie.theFreezeCountDown <= 0f) zombie.SetCold(4.0f);
        float maxX = Mathf.Min(10.0f, zombie.transform.position.x + 2.0f);
        zombie.transform.position = new Vector3(maxX, zombie.transform.position.y, zombie.transform.position.z);
        zombie.AdjustPosition();
    }

    public virtual void ActionOnZombie()
    {
        ActionOnZombie(FindNearestZombieInRange(4.0f, true));
    }

    public override void AnimExplode()
    {
        if (board == null) return;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 1800);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, thePlantRow);
        new BoardAction(board).CreateCherryExplode(transform.position, thePlantRow, damage: dmg);
        GameAPP.PlaySound(57, 0.5f, 1f);
        ScreenShake.TriggerShake(0.08f);
    }
}
