using System.Collections.Generic;
using UnityEngine;

public class IceThreePeater : ThreePeater
{

    private const int IceBeanPea = 97;

    protected override GameObject SearchZombie()
    {
        if (board == null || board.zombieArray == null) return null;
        float originX = shadow != null ? shadow.transform.position.x : transform.position.x;
        float entrance = IOSDisplayAdapter.UsesLetterbox
            ? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f) : 9.2f;

        foreach (GameObject item in board.zombieArray)
        {
            if (item == null || !item.TryGetComponent<Zombie>(out var target) || !SearchUniqueZombie(target)) continue;
            float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
            if (x > originX && x < entrance) return item;
        }
        return null;
    }

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    public virtual CreateBullet.BulletType GetBulletType()
    {
        var nearby = Lawnf.Get3x3Plants(thePlantColumn, thePlantRow);
        foreach (Plant plant in nearby)
            if (plant != null && plant.thePlantType == (int)MixData.PlantType.IceBean)
                return (CreateBullet.BulletType)IceBeanPea;
        return CreateBullet.BulletType.SnowPea;
    }

    public new virtual Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0 || CreateBullet.Instance == null) return null;

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        float originX = shadow != null ? shadow.transform.position.x : transform.position.x;
        float entrance = IOSDisplayAdapter.UsesLetterbox
            ? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f) : 9.2f;
        var nearestByRow = new Dictionary<int, float>();
        foreach (Zombie target in Lawnf.GetAllZombies(board))
        {
            int row = target.theZombieRow;
            if (row < 0 || row >= board.roadNum || !SearchUniqueZombie(target)) continue;

            float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
            if (x > originX && x < entrance && (!nearestByRow.TryGetValue(row, out var nearest) || x < nearest))
                nearestByRow[row] = x;
        }

        var ranked = new List<KeyValuePair<int, float>>(nearestByRow);
        ranked.Sort((a, b) => a.Value.CompareTo(b.Value));
        var rows = new List<int>(3);
        foreach (var entry in ranked)
        {
            rows.Add(entry.Key);
            if (rows.Count == 3) break;
        }
        for (int offset = 0; offset <= 2 && rows.Count < 3; offset++)
        {
            int row = thePlantRow + (offset == 2 ? 1 : -offset);
            if (row >= 0 && row < board.roadNum && !rows.Contains(row)) rows.Add(row);
        }

        int type = (int)GetBulletType();
        Bullet first = null;
        foreach (int row in rows)
        {
            int delta = row - thePlantRow;
            int movement = delta == 0 ? 0 : delta < 0 ? 4 : 5;
            int launchRow = row - System.Math.Sign(delta);
            float y = origin.y + Lawnf.GetBoxYFromRow(launchRow) - Lawnf.GetBoxYFromRow(thePlantRow);
            GameObject shot = CreateBullet.Instance.SetBullet(origin.x + 0.1f, y, row, type, movement);
            if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) continue;
            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
            if (first == null) first = bullet;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return first;
    }
}
