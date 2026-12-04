using UnityEngine;

public class Bullet_melonCannon2 : Bullet_cannon
{
    public GameObject subMelonPrefab;

    protected override bool CannonEffect()
    {
        Board owner = Board.Instance;
        if (owner == null || subMelonPrefab == null || !subMelonPrefab.TryGetComponent<SubMelon>(out var prefab))
            return false;

        for (int i = 0; i < 10; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-1f, 1f), Random.Range(0f, 0.8f), 0f);
            var melon = Instantiate(prefab, transform.position + offset, Quaternion.identity, owner.transform);
            melon.board = owner;
            melon.row = theBulletRow;
            melon.damage = theBulletDamage;
            melon.cannonTarget = targetPosition;
            melon.doom = i == 0;
            melon.SetSource(fromType);
        }
        return true;
    }
}
