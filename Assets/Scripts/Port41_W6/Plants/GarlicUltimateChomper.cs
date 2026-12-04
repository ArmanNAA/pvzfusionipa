using UnityEngine;

public class GarlicUltimateChomper : UltimateChomper
{
    public override void AnimShoot()
    {
        if (board == null || CreateBullet.Instance == null) return;
        Vector3 pos = (transform.Find("Shoot") ?? transform).position;
        var go = CreateBullet.Instance.SetBullet(pos.x, pos.y, thePlantRow, 89, 0);
        if (go != null && go.TryGetComponent<Bullet>(out var bullet))
            bullet.Damage = 300;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }
}
