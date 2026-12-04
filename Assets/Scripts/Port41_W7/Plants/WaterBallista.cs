using System.Collections.Generic;
using UnityEngine;

public class WaterBallista : SpruceBallista
{
    private int magazine;
    private float fillingTimer;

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

    protected override GameObject FireShot() => FireBallistaBolt(149);

    public virtual void AnimShoot2() => Shoot2();

    public virtual void Grab()
    {
        var target = Lawnf.GetNearestZombie(transform.position, -1, 3f);
        if (target != null) target.TakeDamage(0, 80);
    }

    public override void Shoot1() => FireBallistaBolt(149);

    public virtual void Shoot2() => FireBallistaBolt(150);

    protected override void PlantShootUpdate()
    {
        thePlantAttackCountDown -= Time.deltaTime;
        if (magazine <= 0)
        {
            fillingTimer -= Time.deltaTime;
            if (fillingTimer < 0f)
            {
                fillingTimer = 3f;
                magazine = 4;
            }
            return;
        }
        if (thePlantAttackCountDown >= 0f) return;

        thePlantAttackCountDown = thePlantAttackInterval * Random.Range(0.95f, 1.05f);
        if (!Shootable()) return;

        bool butterShot = Random.Range(0, 8) == 0;
        magazine--;
        if (UnitVisualEffectBridge.GetOrAdd(gameObject).TryPlaySpineAttack() || anim == null)
            FireBallistaBolt(butterShot ? 150 : 149);
        else
            anim.SetTrigger(butterShot ? "shoot2" : "shoot");
    }
}
