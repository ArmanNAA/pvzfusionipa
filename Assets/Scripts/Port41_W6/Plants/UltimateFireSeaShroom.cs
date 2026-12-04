using UnityEngine;

public class UltimateFireSeaShroom : Shooter, IChargeByFire
{
    private int thisCount;
    private int current;
    private int rest = 100;
    private const int GrowthCharge = 480;

    protected override void Awake()
    {
        if (transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
        base.Awake();
        if (Lawnf.TravelAdvanced(11001))
            this.SetAttributeCount(1000);
    }

    protected override void Start()
    {
        base.Start();
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
    protected override Bullet Shoot1()
    {
        if (board == null || board != Board.Instance || GameAPP.theGameStatus != 0
            || GameAPP.bulletPrefab[180] == null) return null;

        ChargeByFire();
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.45f, 0.35f, 0f));
        float chargeScale = Lawnf.TravelUltimate(UltiBuff.炙热射线) ? .012f : .004f;
        int damage = (int)(attackDamage * (1f + this.GetAttributeCount() * chargeScale) * (1f + thisCount * .08f));
        if (Lawnf.TravelUltimate(UltiBuff.三昧真火)) damage *= 3;
        var shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, 180,
            (int)BulletMoveWay.MoveRight, damage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return bullet;
    }

    public void ChargeByFire(int count = 1)
    {
        if (GameAPP.theGameStatus != 0 || count <= 0) return;
        current += count;
        if (current >= GrowthCharge)
        {
            current = 0;
            if (rest > 0)
            {
                Vector3 foot = shadow != null ? shadow.transform.position : transform.position;
                transform.localScale += Vector3.one * .002f;
                if (shadow != null) transform.position += foot - shadow.transform.position;
                thisCount++;
                this.AddAttributeCount(1);
                rest--;
            }
        }
        UpdateText();
    }
}

