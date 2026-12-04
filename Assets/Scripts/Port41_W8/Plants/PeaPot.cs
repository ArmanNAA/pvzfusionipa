using UnityEngine;

public class PeaPot : Pot
{
    protected override void Start()
    {
        base.Start();
        EventManager.AddListener_obj(GameEvent.OnPlantShoot, OnPlantShoot, this);
    }

    protected bool ContainsShooter(Shooter shooter) => shooter != null && shooter.board == board
        && shooter.thePlantColumn == thePlantColumn && shooter.thePlantRow == thePlantRow;

    protected virtual void OnPlantShoot(object source)
    {
        if (source is not Shooter shooter || !ContainsShooter(shooter) || !PeaPumpkin.PeaPlant.ContainsKey(shooter.thePlantType))
            return;
        this.AddAttributeCount(1);
        if (this.GetAttributeCount() != 30) return;
        this.SetAttributeCount(0);
        for (int i = 0; i < 5; i++)
        {
            var bullet = shooter.PublicShoot1();
            if (bullet != null) bullet.transform.position += new Vector3(Random.Range(-.3f, .5f), Random.Range(-.3f, .3f));
        }
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveOwner(this);
        base.DieEventMustExecute(reason);
    }
}
