using UnityEngine;

public class ThronsShulk : Shulkflower
{
    private float angle;

    public override void AttackUpdate()
    {
        base.AttackUpdate();
        int shots = this.GetAttributeCount() + 1;
        if (shots < 10)
        {
            this.SetAttributeCount(shots);
            return;
        }
        this.SetAttributeCount((int)(5f * Mathf.Clamp01((float)shieldHealth / Mathf.Max(1, thePlantMaxHealth))));
        bool white = angle >= 90f && angle <= 270f;
        angle = Mathf.Repeat(angle + 15f, 360f);
        Vector3 origin = (transform.Find("Shoot") ?? transform).position;
        Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
        var shot = Port41BulletHelper.SpawnDirectionalBullet(origin.x, origin.y, thePlantRow, direction,
            white ? 101 : 224, white ? attackDamage : attackDamage * 4, 6f, true);
        if (shot != null && shot.TryGetComponent(out Bullet bullet)) bullet.fromType = (MixData.PlantType)thePlantType;
    }
}
