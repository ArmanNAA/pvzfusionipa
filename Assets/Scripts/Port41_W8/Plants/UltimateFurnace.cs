using Cysharp.Threading.Tasks;
using UnityEngine;

public class UltimateFurnace : SuperFurnace
{
    private const int EssenceCap = 3;
    private const int RecoveryBullet = 137;
    private const float AttributeInterval = 3f;

    public GameObject es1;
    public GameObject es2;
    public GameObject es3;

    private int essenceCount;
    private bool refreshingEssence;
    private bool rejectedPlacement;
    private Vector2Int lastCell;

    protected override void Start()
    {
        base.Start();
        attributeCountdown = AttributeInterval;
        Near();
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0 || rejectedPlacement) return;

        if (lastCell.x != thePlantColumn || lastCell.y != thePlantRow)
            Near();
    }

    public override void Near()
    {
        if (board == null || rejectedPlacement) return;
        lastCell = new Vector2Int(thePlantColumn, thePlantRow);
        foreach (var plant in Lawnf.GetRangePlants(thePlantColumn, thePlantRow, 2, 2))
        {
            if (plant is not UltimateFurnace furnace || furnace == this || !furnace.refreshingEssence) continue;

            rejectedPlacement = true;
            InGameText.Instance?.ShowText("距离其他究极小松炉太近", 3f, -400f);
            Vector2 cardPosition = (Vector2)transform.position + Vector2.up * 0.5f;
            int plantType = thePlantType;
            Die(8);
            Lawnf.SetDroppedCard(cardPosition, (MixData.PlantType)plantType);
            return;
        }

        if (refreshingEssence) return;
        refreshingEssence = true;
        SetEssenceCount(essenceCount);
        EssenceUpdate().Forget();
    }

    private async UniTask EssenceUpdate()
    {
        int interval = Lawnf.TravelUltimate(UltiBuff.究炉恢复) ? 7500 : 15000;
        var token = this.GetCancellationTokenOnDestroy();
        while (!await UniTask.Delay(interval, cancellationToken: token).SuppressCancellationThrow())
        {
            if (board != null && GameAPP.theGameStatus == 0 && !rejectedPlacement && thePlantHealth > 0)
                SetEssenceCount(essenceCount + 1);
        }
    }

    private void SetEssenceCount(int value)
    {
        if (value > EssenceCap) DropEssence();
        essenceCount = Mathf.Min(value, EssenceCap);
        if (es1 != null) es1.SetActive(essenceCount >= 1);
        if (es2 != null) es2.SetActive(essenceCount >= 2);
        if (es3 != null) es3.SetActive(essenceCount >= 3);
    }

    public override void InfluenceByIceShroom()
    {
        if (!rejectedPlacement && thePlantHealth > 0)
            SetEssenceCount(essenceCount + 1);
    }

    internal static void AddIceShroomEssence(Board owner)
    {
        if (owner == null || owner.plantArray == null) return;
        foreach (var entry in owner.plantArray)
        {
            if (entry != null && entry.TryGetComponent<UltimateFurnace>(out var furnace))
                furnace.InfluenceByIceShroom();
        }
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0 || rejectedPlacement) return;
        attributeCountdown = AttributeInterval;
        DropEssence();
    }

    protected override void OnFixedUpdate()
    {
        if (board == null || essenceCount <= 0) return;

        foreach (var plant in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (plant == null || plant.thePlantHealth <= 0) continue;

            if (plant.thePlantHealth < plant.thePlantMaxHealth * 0.34f
                || (plant.TryGetComponent<Animator>(out var animator) && animator.speed == 0f)
                || (plant.GetEffects().TryGetValue(EffectType.Curse, out var curse)
                    && curse.Value / plant.thePlantHealth > 0.66f))
            {
                SpendEssence();
                return;
            }
        }

        if (board.griditemArray == null) return;
        foreach (var item in board.griditemArray)
        {
            if (item != null && item.TryGetComponent<FreezedPlant>(out var frozen) && IsNearby(frozen))
            {
                SpendEssence();
                return;
            }
        }
    }

    private void SpendEssence()
    {
        SetEssenceCount(essenceCount - 1);
        DropEssence();
    }

    private bool IsNearby(FreezedPlant frozen)
    {
        return frozen.health > 0f
            && Mathf.Abs(frozen.theItemColumn - thePlantColumn) <= 1
            && Mathf.Abs(frozen.theItemRow - thePlantRow) <= 1;
    }

    private void DropEssence()
    {
        if (board == null) return;
        if (board.griditemArray != null)
        {
            float damageFraction = 1f;
            for (int slot = board.griditemArray.Length - 1; slot >= 0; slot--)
            {
                var item = board.griditemArray[slot];
                if (item == null || !item.TryGetComponent<FreezedPlant>(out var frozen) || !IsNearby(frozen))
                    continue;

                frozen.TakeDamage((int)(frozen.health * damageFraction + 1f), null);
                damageFraction = 0.25f;
            }
        }

        foreach (var plant in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (plant == null || !TypeMgr.IsSnowPlant((MixData.PlantType)plant.thePlantType)) continue;
            for (int i = 0; i < 10; i++)
            {
                switch (plant)
                {
                    case IceLotus lotus: lotus.Charge(); break;
                    case LotusBamboo lotusBamboo: lotusBamboo.Charge(); break;
                    case LotusSpruce lotusSpruce: lotusSpruce.Charge(); break;
                    case UltimateBamboo ultimateBamboo: ultimateBamboo.Charge(); break;
                    case WaterLichen lichen: lichen.Charge(); break;
                    case WaterShieldshroom shieldshroom: shieldshroom.Charge(); break;
                    case WaterSwordshroom swordshroom: swordshroom.Charge(); break;
                    default: plant.AddAttributeCount(1); break;
                }
            }
        }

        AnimShoot();
    }


    protected override void AnimShoot()
    {
        if (board == null || GameAPP.bulletPrefab[RecoveryBullet] == null) return;

        Vector3 origin = es2 != null ? es2.transform.position : transform.position;
        GameObject projectile = Port41BulletHelper.SpawnBullet(
            origin.x, origin.y, thePlantRow, RecoveryBullet, (int)BulletMoveWay.Throw);
        if (projectile == null || !projectile.TryGetComponent<Bullet_iceBlock_recover>(out var bullet)) return;

        bullet.parentPlant = gameObject;
        bullet.fromType = (MixData.PlantType)thePlantType;
        var mover = projectile.GetComponent<Port41LobbedBulletMover>();
        if (mover == null) mover = projectile.AddComponent<Port41LobbedBulletMover>();
        const float flightTime = 1f;
        float gravity = Physics2D.gravity.y * 1.5f;
        float arcHeight = -gravity * flightTime * flightTime / 8f;
        mover.InitArc(origin, transform.position, null, arcHeight, flightTime);
    }
}
