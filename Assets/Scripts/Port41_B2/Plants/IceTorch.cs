using UnityEngine;

public class IceTorch : TorchWood
{
    private void OnTriggerEnter2D(Collider2D hit)
    {
        if (board == null || !JalaTorch.TryGetBullet(hit, this, out var shot)
            || Lawnf.Get1x1Plants(thePlantColumn, thePlantRow).Exists(p => p.thePlantType == 1288)) return;
        int incoming = JalaTorch.TorchBulletType(shot);
        int output = incoming switch { 0 => 15, 15 => 97, 25 or 26 or 27 => 0, 134 => 135, 136 => 138, _ => -1 };
        if (output < 0) return;
        int bonus = incoming switch { 15 or 136 => shot.Damage, 25 or 26 or 27 => 20 - shot.Damage, _ => 0 };
        JalaTorch.ConvertBullet(shot, this, output, bonus);
    }
}
