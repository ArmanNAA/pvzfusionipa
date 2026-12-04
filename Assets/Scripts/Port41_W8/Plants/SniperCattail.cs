using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

public class SniperCattail : CattailPlant
{
    public SortingGroup ac;
    private int attackCount;

    protected override void OnUpdate()
    {
        if (ac == null) return;
        var target = FindTarget();
        bool acquired = target != null && BulletHitFilter.TryGetAimPoint(target, out _);
        ac.gameObject.SetActive(acquired);
        if (!acquired || !BulletHitFilter.TryGetAimPoint(target, out var point)) return;
        ac.transform.position = point;
        ac.sortingLayerName = $"zombie{board.VisualRow(target.theZombieRow)}";
    }

    protected override GameObject SearchZombie() => FindTarget()?.gameObject;

    private Zombie FindTarget()
    {
        Zombie nearest = null;
        float distance = float.PositiveInfinity;
        foreach (var enemy in Lawnf.GetAllZombies(board))
        {
            if (!SearchUniqueZombie(enemy) || enemy.beforeDying || enemy.Position.x < shadow.transform.position.x) continue;
            if (!enemy.TryGetComponent<Collider2D>(out var hitbox) || !hitbox.enabled) continue;
            float d = (enemy.Position - (Vector2)shadow.transform.position).sqrMagnitude;
            if (d >= distance) continue;
            distance = d;
            nearest = enemy;
        }
        return nearest;
    }

    protected override Bullet Shoot1()
    {
        var target = FindTarget();
        if (target == null) return null;
        int crit = Lawnf.TravelUltimate(51) ? 3 : 6;
        bool headshot = ++attackCount == crit;
        if (headshot) attackCount = 0;
        target.TakeSourcedDamage(headshot ? DamageType.MaxDamage : DamageType.Shieldless,
            headshot ? 1000000 : attackDamage, (MixData.PlantType)thePlantType);
        GameAPP.PlaySound(40, .3f, 1f);
        if (headshot && target != null && target.theHealth > 0 && target.theStatus != 1)
            HeadShot(target);
        return null;
    }

    private async void HeadShot(Zombie target)
    {
        var token = this.GetCancellationTokenOnDestroy();
        for (int i = 0; i < 12; i++)
        {
            if (!this.IsPlantActive() || target == null || target.theHealth <= 0 || target.theStatus == 1) return;
            Vector2 origin = target.Position + Random.insideUnitCircle.normalized * 3f;
            var direction = (target.Position - origin).normalized;
            var obj = Port41BulletHelper.SpawnDirectionalBullet(origin.x, origin.y, target.theZombieRow, direction,
                253, attackDamage, 14f, true);
            if (obj != null && obj.TryGetComponent<Bullet>(out var shot))
            {
                shot.parentPlant = gameObject;
                shot.fromType = (MixData.PlantType)thePlantType;
                shot.zombie = target.gameObject;
            }
            if (await UniTask.Delay(50, cancellationToken: token).SuppressCancellationThrow()) return;
        }
    }
}
