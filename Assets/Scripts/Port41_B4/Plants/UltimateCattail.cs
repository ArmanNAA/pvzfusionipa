using UnityEngine;

public class UltimateCattail : CattailPlant, IChargeByFire
{
    public Transform laserFrom;
    private const int UltimateCattailSpike = 180;
    protected override void Awake()
    {
        base.Awake();
        if (laserFrom == null) laserFrom = Port41BulletHelper.FindChildRecursive(transform, "ShootFire");
    }

    public void ChargeByFire() => ChargeByFire(1);

    public void ChargeByFire(int value)
    {
        if (value > 1) Recover(value);
        if (this.GetPlantStatus() != PlantStatus.Default) return;
        int charge = this.GetAttributeCount() + value;
        if (charge > 240)
        {
            charge = 0;
            anim.SetTrigger("shoot2");
            this.SetPlantStatus(PlantStatus.UltimateCattail_preShoot);
        }
        this.SetAttributeCount(charge);
        UpdateText();
    }

    public void AnimLaserUp()
    {
        this.SetPlantStatus(PlantStatus.Raised);
        this.SetAttributeCountdown(Time.deltaTime);
        GameAPP.PlaySound(144);
    }

    public void AnimLaserOver() => this.SetPlantStatus(PlantStatus.Default);

    public override void AttributeEvent()
    {
        if (board == null || laserFrom == null || this.GetPlantStatus() != PlantStatus.Raised) return;
        this.SetAttributeCountdown(Lawnf.TravelUltimate(42) ? .075f : .15f);
        var seen = new System.Collections.Generic.HashSet<Zombie>();
        foreach (var ray in Physics2D.RaycastAll(laserFrom.position, laserFrom.right, Mathf.Infinity, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(ray.collider, out var target) || target.isMindControlled
                || target.theStatus is 12 or 13 or 21 or 23 or 24 or 44 || !seen.Add(target)) continue;
            target.SetJalaed();
            board.boardAction.CreateCherryExplode(ray.collider.bounds.center, target.theZombieRow, (CherryBombType)5,
                attackDamage * 6, thePlantType);
        }
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{this.GetAttributeCount()}/240");
    }

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0 || GameAPP.bulletPrefab[UltimateCattailSpike] == null)
            return null;

        ChargeByFire(1);
        Transform leftMuzzle = Port41BulletHelper.FindChildRecursive(transform, "z_2");
        Transform rightMuzzle = Port41BulletHelper.FindChildRecursive(transform, "z _2");
        int damage = Lawnf.TravelUltimate(43) ? attackDamage * 3 : attackDamage;
        Bullet left = FireSpike(leftMuzzle, damage);
        Bullet right = rightMuzzle != null ? FireSpike(rightMuzzle, damage) : null;
        if (left != null || right != null)
            GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return right != null ? right : left;
    }

    private Bullet FireSpike(Transform muzzle, int damage)
    {
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, muzzle, new Vector3(0.45f, 0.35f, 0f));
        if (muzzle != null) origin.y += 0.1f;
        // The managed bullet controller uses movement 6 for homing.
        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, UltimateCattailSpike, 6, damage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.fromType = (MixData.PlantType)thePlantType;
        return bullet;
    }
}
