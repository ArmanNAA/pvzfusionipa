using UnityEngine;

public class SuperGatling : SuperSnowGatling
{
    private static readonly int[] BurstProjectileTypes = { 0, 153, 15, 25 };

    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }



    protected override int GetBulletType()
    {
        if (timer <= 0f) return 0;
        return BurstProjectileTypes[Random.Range(0, BurstProjectileTypes.Length)];
    }
}
