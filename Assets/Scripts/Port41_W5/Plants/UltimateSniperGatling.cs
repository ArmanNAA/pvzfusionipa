using Cysharp.Threading.Tasks;
using UnityEngine;

public class UltimateSniperGatling : Shooter
{
    public GameObject changeSprite;
    public Transform shoot3;
    public Sprite wallnutSprite;

    private Zombie lockedTarget;
    private int attackCount;
    private bool headshotVolley;

    protected override int GetBulletType() => 240;

    protected override GameObject SearchZombie()
    {
        Zombie nearest = null;
        float distance = float.PositiveInfinity;
        foreach (var enemy in Lawnf.GetAllZombies(board))
        {
            if (!SearchUniqueZombie(enemy) || enemy.beforeDying || enemy.Position.x < shadow.transform.position.x) continue;
            float d = (enemy.Position - (Vector2)shadow.transform.position).sqrMagnitude;
            if (d >= distance) continue;
            distance = d;
            nearest = enemy;
        }
        return nearest != null ? nearest.gameObject : null;
    }

    protected override Bullet Shoot1()
    {
        var target = SearchZombie();
        if (target == null || !target.TryGetComponent<Zombie>(out lockedTarget)) return null;
        headshotVolley = ++attackCount >= 6;
        lockedTarget.TakeSourcedDamage(headshotVolley ? DamageType.MaxDamage : DamageType.Shieldless,
            headshotVolley ? 1000000 : attackDamage, (MixData.PlantType)thePlantType);
        if (headshotVolley)
        {
            attackCount = 0;
            Recover(thePlantMaxHealth);
            SuperShoot();
        }
        GameAPP.PlaySound(40, .2f, 1f);
        anim?.SetTrigger("shoot2");
        return null;
    }

    public void AnimShoot2() => Shoot2();

    protected override Bullet Shoot2()
    {
        var left = Launch(shoot2 != null ? shoot2 : shoot);
        Launch(shoot3 != null ? shoot3 : shoot);
        return left;
    }

    private Bullet Launch(Transform muzzle)
    {
        if (muzzle == null || CreateBullet.Instance == null) return null;
        Vector2 origin = muzzle.position;
        Vector2 heading = headshotVolley || lockedTarget == null
            ? (Vector2)muzzle.right : (lockedTarget.Position - origin).normalized;
        var go = Port41BulletHelper.SpawnDirectionalBullet(origin.x, origin.y, thePlantRow, heading,
            GetBulletType(), attackDamage / 4, 12f, true);
        if (go == null || !go.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;
        return bullet;
    }

    private async void SuperShoot()
    {
        var token = this.GetCancellationTokenOnDestroy();
        for (int i = 0; i < 12; i++)
        {
            if (board == null || board.createPlant == null || !this.IsPlantActive()) return;
            var offset = Random.insideUnitCircle * .5f;
            board.createPlant.SetPlant(thePlantColumn, thePlantRow, 255, puffV: (Vector2)shadow.transform.position + offset,
                isFreeSet: true);
            if (await UniTask.Delay(80, cancellationToken: token).SuppressCancellationThrow()) return;
        }
    }

    public override void Crashed() => TravelRoguePlant.HasCrushProtection(this);

    public override void TakeDamage(int damage) => base.TakeDamage(Mathf.Min(damage, thePlantMaxHealth / 3));
}
