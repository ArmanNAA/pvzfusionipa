using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

public class ThreeFume : ThreePeater
{
    public SortingGroup mid;
    public SortingGroup upper;
    public SortingGroup lower;

    protected override GameObject SearchZombie()
    {
        if (board == null || board.zombieArray == null) return null;
        foreach (GameObject item in board.zombieArray)
            if (item != null && item.TryGetComponent<Zombie>(out var target) && CanHitInFront(target))
                return item;
        return null;
    }

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        DelayShoot();
        return null;
    }

    public virtual async void DelayShoot()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        int row = thePlantRow;
        int bottom = board.roadNum - 1;
        if (mid != null) mid.sortingLayerName = $"particle{board.VisualRow(row)}";
        if (upper != null)
        {
            upper.sortingLayerName = $"particle{board.VisualRow(Mathf.Max(0, row - 1))}";
            upper.gameObject.SetActive(row > 0);
        }
        if (lower != null)
        {
            lower.sortingLayerName = $"particle{board.VisualRow(Mathf.Min(bottom, row + 1))}";
            lower.gameObject.SetActive(row < bottom);
        }
        GameAPP.PlaySound(58);

        if (await UniTask.Delay(200, cancellationToken: this.GetCancellationTokenOnDestroy()).SuppressCancellationThrow()
            || this == null || board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        bool outerRow = row == 0 || row == bottom;
        bool hit = false;
        foreach (Zombie target in Lawnf.GetAllZombies(board))
        {
            if (target == null || !CanHitInFront(target)) continue;
            bool center = target.theZombieRow == thePlantRow;
            int damage = outerRow == center ? attackDamage : attackDamage * 2;
            target.TakeSourcedDamage(DamageType.NormalAll, damage, (MixData.PlantType)thePlantType);
            hit = true;
        }
        if (hit) GameAPP.PlaySound(Random.Range(0, 3));
    }

    private bool CanHitInFront(Zombie target)
    {
        if (target.board != board || target.theHealth <= 0 || target.isMindControlled || target.IsAwaitingVisibleEntrance
            || Mathf.Abs(target.theZombieRow - thePlantRow) > 1 || !Lawnf.InLandStatus(target)) return false;

        float originX = shadow != null ? shadow.transform.position.x : transform.position.x;
        float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
        return x > originX && x <= originX + 7f;
    }
}
