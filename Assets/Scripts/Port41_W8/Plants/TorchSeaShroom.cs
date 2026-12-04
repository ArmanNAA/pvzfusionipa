using UnityEngine;

public class TorchSeaShroom : TorchWood
{
    private int count;

    private void OnTriggerEnter2D(Collider2D hit)
    {
        if (!JalaTorch.TryGetBullet(hit, this, out var shot)) return;
        int type = JalaTorch.TorchBulletType(shot);
        int output = type switch { 0 => 25, 10 => 50, 15 => 0, 29 => 30, _ => -1 };
        if (output < 0 || !JalaTorch.ConvertBullet(shot, this, output, type == 15 ? 0 : 20) || ++count <= 50) return;
        count = 0;
        Summon();
    }

    public void Summon()
    {
        int c = thePlantColumn + 1;
        if (board == null || c >= board.columnNum) return;
        var shoot = Lawnf.Get1x1Plants(c, thePlantRow).Find(plant => plant.thePlantType == 1431);
        if (shoot == null)
        {
            board.createPlant.SetPlant(c, thePlantRow, 1431, isFreeSet: true);
            return;
        }
        shoot.ModifyDamage((PlantDamageAdder)54, 1f, true, 11f);
        Vector3 anchor = shoot.shadow.transform.position;
        shoot.transform.localScale = Vector3.one * (.25f * (1f + .04f * shoot.GetExtraState().damageAdders[54]));
        shoot.transform.position += anchor - shoot.shadow.transform.position;
    }
}
