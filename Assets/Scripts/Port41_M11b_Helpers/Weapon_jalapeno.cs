using UnityEngine;

public class Weapon_jalapeno : PlayerWeapon
{
    public virtual void OnEvoluted()
    {
        damage = Mathf.RoundToInt(damage * 1.5f);
        shootInterval = Mathf.Max(0.25f, shootInterval * 0.85f);
    }

    protected override void Shoot()
    {
        Vector2 origin = player != null && player.center != null ? (Vector2)player.center.position : (Vector2)transform.position;
        int row = Mouse.Instance != null ? Mouse.Instance.GetRowFromY(origin.y) : 2;
        if (Board.Instance != null)
            new BoardAction(Board.Instance).CreateFireLine(row, Mathf.Max(AttackDamage * 8, 900));
    }
}
