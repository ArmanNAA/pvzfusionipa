using UnityEngine;

public class UltimateCannon : CobCannon
{
    public override void FirstLoad() => this.SetAttributeCountdown(1f);

    public override void StartShoot()
    {
        base.StartShoot();
        if (Lawnf.TravelUltimate(15)) this.SetAttributeCountdown(thePlantAttackInterval / 3f);
    }

    protected override void Update()
    {
        base.Update();
        if (board != null && GameAPP.theGameStatus == 0 && this.IsPlantActive()) SubShootUpdate();
    }

    public void SubShootUpdate()
    {
        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown > 0f) return;
        thePlantAttackCountDown = Random.Range(.95f, 1.05f) * 1.5f;
        if (SearchZombie() != null || SearchBoss() != null) anim.SetTrigger("subshoot");
    }

    public void AnimSubShoot()
    {
        Vector3 muzzle = transform.GetChild(1).position;
        var go = CreateBullet.Instance.SetBullet(muzzle.x, muzzle.y, thePlantRow, 85, 0);
        if (go != null && go.TryGetComponent<Bullet>(out var shot))
        {
            shot.Damage = Mathf.FloorToInt(attackDamage * .2f);
            shot.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5), .5f, 1f);
    }

    protected override void AnimShoot() => LaunchVariantShot(84);
}
