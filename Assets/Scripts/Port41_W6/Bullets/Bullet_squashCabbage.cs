using UnityEngine;

public class Bullet_squashCabbage : Bullet
{
    public GameObject littleCabbagePrefab;
    public int small;

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        isLand = true;
        Board owner = Board.Instance;
        int col = Mouse.Instance != null ? Mouse.Instance.GetColumnFromX(transform.position.x) : Lawnf.GetColumnFromX(transform.position.x);
        if (owner != null && owner.GetBoxType(col, theBulletRow) == BoxType.Water)
        {
            Lawnf.SetWaterSplat(transform.position, theBulletRow);
            GameAPP.PlaySound(75, 0.5f, 1f);
        }
        else if (owner != null && littleCabbagePrefab != null
            && littleCabbagePrefab.TryGetComponent<LittleCabbageSquash>(out var prefab))
        {
            var child = Instantiate(prefab, transform.position, Quaternion.identity, owner.transform);
            child.board = owner;
            child.row = theBulletRow;
            child.attackDamage = theBulletDamage;
            child.small = small;
            child.x = 2f;
            child.y = 7f;
            child.dy = -Vy;
            if (small > 0) child.transform.localScale *= 0.7f;
        }
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var z))
        {
            z.TakeDamage(4, theBulletDamage);
            PlaySound(z);
        }
        HitLand();
    }
}
