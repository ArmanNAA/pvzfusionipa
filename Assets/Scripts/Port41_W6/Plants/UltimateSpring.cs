using UnityEngine;

public class UltimateSpring : MelonFume
{
    private Vector2 cannonTarget;

    protected override int GetBulletType() => 111;

    protected override void UniqueEffect(Bullet bullet)
    {
        base.UniqueEffect(bullet);
        if (bullet is Bullet_springMelon melon) melon.shootingLevel = this.GetShootingLevel();
    }

    protected override void TimerUpdate()
    {
        if (Lawnf.TravelUltimate(26))
            timer = Mathf.Min(90f, timer + 3f * (1f + attackSpeedAdder) * Time.deltaTime);
        else
            base.TimerUpdate();
        if (board != null && board.boardTag.rogueShooting && Mouse.Instance != null)
            SetTargetByMouse(Mouse.Instance);
    }

    public override bool OnClicked(Mouse mouse)
    {
        if (mouse == null || this.GetPlantStatus() != PlantStatus.Melonfume_charge) return false;
        CreateCannonTarget(mouse);
        return true;
    }

    public override void SetTargetByMouse(Mouse mouse)
    {
        if (mouse != null) ShootByMouse(mouse.WorldPointerPosition);
    }

    public void ShootByMouse(Vector2 position)
    {
        if (this.GetPlantStatus() != PlantStatus.Melonfume_charge) return;
        thePlantAttackCountDown = thePlantAttackInterval * Random.Range(0.95f, 1.05f);
        cannonTarget = position;
        anim.SetTrigger("shoot2");
    }

    public void AnimShootByMouse()
    {
        if (board == null || Mouse.Instance == null) return;
        int row = Mouse.Instance.GetRowFromY(cannonTarget.y);
        Vector3 origin = (transform.Find("Shoot") ?? transform).position;
        var shot = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, row, null,
            GetBulletType(), attackDamage, 1.6f, flightTime);
        if (shot == null || !shot.TryGetComponent(out Bullet bullet)) return;
        var arc = shot.GetComponent<Port41LobbedBulletMover>();
        arc.InitArc(origin, cannonTarget, null, 1.6f, flightTime);
        bullet.fromType = (MixData.PlantType)thePlantType;
        UniqueEffect(bullet);
        bullet.Damage *= 2;
    }
}
