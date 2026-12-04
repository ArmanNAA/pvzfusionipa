using UnityEngine;
using PlantType = MixData.PlantType;

public class SuperFurnace : AdvancedFurnuce
{
    private float shootTimer;

    protected override void Start()
    {
        base.Start();
        Near();
    }

    public virtual void Near()
    {
        if (board == null || !Lawnf.Get3x3Plants(thePlantColumn, thePlantRow).Exists(p => p is SuperFurnace && p != this)) return;
        var position = shadow.transform.position + Vector3.up * .5f;
        Die((int)DieReason.BySelf);
        Lawnf.SetDroppedCard((Vector2)position, (PlantType)thePlantType);
        InGameText.Instance?.EnableText("距离其他小松炉太近", 3f);
    }

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow) => Near();
    public override void GetShield(float value) { }

    public override void AttributeEvent()
    {
        if (board == null) return;
        SetAttributeCountdown(3f);
        MeltNearbyIce(1, false);
        foreach (var plant in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (plant == null || plant.theFreezeCountDown <= 0f) continue;
            plant.theFreezeCountDown = 0f;
            if (plant.TryGetComponent<Animator>(out var animator)) animator.speed = plant.thePlantSpeed;
        }
        if (TravelMgr.Instance?.data?.unlockedPlants?.Contains((TravelUnlocks)27) != true) return;
        var ingredient = Lawnf.Get1x1Plants(thePlantColumn, thePlantRow).Find(p => p.thePlantType == 1409);
        if (ingredient == null) return;
        ingredient.Die((int)DieReason.ByMix);
        Die((int)DieReason.ByMix);
        board.createPlant.SetPlant(thePlantColumn, thePlantRow, (int)PlantType.UltimateFurnace, isFreeSet: true);
    }

    protected override void OnUpdate()
    {
        if (this is UltimateFurnace) return;
        shootTimer -= Time.deltaTime;
        if (shootTimer > 0f) return;
        shootTimer = 15f;
        if (anim != null) anim.SetTrigger("shoot");
    }

    protected virtual void AnimShoot()
    {
        if (board == null || shadow == null) return;
        Vector3 origin = shoot != null ? shoot.position : transform.position;
        var shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, 137, (int)BulletMoveWay.Throw);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return;
        bullet.parentPlant = gameObject;
        bullet.fromType = (PlantType)thePlantType;
        var mover = shot.GetComponent<Port41LobbedBulletMover>() ?? shot.AddComponent<Port41LobbedBulletMover>();
        mover.InitArc(origin, shadow.transform.position, null, -Physics2D.gravity.y * 1.5f / 8f, 1f);
    }
}
