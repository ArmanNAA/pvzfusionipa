using UnityEngine;

public class DoomCorn : Cornpult
{
    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCount(10);
    }

    protected override void Start()
    {
        base.Start();
        EventManager.AddListener_obj(GameEvent.ZombieDeath, OnZombieDeath, this);
    }

    protected override int GetBulletType() => 225;
    protected override int GetBulletType2() => 226;
    protected override int GetButterDamage() => attackDamage + 20;

    protected override GameObject FireShot()
    {
        if (board == null || GameAPP.theGameStatus != 0 || GameAPP.bulletPrefab[GetBulletType()] == null)
            return null;
        return base.FireShot();
    }

    public override GameObject AnimShoot2()
    {
        var bullet = Shoot2();
        return bullet != null ? bullet.gameObject : null;
    }

    protected override Bullet Shoot2()
    {
        if (board == null || GameAPP.theGameStatus != 0 || GameAPP.bulletPrefab[GetBulletType2()] == null)
            return null;
        var projectile = base.AnimShoot2();
        if (projectile == null || !projectile.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.Damage = GetButterDamage();
        bullet.fromType = (MixData.PlantType)thePlantType;
        if (this.GetAttributeCount() >= 2 && bullet.TryGetComponent<Port41LobbedBulletMover>(out var flight))
        {
            flight.GetArcKinematics(out var velocity, out var acceleration);
            var origin = bullet.transform.position;
            CopyShoot(thePlantColumn - 1, origin - Vector3.right * 0.2f, velocity, acceleration);
            CopyShoot(thePlantColumn + 1, origin + Vector3.right * 0.2f, velocity, acceleration);
            InitText();
        }
        return bullet;
    }

    private void CopyShoot(int column, Vector3 origin, Vector2 velocity, Vector2 acceleration)
    {
        foreach (var plant in Lawnf.Get1x1Plants(column, thePlantRow))
        {
            if (plant == null || plant.board != board || plant.thePlantHealth <= 0) continue;
            // Both base classes represent PC Thrower plants in the port.
            if (!(plant is Cabbage) && !(plant is Thrower)) continue;
            var projectile = ((Shooter)plant).AnimShoot();
            if (projectile == null || !projectile.TryGetComponent<Bullet>(out var copy)) return;

            copy.transform.position = origin;
            copy.theMovingWay = -1;
            if (!copy.TryGetComponent<Port41LobbedBulletMover>(out var mover))
                mover = copy.gameObject.AddComponent<Port41LobbedBulletMover>();
            mover.InitFragmentFlight(copy, velocity, acceleration);
            this.AddAttributeCount(-1);
            return;
        }
    }

    private void OnZombieDeath(object obj)
    {
        if (board == null || thePlantHealth <= 0 || !(obj is Zombie zombie) || zombie == null
            || zombie.board != board || zombie.theZombieRow != thePlantRow || !zombie.HasBuff(EffectType.Ember)) return;
        this.AddAttributeCount(1);
        InitText();
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveListener(GameEvent.ZombieDeath, OnZombieDeath);
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }

}
