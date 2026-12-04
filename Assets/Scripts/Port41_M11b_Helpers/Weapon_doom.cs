using System.Collections;
using UnityEngine;

public class Weapon_doom : PlayerWeapon
{
    protected override void Shoot()
    {
        if (gameObject.activeInHierarchy) StartCoroutine(KeepShooting());
    }

    private IEnumerator KeepShooting()
    {
        Vector3 pos = player != null && player.center != null ? player.center.position : transform.position;
        int restCount = Mathf.Clamp(shootCount, 1, 5);
        while (restCount > 0)
        {
            restCount--;
            int row = Mouse.Instance != null ? Mouse.Instance.GetRowFromY(pos.y) : 2;
            int dmg = Mathf.Max(AttackDamage * 6, 300);
            if (Board.Instance != null)
                new BoardAction(Board.Instance).SetSmallDoom(pos + Vector3.right * (2f + (shootCount - restCount) * 0.8f), row, Team.Player, dmg);
            yield return new WaitForSeconds(0.15f);
        }
    }
}
